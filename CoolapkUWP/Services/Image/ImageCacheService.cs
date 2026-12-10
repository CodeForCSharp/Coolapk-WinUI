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
        private const string MetaFileSuffix = ".meta";
        private const int MaxDownloadConcurrency = 8;
        private static readonly TimeSpan HttpRequestTimeout = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan StaleTempFileMaxAge = TimeSpan.FromHours(1);

        private static readonly Uri DarkNoPicUri = new Uri("ms-appx:/Assets/NoPic/img_placeholder_night.png");
        private static readonly Uri WhiteNoPicUri = new Uri("ms-appx:/Assets/NoPic/img_placeholder.png");

        private readonly ISettingsService _settings;
        private readonly ICoolapkHttpClient _coolapkHttpClient;
        private readonly ILogger _logger;
        private readonly HttpClient _httpClient;

        private BitmapImage _darkNoPicMode;
        private BitmapImage _whiteNoPicMode;

        private string _cacheFolderPath;
        private int _maintainStarted;

        // 强缓存会被 UI 线程（读）与后台解码线程（写）同时访问，所有访问均需持有 _cacheLock。
        private readonly object _cacheLock = new object();
        private readonly Dictionary<string, (BitmapImage Bitmap, long Bytes)> _strongCache = new Dictionary<string, (BitmapImage, long)>();
        private readonly LinkedList<string> _lru = new LinkedList<string>();
        private readonly Dictionary<string, LinkedListNode<string>> _lruNodes = new Dictionary<string, LinkedListNode<string>>();
        // 按文件名聚合的宽度索引：fileName -> (decodePixelWidth -> cacheKey)，用于 O(宽度数) 查找最佳已缓存尺寸。
        private readonly Dictionary<string, SortedDictionary<int, string>> _cacheKeysByFile = new Dictionary<string, SortedDictionary<int, string>>();
        private long _strongCacheBytes;

        private readonly ConcurrentDictionary<string, Task<BitmapImage>> _inflightDecodes = new ConcurrentDictionary<string, Task<BitmapImage>>();
        private readonly ConcurrentDictionary<string, Task<string>> _inflightDownloads = new ConcurrentDictionary<string, Task<string>>();

        private SemaphoreSlim _decodeSemaphore;
        private readonly SemaphoreSlim _downloadSemaphore = new SemaphoreSlim(MaxDownloadConcurrency);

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
            SocketsHttpHandler handler = new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                ConnectTimeout = TimeSpan.FromSeconds(10),
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
                MaxConnectionsPerServer = MaxDownloadConcurrency,
            };
            _httpClient = new HttpClient(handler)
            {
                Timeout = HttpRequestTimeout,
            };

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

        public async Task<BitmapImage> GetImageAsync(ImageType type, string url, bool isForce = false, int decodePixelWidth = 0, bool bypassCache = false, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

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
                    bitmap = await GetBitmapAsync(uri, decodePixelWidth, bypassCache, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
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

        private string GetCacheFolderPath()
        {
            string path = _cacheFolderPath;
            if (path != null) { return path; }

            path = Path.Combine(ApplicationData.Current.LocalCacheFolder.Path, "ImageCache");
            Directory.CreateDirectory(path);
            _cacheFolderPath = path;
            return path;
        }

        private static string GetCacheFileName(Uri uri)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(uri.ToString())));

        private static string GetCacheKey(string fileName, int decodePixelWidth) => $"{fileName}|{decodePixelWidth}";

        public async Task<BitmapImage> GetBitmapAsync(Uri uri, int decodePixelWidth, bool bypassCache = false, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (decodePixelWidth > MaxDecodePixelWidth) { decodePixelWidth = MaxDecodePixelWidth; }

            string fileName = GetCacheFileName(uri);
            string key = GetCacheKey(fileName, decodePixelWidth);

            if (bypassCache)
            {
                RemoveFileFromStrongCache(fileName);
            }
            else
            {
                BitmapImage cached = GetFromStrongCache(key);
                if (cached == null && decodePixelWidth > 0) { cached = GetBestFromStrongCache(fileName, decodePixelWidth); }
                if (cached != null) { return cached; }

                if (_inflightDecodes.TryGetValue(key, out Task<BitmapImage> pending))
                {
                    return await pending.WaitAsync(cancellationToken);
                }
            }

            Task<BitmapImage> task = bypassCache
                ? LoadAndCacheAsync(uri, fileName, decodePixelWidth, key, bypassDiskCache: true)
                : _inflightDecodes.GetOrAdd(key, _ => LoadAndCacheAsync(uri, fileName, decodePixelWidth, key, bypassDiskCache: false));
            try
            {
                return await task.WaitAsync(cancellationToken);
            }
            finally
            {
                if (!bypassCache)
                {
                    // 仅在共享任务已结束时清理；若仅当前调用方取消，由共享任务完成后的回调清理。
                    if (task.IsCompleted)
                    {
                        _inflightDecodes.TryRemove(new KeyValuePair<string, Task<BitmapImage>>(key, task));
                    }
                    else
                    {
                        _ = task.ContinueWith(
                            static (t, state) =>
                            {
                                var (dict, k) = ((ConcurrentDictionary<string, Task<BitmapImage>>, string))state;
                                dict.TryRemove(new KeyValuePair<string, Task<BitmapImage>>(k, t));
                            },
                            (_inflightDecodes, key),
                            CancellationToken.None,
                            TaskContinuationOptions.ExecuteSynchronously,
                            TaskScheduler.Default);
                    }
                }
            }
        }

        private async Task<BitmapImage> LoadAndCacheAsync(Uri uri, string fileName, int decodePixelWidth, string key, bool bypassDiskCache)
        {
            string filePath = await GetCacheFilePathAsync(uri, bypassDiskCache);
            BitmapImage bitmap = await DecodeAndCacheAsync(filePath, fileName, decodePixelWidth, key);
            if (bitmap != null) { return bitmap; }

            // 解码失败：文件头校验通过说明文件完好（可能为瞬态解码失败），仅重试一次解码；
            // 只有确认文件损坏才删除缓存并重新下载，避免破坏完好的缓存。
            if (await TryValidateImageHeaderAsync(filePath))
            {
                return await DecodeAndCacheAsync(filePath, fileName, decodePixelWidth, key);
            }

            TryDeleteFile(filePath);
            TryDeleteFile(filePath + MetaFileSuffix);
            string freshPath = await GetCacheFilePathAsync(uri, bypassDiskCache: true);
            bitmap = await DecodeAndCacheAsync(freshPath, fileName, decodePixelWidth, key);
            if (bitmap != null) { return bitmap; }
            if (!await TryValidateImageHeaderAsync(freshPath))
            {
                TryDeleteFile(freshPath);
                TryDeleteFile(freshPath + MetaFileSuffix);
            }
            return null;
        }

        /// <summary>
        /// 校验缓存文件的文件头是否为已知图片格式（PNG/JPEG/GIF/WebP/BMP），
        /// 用于区分"下载不完整的损坏文件"与"完好的但解码失败的文件"。
        /// </summary>
        private async Task<bool> TryValidateImageHeaderAsync(string filePath)
        {
            try
            {
                byte[] buffer = new byte[ImageHeaderLength];
                using FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, ImageHeaderLength, useAsync: true);
                int read = await stream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                if (read < 4) { return false; }
                return HasImageSignature(buffer, read);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, ex.ExceptionToMessage());
                return false;
            }
        }

        private static bool HasImageSignature(byte[] b, int length)
        {
            if (length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 && b[4] == 0x0D)
            {
                return true; // PNG
            }
            if (length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
            {
                return true; // JPEG
            }
            if (length >= 4 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8')
            {
                return true; // GIF
            }
            if (length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
                && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P')
            {
                return true; // WebP
            }
            if (length >= 2 && b[0] == 'B' && b[1] == 'M')
            {
                return true; // BMP
            }
            return false;
        }

        private async Task<BitmapImage> DecodeAndCacheAsync(string filePath, string fileName, int decodePixelWidth, string key)
        {
            (BitmapImage bitmap, long estimatedBytes) = await DecodeImageAsync(filePath, decodePixelWidth);
            if (bitmap != null)
            {
                AddToStrongCache(fileName, decodePixelWidth, key, bitmap, estimatedBytes);
            }
            return bitmap;
        }

        private async Task<(BitmapImage Bitmap, long EstimatedBytes)> DecodeImageAsync(string filePath, int decodePixelWidth)
        {
            SemaphoreSlim semaphore = _decodeSemaphore;
            await semaphore.WaitAsync();
            try
            {
                DispatcherQueue dispatcher = WindowContext.DispatcherQueue;
                if (dispatcher != null && !dispatcher.HasThreadAccess)
                {
                    return await dispatcher.EnqueueAsync(() => DecodeBitmapOnUiThreadAsync(filePath, decodePixelWidth));
                }

                return await DecodeBitmapOnUiThreadAsync(filePath, decodePixelWidth);
            }
            finally
            {
                semaphore.Release();
            }
        }

        private async Task<(BitmapImage Bitmap, long EstimatedBytes)> DecodeBitmapOnUiThreadAsync(string filePath, int decodePixelWidth)
        {
            try
            {
                BitmapImage bitmap = new BitmapImage();
                using (FileStream fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true))
                using (IRandomAccessStream stream = fileStream.AsRandomAccessStream())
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
                return (bitmap, EstimateBytes(bitmap));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, ex.ExceptionToMessage());
                return (null, 0);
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
                if (_strongCache.TryGetValue(key, out (BitmapImage Bitmap, long Bytes) entry))
                {
                    TouchLru(key);
                    return entry.Bitmap;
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
                    if (_strongCache.TryGetValue(entry.Value, out (BitmapImage Bitmap, long Bytes) cached))
                    {
                        TouchLru(entry.Value);
                        return cached.Bitmap;
                    }
                }
                return null;
            }
        }

        private void AddToStrongCache(string fileName, int decodePixelWidth, string key, BitmapImage bitmap, long estimatedBytes)
        {
            if (estimatedBytes <= 0 || estimatedBytes > MaxCacheableImageBytes) { return; }

            lock (_cacheLock)
            {
                if (_strongCache.ContainsKey(key))
                {
                    TouchLru(key);
                    return;
                }

                _strongCache[key] = (bitmap, estimatedBytes);
                _lruNodes[key] = _lru.AddFirst(key);
                _strongCacheBytes += estimatedBytes;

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
            if (!_strongCache.Remove(key, out (BitmapImage Bitmap, long Bytes) entry)) { return; }
            if (_lruNodes.Remove(key, out LinkedListNode<string> node)) { _lru.Remove(node); }
            _strongCacheBytes = Math.Max(0, _strongCacheBytes - entry.Bytes);
            RemoveFromFileIndex(key);
        }

        private void RemoveFileFromStrongCache(string fileName)
        {
            lock (_cacheLock)
            {
                if (!_cacheKeysByFile.TryGetValue(fileName, out SortedDictionary<int, string> byWidth)) { return; }
                List<string> keys = byWidth.Values.ToList();
                foreach (string key in keys)
                {
                    RemoveFromStrongCache(key);
                }
            }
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
            string filePath = await GetCacheFilePathAsync(uri).ConfigureAwait(false);
            return await StorageFile.GetFileFromPathAsync(filePath);
        }

        private async Task<string> GetCacheFilePathAsync(Uri uri, bool bypassDiskCache = false)
        {
            EnsureMaintainCacheStarted();

            string fileName = GetCacheFileName(uri);
            (string folderPath, string cachedPath) = await Task.Run(() =>
            {
                string folder = GetCacheFolderPath();
                if (bypassDiskCache) { return (folder, (string)null); }

                string path = Path.Combine(folder, fileName);
                if (File.Exists(path))
                {
                    string metaPath = Path.Combine(folder, GetMetaFileName(fileName));
                    DateTime lastWriteUtc = File.Exists(metaPath)
                        ? File.GetLastWriteTimeUtc(metaPath)
                        : File.GetLastWriteTimeUtc(path);

                    if (DateTime.UtcNow - lastWriteUtc < CacheDuration)
                    {
                        return (folder, path);
                    }
                }

                return (folder, (string)null);
            }).ConfigureAwait(false);

            if (cachedPath != null)
            {
                return cachedPath;
            }

            return await DownloadToFileAsync(uri, folderPath, fileName, bypassDiskCache).ConfigureAwait(false);
        }

        private async Task<string> DownloadToFileAsync(Uri uri, string folderPath, string fileName, bool bypassDiskCache = false)
        {
            Task<string> task = bypassDiskCache
                ? DownloadToFileCoreAsync(uri, folderPath, fileName, useConditionalHeaders: false)
                : _inflightDownloads.GetOrAdd(fileName, _ => DownloadToFileCoreAsync(uri, folderPath, fileName, useConditionalHeaders: true));
            try
            {
                return await task.ConfigureAwait(false);
            }
            finally
            {
                if (!bypassDiskCache)
                {
                    _inflightDownloads.TryRemove(new KeyValuePair<string, Task<string>>(fileName, task));
                }
            }
        }

        private async Task<string> DownloadToFileCoreAsync(Uri uri, string folderPath, string fileName, bool useConditionalHeaders)
        {
            await _downloadSemaphore.WaitAsync().ConfigureAwait(false);
            try
            {
                string filePath = Path.Combine(folderPath, fileName);
                bool hasExisting = useConditionalHeaders && File.Exists(filePath);

                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, uri);
                _coolapkHttpClient.ApplyDefaultHeaders(request);

                if (hasExisting)
                {
                    (string etag, DateTimeOffset lastModified) = await ReadMetaAsync(folderPath, fileName).ConfigureAwait(false);
                    if (!string.IsNullOrEmpty(etag) && EntityTagHeaderValue.TryParse(etag, out EntityTagHeaderValue etagValue))
                    {
                        request.Headers.IfNoneMatch.Add(etagValue);
                    }
                    if (lastModified != DateTimeOffset.MinValue)
                    {
                        request.Headers.IfModifiedSince = lastModified;
                    }
                }

                using HttpResponseMessage response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);

                if (response.StatusCode == HttpStatusCode.NotModified && hasExisting)
                {
                    bool wroteMeta = await WriteMetaAsync(folderPath, fileName, response.Headers.ETag?.ToString(), response.Content.Headers.LastModified).ConfigureAwait(false);
                    if (!wroteMeta)
                    {
                        try { File.SetLastWriteTimeUtc(filePath, DateTime.UtcNow); } catch { /* 刷新时间戳失败可忽略 */ }
                    }
                    return filePath;
                }

                response.EnsureSuccessStatusCode();

                // 先写入临时文件，成功后再原子替换正式缓存文件，避免下载中断留下截断的坏文件。
                string tempPath = Path.Combine(folderPath, GetTempFileName(fileName));
                try
                {
                    using (Stream networkStream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using (FileStream fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                    {
                        await networkStream.CopyToAsync(fileStream).ConfigureAwait(false);
                        await fileStream.FlushAsync().ConfigureAwait(false);
                    }

                    File.Move(tempPath, filePath, overwrite: true);
                    await WriteMetaAsync(folderPath, fileName, response.Headers.ETag?.ToString(), response.Content.Headers.LastModified).ConfigureAwait(false);
                    return filePath;
                }
                catch
                {
                    TryDeleteFile(tempPath);
                    throw;
                }
            }
            finally
            {
                _downloadSemaphore.Release();
            }
        }

        private static string GetTempFileName(string fileName) => fileName + TempFileSuffix;

        private static string GetMetaFileName(string fileName) => fileName + MetaFileSuffix;

        private async Task<(string ETag, DateTimeOffset LastModified)> ReadMetaAsync(string folderPath, string fileName)
        {
            try
            {
                string metaPath = Path.Combine(folderPath, GetMetaFileName(fileName));
                if (!File.Exists(metaPath)) { return (null, DateTimeOffset.MinValue); }

                string json = await File.ReadAllTextAsync(metaPath).ConfigureAwait(false);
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

        private async Task<bool> WriteMetaAsync(string folderPath, string fileName, string etag, DateTimeOffset? lastModified)
        {
            try
            {
                JsonObject obj = new JsonObject();
                if (!string.IsNullOrEmpty(etag)) { obj["etag"] = etag; }
                if (lastModified.HasValue) { obj["lastModified"] = lastModified.Value.ToString("O"); }
                if (obj.Count == 0) { return false; }

                string metaPath = Path.Combine(folderPath, GetMetaFileName(fileName));
                await File.WriteAllTextAsync(metaPath, obj.ToJsonString()).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, ex.ExceptionToMessage());
                return false;
            }
        }

        private void EnsureMaintainCacheStarted()
        {
            if (Interlocked.CompareExchange(ref _maintainStarted, 1, 0) == 0)
            {
                _ = Task.Run(MaintainCache);
            }
        }

        private void MaintainCache()
        {
            try
            {
                DirectoryInfo directory = new DirectoryInfo(GetCacheFolderPath());
                if (!directory.Exists) { return; }

                DateTime nowUtc = DateTime.UtcNow;
                List<(FileInfo File, DateTime ModifiedUtc, long Size)> entries = new List<(FileInfo, DateTime, long)>();
                long totalBytes = 0;
                foreach (FileInfo file in directory.EnumerateFiles())
                {
                    try
                    {
                        string name = file.Name;
                        if (name.EndsWith(TempFileSuffix, StringComparison.OrdinalIgnoreCase))
                        {
                            // 跳过正在写入的临时文件，仅清理陈旧残留。
                            if (nowUtc - file.LastWriteTimeUtc > StaleTempFileMaxAge)
                            {
                                file.Delete();
                            }
                            continue;
                        }

                        if (name.EndsWith(MetaFileSuffix, StringComparison.OrdinalIgnoreCase))
                        {
                            string basePath = file.FullName.Substring(0, file.FullName.Length - MetaFileSuffix.Length);
                            if (!File.Exists(basePath))
                            {
                                file.Delete();
                            }
                            continue;
                        }

                        long size = file.Length;
                        entries.Add((file, file.LastWriteTimeUtc, size));
                        totalBytes += size;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, ex.ExceptionToMessage());
                    }
                }

                foreach ((FileInfo file, _, long size) in entries.Where(e => nowUtc - e.ModifiedUtc > DiskCacheMaxAge))
                {
                    try
                    {
                        file.Delete();
                        TryDeleteFile(file.FullName + MetaFileSuffix);
                        totalBytes -= size;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, ex.ExceptionToMessage());
                    }
                }

                if (totalBytes > DiskCacheMaxBytes)
                {
                    foreach ((FileInfo file, _, long size) in entries.Where(e => nowUtc - e.ModifiedUtc <= DiskCacheMaxAge).OrderBy(e => e.ModifiedUtc))
                    {
                        if (totalBytes <= DiskCacheMaxBytes) { break; }
                        try
                        {
                            file.Delete();
                            TryDeleteFile(file.FullName + MetaFileSuffix);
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

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path)) { File.Delete(path); }
            }
            catch
            {
                // 清理失败可忽略
            }
        }

        public Task RemoveAsync(Uri[] uris)
        {
            string folderPath = GetCacheFolderPath();
            return Task.Run(() =>
            {
                foreach (Uri uri in uris)
                {
                    string fileName = GetCacheFileName(uri);
                    RemoveFileFromStrongCache(fileName);
                    TryDeleteFile(Path.Combine(folderPath, fileName));
                    TryDeleteFile(Path.Combine(folderPath, GetMetaFileName(fileName)));
                    TryDeleteFile(Path.Combine(folderPath, GetTempFileName(fileName)));
                }
            });
        }

        public async Task ClearAsync()
        {
            string folderPath = GetCacheFolderPath();
            await Task.Run(() =>
            {
                DirectoryInfo directory = new DirectoryInfo(folderPath);
                if (!directory.Exists) { return; }
                foreach (FileInfo file in directory.EnumerateFiles())
                {
                    try { file.Delete(); } catch { /* 占用中的文件跳过 */ }
                }
            }).ConfigureAwait(false);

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
