using CoolapkUWP.Common;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CommunityToolkit.WinUI;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 统一图片缓存与加载服务（合并原 ImageCache 与 ImageCacheHelper）：负责 URL 清洗、缩略图后缀、占位图、内存 LRU 与磁盘缓存。
    /// </summary>
    public sealed class ImageCacheService : IImageCacheService
    {
        private const long MemoryCacheMaxBytes = 96L * 1024 * 1024;
        private const long MaxCacheableImageBytes = 16 * 1024 * 1024;
        private const int MaxDecodePixelWidth = 1280;
        private const long MaxDecodePixels = 4L * 1024 * 1024;
        private const long DiskCacheMaxBytes = 512L * 1024 * 1024;
        private static readonly TimeSpan DiskCacheMaxAge = TimeSpan.FromDays(30);

        private const int ThumbnailDecodePixelWidth = 512;
        private const int IconDecodePixelWidth = 256;
        private const int AvatarDecodePixelWidth = 256;
        private const int ImageHeaderLength = 16;
        private const string TempFileSuffix = ".download";

        private static readonly Uri DarkNoPicUri = new Uri("ms-appx:/Assets/NoPic/img_placeholder_night.png");
        private static readonly Uri WhiteNoPicUri = new Uri("ms-appx:/Assets/NoPic/img_placeholder.png");

        private readonly ISettingsService _settings;
        private readonly ICoolapkHttpClient _coolapkHttpClient;
        private readonly ILogger _logger;
        private readonly HttpClient _httpClient;

        private BitmapImage _darkNoPicMode;
        private BitmapImage _whiteNoPicMode;

        private Task<StorageFolder> _cacheFolderTask;
        private Task _maintainTask;

        // 强缓存会被 UI 线程（读）与后台解码线程（写）同时访问，所有访问均需持有 _cacheLock。
        private readonly object _cacheLock = new object();
        private readonly Dictionary<string, BitmapImage> _strongCache = new Dictionary<string, BitmapImage>();
        private readonly LinkedList<string> _lru = new LinkedList<string>();
        private readonly Dictionary<string, LinkedListNode<string>> _lruNodes = new Dictionary<string, LinkedListNode<string>>();
        // 按文件名聚合的宽度索引：fileName -> (decodePixelWidth -> cacheKey)，用于 O(宽度数) 查找最佳已缓存尺寸。
        private readonly Dictionary<string, SortedDictionary<int, string>> _cacheKeysByFile = new Dictionary<string, SortedDictionary<int, string>>();
        private long _strongCacheBytes;

        private readonly ConcurrentDictionary<string, Task<BitmapImage>> _inflightDecodes = new ConcurrentDictionary<string, Task<BitmapImage>>();
        private readonly ConcurrentDictionary<string, Task<StorageFile>> _inflightDownloads = new ConcurrentDictionary<string, Task<StorageFile>>();

        private SemaphoreSlim _decodeSemaphore;

        public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(8);

        public BitmapImage NoPic
        {
            get
            {
                EnsureNoPicInitialized();
                return ThemeHelper.IsDarkTheme() ? _darkNoPicMode : _whiteNoPicMode;
            }
        }

        public ImageCacheService(ISettingsService settings, ICoolapkHttpClient coolapkHttpClient, ILoggerFactory loggerFactory)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _coolapkHttpClient = coolapkHttpClient ?? throw new ArgumentNullException(nameof(coolapkHttpClient));
            _logger = (loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory))).CreateLogger(nameof(ImageCacheService));

            _decodeSemaphore = new SemaphoreSlim(Math.Max(1, _settings.Get<int>(SettingKeys.SemaphoreSlimCount)));
            _httpClient = new HttpClient();
            CopyHeadersFromCoolapkHttp();

            DispatcherQueue dispatcher = WindowContext.DispatcherQueue;
            if (dispatcher != null)
            {
                _ = dispatcher.EnqueueAsync(EnsureNoPicInitialized);
            }
        }

        private void EnsureNoPicInitialized()
        {
            if (_darkNoPicMode != null && _whiteNoPicMode != null) { return; }
            if (WindowContext.DispatcherQueue?.HasThreadAccess != true) { return; }

            _darkNoPicMode ??= new BitmapImage(DarkNoPicUri) { DecodePixelHeight = 768, DecodePixelWidth = 768 };
            _whiteNoPicMode ??= new BitmapImage(WhiteNoPicUri) { DecodePixelHeight = 768, DecodePixelWidth = 768 };
        }

        public void SetDecodeSemaphore(int initialCount)
        {
            Interlocked.Exchange(ref _decodeSemaphore, new SemaphoreSlim(Math.Max(1, initialCount)));
        }

        private void CopyHeadersFromCoolapkHttp()
        {
            HttpRequestHeaders headers = _httpClient.DefaultRequestHeaders;
            headers.Clear();
            foreach (KeyValuePair<string, IEnumerable<string>> header in _coolapkHttpClient.Client.DefaultRequestHeaders)
            {
                headers.Add(header.Key, header.Value);
            }
            headers.UserAgent.Clear();
            foreach (ProductInfoHeaderValue ua in _coolapkHttpClient.Client.DefaultRequestHeaders.UserAgent)
            {
                headers.UserAgent.Add(ua);
            }
        }

        public async Task<BitmapImage> GetImageAsync(ImageType type, string url, bool isForce = false, int decodePixelWidth = 0)
        {
            url = SanitizeUrl(url);
            Uri uri = url.ValidateAndGetUri();
            if (uri == null) { return NoPic; }

            if (url.IndexOf("ms-appx", StringComparison.Ordinal) == 0)
            {
                return new BitmapImage(uri);
            }
            else if (!isForce && _settings.Get<bool>(SettingKeys.IsNoPicsMode))
            {
                return NoPic;
            }
            else
            {
                if (type.HasFlag(ImageType.Small))
                {
                    url = AppendThumbnailSuffix(url);
                    uri = url.ValidateAndGetUri();
                }

                if (decodePixelWidth <= 0) { decodePixelWidth = GetDecodePixelWidth(type); }

                BitmapImage bitmap = null;
                try
                {
                    bitmap = await GetBitmapAsync(uri, decodePixelWidth);
                }
                catch (Exception ex)
                {
                    // 网络/IO 等瞬态错误向上抛出，由调用方重试；解码失败时 GetBitmapAsync 返回 null，不算异常。
                    _logger.LogWarning(ex, ex.ExceptionToMessage());
                    throw;
                }

                return bitmap ?? NoPic;
            }
        }

        public async Task<StorageFile> GetImageFileAsync(ImageType type, string url)
        {
            url = SanitizeUrl(url);
            Uri uri = url.ValidateAndGetUri();
            if (uri == null) { return null; }

            if (url.IndexOf("ms-appx", StringComparison.Ordinal) == 0)
            {
                return await StorageFile.GetFileFromApplicationUriAsync(uri);
            }

            if (type.HasFlag(ImageType.Small))
            {
                url = AppendThumbnailSuffix(url);
                uri = url.ValidateAndGetUri();
            }

            try
            {
                return await GetFileFromCacheAsync(uri);
            }
            catch (FileNotFoundException)
            {
                try
                {
                    await RemoveAsync(new[] { uri });
                    return await GetFileFromCacheAsync(uri);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, ex.ExceptionToMessage());
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, ex.ExceptionToMessage());
                return null;
            }
        }

        private static int GetDecodePixelWidth(ImageType type)
        {
            if (type.HasFlag(ImageType.Small)) { return ThumbnailDecodePixelWidth; }
            if (type.HasFlag(ImageType.Avatar)) { return AvatarDecodePixelWidth; }
            if (type.HasFlag(ImageType.Icon)) { return IconDecodePixelWidth; }
            return 0;
        }

        private static string SanitizeUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) { return url; }
            return url.Trim('"').Replace("&quot;", string.Empty).Trim();
        }

        /// <summary>
        /// 为酷安图床的缩略图请求追加 .s.jpg 后缀（png 除外）。
        /// </summary>
        private static string AppendThumbnailSuffix(string url)
        {
            return url.Contains("coolapk.com") && !url.EndsWith(".png") && !url.EndsWith(".s.jpg")
                ? url + ".s.jpg"
                : url;
        }

        private Task<StorageFolder> GetCacheFolderAsync()
        {
            return _cacheFolderTask ??= GetCacheFolderCoreAsync();
        }

        private static async Task<StorageFolder> GetCacheFolderCoreAsync()
        {
            StorageFolder root = ApplicationData.Current.LocalCacheFolder;
            string path = Path.Combine(root.Path, "ImageCache");
            await root.CreateFolderAsync("ImageCache", CreationCollisionOption.OpenIfExists);
            return await StorageFolder.GetFolderFromPathAsync(path);
        }

        private static string GetCacheFileName(Uri uri)
        {
            using SHA256 sha256 = SHA256.Create();
            byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(uri.ToString()));
            return Convert.ToHexString(hash);
        }

        private static string GetCacheKey(string fileName, int decodePixelWidth) => $"{fileName}|{decodePixelWidth}";

        public async Task<BitmapImage> GetBitmapAsync(Uri uri, int decodePixelWidth)
        {
            if (decodePixelWidth > MaxDecodePixelWidth) { decodePixelWidth = MaxDecodePixelWidth; }

            string fileName = GetCacheFileName(uri);
            string key = GetCacheKey(fileName, decodePixelWidth);

            BitmapImage cached = GetFromStrongCache(key);
            if (cached == null && decodePixelWidth > 0) { cached = GetBestFromStrongCache(fileName, decodePixelWidth); }
            if (cached != null) { return cached; }

            if (_inflightDecodes.TryGetValue(key, out Task<BitmapImage> pending)) { return await pending; }

            Task<BitmapImage> task = _inflightDecodes.GetOrAdd(key, _ => LoadAndCacheAsync(uri, fileName, decodePixelWidth, key));
            try
            {
                return await task;
            }
            finally
            {
                // 用 TryRemove(KeyValuePair) 而非按 key 移除，避免误删并发加入的新任务。
                _inflightDecodes.TryRemove(new KeyValuePair<string, Task<BitmapImage>>(key, task));
            }
        }

        private async Task<BitmapImage> LoadAndCacheAsync(Uri uri, string fileName, int decodePixelWidth, string key)
        {
            StorageFile file = await GetFileFromCacheAsync(uri);
            BitmapImage bitmap = await DecodeAndCacheAsync(file, fileName, decodePixelWidth, key);
            if (bitmap != null) { return bitmap; }

            // 解码失败：文件头校验通过说明文件完好（可能为瞬态解码失败），仅重试一次解码；
            // 只有确认文件损坏才删除缓存并重新下载，避免破坏完好的缓存。
            if (await TryValidateImageHeaderAsync(file))
            {
                return await DecodeAndCacheAsync(file, fileName, decodePixelWidth, key);
            }

            await file.DeleteAsync();
            StorageFile fresh = await GetFileFromCacheAsync(uri);
            bitmap = await DecodeAndCacheAsync(fresh, fileName, decodePixelWidth, key);
            if (bitmap != null) { return bitmap; }
            if (!await TryValidateImageHeaderAsync(fresh))
            {
                await fresh.DeleteAsync();
            }
            return null;
        }

        /// <summary>
        /// 校验缓存文件的文件头是否为已知图片格式（PNG/JPEG/GIF/WebP/BMP），
        /// 用于区分"下载不完整的损坏文件"与"完好的但解码失败的文件"。
        /// </summary>
        private async Task<bool> TryValidateImageHeaderAsync(StorageFile file)
        {
            try
            {
                using (IRandomAccessStream stream = await file.OpenReadAsync())
                using (DataReader reader = new DataReader(stream.GetInputStreamAt(0)))
                {
                    uint loaded = await reader.LoadAsync(ImageHeaderLength);
                    if (loaded < 4) { return false; }
                    byte[] bytes = new byte[loaded];
                    reader.ReadBytes(bytes);
                    return HasImageSignature(bytes);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, ex.ExceptionToMessage());
                return false;
            }
        }

        private static bool HasImageSignature(byte[] b)
        {
            if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 && b[4] == 0x0D)
            {
                return true; // PNG
            }
            if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
            {
                return true; // JPEG
            }
            if (b.Length >= 4 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8')
            {
                return true; // GIF
            }
            if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
                && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P')
            {
                return true; // WebP
            }
            if (b.Length >= 2 && b[0] == 'B' && b[1] == 'M')
            {
                return true; // BMP
            }
            return false;
        }

        private async Task<BitmapImage> DecodeAndCacheAsync(StorageFile file, string fileName, int decodePixelWidth, string key)
        {
            BitmapImage bitmap = await DecodeImageAsync(file, decodePixelWidth);
            if (bitmap != null)
            {
                AddToStrongCache(fileName, decodePixelWidth, key, bitmap);
            }
            return bitmap;
        }

        private async Task<BitmapImage> DecodeImageAsync(StorageFile file, int decodePixelWidth)
        {
            SemaphoreSlim semaphore = _decodeSemaphore;
            await semaphore.WaitAsync();
            try
            {
                try
                {
                    BitmapImage bitmap = new BitmapImage();
                    using (IRandomAccessStream stream = await file.OpenReadAsync())
                    {
                        (int width, int height) = await GetDecodeDimensionsAsync(stream, decodePixelWidth);
                        if (width > 0 && height > 0)
                        {
                            bitmap.DecodePixelWidth = width;
                            bitmap.DecodePixelHeight = height;
                        }
                        stream.Seek(0);
                        await bitmap.SetSourceAsync(stream);
                    }
                    return bitmap;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, ex.ExceptionToMessage());
                    return null;
                }
            }
            finally
            {
                semaphore.Release();
            }
        }

        private static async Task<(int Width, int Height)> GetDecodeDimensionsAsync(IRandomAccessStream stream, int decodePixelWidth)
        {
            BitmapDecoder decoder = await BitmapDecoder.CreateAsync(stream);
            int sourceWidth = (int)decoder.PixelWidth;
            int sourceHeight = (int)decoder.PixelHeight;
            if (sourceWidth <= 0 || sourceHeight <= 0) { return (0, 0); }

            double scale = 1.0;
            if (decodePixelWidth > 0)
            {
                if (sourceHeight > sourceWidth * 1.5)
                {
                    decodePixelWidth = Math.Max(decodePixelWidth / 2, 256);
                }
                if (sourceWidth > decodePixelWidth)
                {
                    scale = (double)decodePixelWidth / sourceWidth;
                }
            }

            int frameCount = Math.Max(1, (int)decoder.FrameCount);
            double sourceArea = (double)sourceWidth * sourceHeight * frameCount;
            if (sourceArea > MaxDecodePixels)
            {
                double areaScale = Math.Sqrt((double)MaxDecodePixels / sourceArea);
                if (areaScale < scale) { scale = areaScale; }
            }

            int width = Math.Max(1, (int)Math.Round(sourceWidth * scale));
            int height = Math.Max(1, (int)Math.Round(sourceHeight * scale));
            if (width == sourceWidth && height == sourceHeight) { return (0, 0); }
            return (width, height);
        }

        private BitmapImage GetFromStrongCache(string key)
        {
            lock (_cacheLock)
            {
                if (_strongCache.TryGetValue(key, out BitmapImage bitmap))
                {
                    TouchLru(key);
                    return bitmap;
                }
                return null;
            }
        }

        private BitmapImage GetBestFromStrongCache(string fileName, int decodePixelWidth)
        {
            lock (_cacheLock)
            {
                if (!_cacheKeysByFile.TryGetValue(fileName, out SortedDictionary<int, string> byWidth))
                {
                    return null;
                }

                // 升序遍历，取第一个宽度 >= 目标宽度的缓存（即最小可用尺寸）。
                foreach (KeyValuePair<int, string> entry in byWidth)
                {
                    if (entry.Key < decodePixelWidth) { continue; }
                    if (_strongCache.TryGetValue(entry.Value, out BitmapImage bitmap))
                    {
                        TouchLru(entry.Value);
                        return bitmap;
                    }
                }
                return null;
            }
        }

        private void AddToStrongCache(string fileName, int decodePixelWidth, string key, BitmapImage bitmap)
        {
            lock (_cacheLock)
            {
                if (_strongCache.ContainsKey(key))
                {
                    TouchLru(key);
                    return;
                }

                long size = EstimateBytes(bitmap);
                if (size <= 0 || size > MaxCacheableImageBytes) { return; }

                _strongCache[key] = bitmap;
                _lruNodes[key] = _lru.AddFirst(key);
                _strongCacheBytes += size;

                if (!_cacheKeysByFile.TryGetValue(fileName, out SortedDictionary<int, string> byWidth))
                {
                    byWidth = new SortedDictionary<int, string>();
                    _cacheKeysByFile[fileName] = byWidth;
                }
                byWidth[decodePixelWidth] = key;

                if (decodePixelWidth > 0)
                {
                    // 更小的尺寸会被 GetBestFromStrongCache 命中到这张新图，继续缓存只会占用额度。
                    List<string> smallerKeys = byWidth.Where(entry => entry.Key > 0 && entry.Key < decodePixelWidth).Select(entry => entry.Value).ToList();
                    foreach (string smallerKey in smallerKeys)
                    {
                        RemoveFromStrongCache(smallerKey);
                    }
                }

                EvictStrongCacheIfNeeded();
            }
        }

        private void RemoveFromStrongCache(string key)
        {
            if (!_strongCache.Remove(key, out BitmapImage bitmap)) { return; }
            if (_lruNodes.Remove(key, out LinkedListNode<string> node)) { _lru.Remove(node); }
            _strongCacheBytes -= EstimateBytes(bitmap);
            RemoveFromFileIndex(key);
        }

        private void TouchLru(string key)
        {
            if (_lruNodes.TryGetValue(key, out LinkedListNode<string> node))
            {
                _lru.Remove(node);
                _lru.AddFirst(node);
            }
        }

        private void EvictStrongCacheIfNeeded()
        {
            while (_strongCacheBytes > MemoryCacheMaxBytes && _lru.Count > 0)
            {
                RemoveFromStrongCache(_lru.Last.Value);
            }
        }

        private void RemoveFromFileIndex(string key)
        {
            int separator = key.LastIndexOf('|');
            if (separator <= 0) { return; }
            string fileName = key.Substring(0, separator);
            if (!int.TryParse(key.Substring(separator + 1), out int width)) { return; }

            if (_cacheKeysByFile.TryGetValue(fileName, out SortedDictionary<int, string> byWidth))
            {
                byWidth.Remove(width);
                if (byWidth.Count == 0) { _cacheKeysByFile.Remove(fileName); }
            }
        }

        private static long EstimateBytes(BitmapImage bitmap)
        {
            if (bitmap == null || bitmap.PixelWidth <= 0 || bitmap.PixelHeight <= 0) { return 0; }
            return (long)bitmap.PixelWidth * bitmap.PixelHeight * 4;
        }

        public async Task<StorageFile> GetFileFromCacheAsync(Uri uri)
        {
            _ = EnsureMaintainCacheAsync();

            StorageFolder folder = await GetCacheFolderAsync();
            string fileName = GetCacheFileName(uri);
            StorageFile file = await folder.TryGetItemAsync(fileName) as StorageFile;

            if (file != null)
            {
                StorageFile meta = await folder.TryGetItemAsync(GetMetaFileName(fileName)) as StorageFile;
                StorageFile freshItem = meta ?? file;
                Windows.Storage.FileProperties.BasicProperties props = await freshItem.GetBasicPropertiesAsync();
                if (DateTimeOffset.Now - props.DateModified < CacheDuration)
                {
                    return file;
                }
            }

            return await DownloadToFileAsync(uri, folder, fileName);
        }

        private async Task<StorageFile> DownloadToFileAsync(Uri uri, StorageFolder folder, string fileName)
        {
            Task<StorageFile> task = _inflightDownloads.GetOrAdd(fileName, _ => DownloadToFileCoreAsync(uri, folder, fileName));
            try
            {
                return await task;
            }
            finally
            {
                _inflightDownloads.TryRemove(new KeyValuePair<string, Task<StorageFile>>(fileName, task));
            }
        }

        private async Task<StorageFile> DownloadToFileCoreAsync(Uri uri, StorageFolder folder, string fileName)
        {
            StorageFile existing = await folder.TryGetItemAsync(fileName) as StorageFile;

            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, uri);
            if (existing != null)
            {
                (string etag, DateTimeOffset lastModified) = await ReadMetaAsync(folder, fileName);
                if (!string.IsNullOrEmpty(etag) && EntityTagHeaderValue.TryParse(etag, out EntityTagHeaderValue etagValue))
                {
                    request.Headers.IfNoneMatch.Add(etagValue);
                }
                if (lastModified != DateTimeOffset.MinValue)
                {
                    request.Headers.IfModifiedSince = lastModified;
                }
            }

            using HttpResponseMessage response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);

            if (response.StatusCode == HttpStatusCode.NotModified && existing != null)
            {
                await WriteMetaAsync(folder, fileName, response.Headers.ETag?.ToString(), response.Content.Headers.LastModified);
                return existing;
            }

            response.EnsureSuccessStatusCode();

            // 先写入临时文件，成功后再替换正式缓存文件，避免下载中断留下截断的坏文件。
            StorageFile tempFile = await folder.CreateFileAsync(GetTempFileName(fileName), CreationCollisionOption.ReplaceExisting);
            try
            {
                using (Stream networkStream = await response.Content.ReadAsStreamAsync())
                using (Stream fileStream = await tempFile.OpenStreamForWriteAsync())
                {
                    await networkStream.CopyToAsync(fileStream);
                    await fileStream.FlushAsync();
                }

                await tempFile.RenameAsync(fileName, NameCollisionOption.ReplaceExisting);
                await WriteMetaAsync(folder, fileName, response.Headers.ETag?.ToString(), response.Content.Headers.LastModified);
                return tempFile;
            }
            catch
            {
                try { await tempFile.DeleteAsync(); } catch { /* 清理临时文件失败可忽略 */ }
                throw;
            }
        }

        private static string GetTempFileName(string fileName) => fileName + TempFileSuffix;

        private static string GetMetaFileName(string fileName) => fileName + ".meta";

        private async Task<(string ETag, DateTimeOffset LastModified)> ReadMetaAsync(StorageFolder folder, string fileName)
        {
            try
            {
                StorageFile meta = await folder.TryGetItemAsync(GetMetaFileName(fileName)) as StorageFile;
                if (meta == null) { return (null, DateTimeOffset.MinValue); }

                string json = await FileIO.ReadTextAsync(meta);
                JsonNode node = JsonNode.Parse(json);
                string etag = node?["etag"]?.GetValue<string>();
                string lastModified = node?["lastModified"]?.GetValue<string>();
                return (etag, DateTimeOffset.TryParse(lastModified, out DateTimeOffset lm) ? lm : DateTimeOffset.MinValue);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, ex.ExceptionToMessage());
                return (null, DateTimeOffset.MinValue);
            }
        }

        private async Task WriteMetaAsync(StorageFolder folder, string fileName, string etag, DateTimeOffset? lastModified)
        {
            try
            {
                JsonObject obj = new JsonObject();
                if (!string.IsNullOrEmpty(etag)) { obj["etag"] = etag; }
                if (lastModified.HasValue) { obj["lastModified"] = lastModified.Value.ToString("O"); }
                if (obj.Count == 0) { return; }

                StorageFile meta = await folder.CreateFileAsync(GetMetaFileName(fileName), CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteTextAsync(meta, obj.ToJsonString());
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, ex.ExceptionToMessage());
            }
        }

        private Task EnsureMaintainCacheAsync()
        {
            if (_maintainTask == null)
            {
                _maintainTask = Task.Run(MaintainCacheAsync);
            }
            return _maintainTask;
        }

        private async Task MaintainCacheAsync()
        {
            try
            {
                StorageFolder folder = await GetCacheFolderAsync();
                IReadOnlyList<StorageFile> files = await folder.GetFilesAsync();

                List<(StorageFile File, DateTimeOffset Modified, long Size)> entries = new List<(StorageFile, DateTimeOffset, long)>();
                long totalBytes = 0;
                foreach (StorageFile file in files)
                {
                    try
                    {
                        Windows.Storage.FileProperties.BasicProperties props = await file.GetBasicPropertiesAsync();
                        long size = (long)props.Size;
                        entries.Add((file, props.DateModified, size));
                        totalBytes += size;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, ex.ExceptionToMessage());
                    }
                }

                DateTimeOffset now = DateTimeOffset.Now;

                foreach ((StorageFile file, _, long size) in entries.Where(e => now - e.Modified > DiskCacheMaxAge).ToList())
                {
                    try
                    {
                        await file.DeleteAsync();
                        totalBytes -= size;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, ex.ExceptionToMessage());
                    }
                }

                if (totalBytes > DiskCacheMaxBytes)
                {
                    foreach ((StorageFile file, _, long size) in entries.Where(e => now - e.Modified <= DiskCacheMaxAge).OrderBy(e => e.Modified))
                    {
                        if (totalBytes <= DiskCacheMaxBytes) { break; }
                        try
                        {
                            await file.DeleteAsync();
                            totalBytes -= size;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogDebug(ex, ex.ExceptionToMessage());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, ex.ExceptionToMessage());
            }
        }

        public async Task RemoveAsync(Uri[] uris)
        {
            StorageFolder folder = await GetCacheFolderAsync();
            foreach (Uri uri in uris)
            {
                string fileName = GetCacheFileName(uri);
                foreach (string name in new[] { fileName, GetMetaFileName(fileName), GetTempFileName(fileName) })
                {
                    StorageFile file = await folder.TryGetItemAsync(name) as StorageFile;
                    if (file != null)
                    {
                        await file.DeleteAsync();
                    }
                }
            }
        }

        public async Task ClearAsync()
        {
            StorageFolder folder = await GetCacheFolderAsync();
            IReadOnlyList<StorageFile> files = await folder.GetFilesAsync();
            foreach (StorageFile file in files)
            {
                await file.DeleteAsync();
            }

            lock (_cacheLock)
            {
                _strongCache.Clear();
                _lru.Clear();
                _lruNodes.Clear();
                _cacheKeysByFile.Clear();
                _strongCacheBytes = 0;
            }
        }
    }
}
