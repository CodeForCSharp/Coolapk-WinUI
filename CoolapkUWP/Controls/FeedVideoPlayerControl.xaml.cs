using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Services;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.Streaming.Adaptive;
using Windows.Web.Http;

namespace CoolapkUWP.Controls
{
    public sealed partial class FeedVideoPlayerControl : UserControl
    {
        private static readonly ILogger Logger = AppServices.CreateLogger<FeedVideoPlayerControl>();
        private static readonly object ActiveLock = new object();
        private static WeakReference<FeedVideoPlayerControl> _activePlayer;

        public static readonly DependencyProperty VideoInfoProperty =
            DependencyProperty.Register(
                nameof(VideoInfo),
                typeof(FeedVideoInfo),
                typeof(FeedVideoPlayerControl),
                new PropertyMetadata(null, OnVideoInfoChanged));

        public static readonly DependencyProperty MaxVideoHeightProperty =
            DependencyProperty.Register(
                nameof(MaxVideoHeight),
                typeof(double),
                typeof(FeedVideoPlayerControl),
                new PropertyMetadata(360d));

        public FeedVideoInfo VideoInfo
        {
            get => (FeedVideoInfo)GetValue(VideoInfoProperty);
            set => SetValue(VideoInfoProperty, value);
        }

        public double MaxVideoHeight
        {
            get => (double)GetValue(MaxVideoHeightProperty);
            set => SetValue(MaxVideoHeightProperty, value);
        }

        private MediaPlayerElement _playerElement;
        private MediaPlayer _mediaPlayer;
        private MediaSource _mediaSource;
        private CancellationTokenSource _resolveCts;
        private bool _isResolving;
        private bool _isPreviewLoaded;
        private bool _isPlaying;

        public FeedVideoPlayerControl()
        {
            InitializeComponent();
            Loaded += FeedVideoPlayerControl_Loaded;
            Unloaded += FeedVideoPlayerControl_Unloaded;
        }

        private static void OnVideoInfoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FeedVideoPlayerControl control)
            {
                control.ResetPlayer();
                control.BindPoster(e.NewValue as FeedVideoInfo);
                control.UpdateAspectHeight();
                if (control.IsLoaded)
                {
                    control.TryStartFirstFramePreview();
                }
            }
        }

        private void FeedVideoPlayerControl_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateAspectHeight();
            TryStartFirstFramePreview();
        }

        private void FeedVideoPlayerControl_Unloaded(object sender, RoutedEventArgs e)
        {
            ResetPlayer();
        }

        private void RootGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateAspectHeight();
        }

        private void UpdateAspectHeight()
        {
            double width = RootGrid.ActualWidth;
            if (width <= 0) { return; }

            double ratio = 9.0 / 16.0;
            FeedVideoInfo info = VideoInfo;
            if (info != null && info.Width > 0 && info.Height > 0)
            {
                double rawRatio = (double)info.Height / info.Width;
                ratio = Math.Clamp(rawRatio, 9.0 / 21.0, 4.0 / 3.0);
            }

            RootGrid.Height = Math.Clamp(width * ratio, 180d, MaxVideoHeight);
        }

        private void BindPoster(FeedVideoInfo info)
        {
            if (info == null)
            {
                CoverImage.Model = null;
                TitleText.Text = string.Empty;
                TitleText.Visibility = Visibility.Collapsed;
                SourceText.Text = string.Empty;
                SourceBadge.Visibility = Visibility.Collapsed;
                DurationText.Text = string.Empty;
                DurationBadge.Visibility = Visibility.Collapsed;
                OpenExternalButton.Visibility = Visibility.Collapsed;
                return;
            }

            if (info.HasUsableCover)
            {
                CoverImage.Stretch = info.IsVertical ? Stretch.Uniform : Stretch.UniformToFill;
                CoverImage.Model = info.Cover;
                CoverImage.Visibility = Visibility.Visible;
            }
            else
            {
                CoverImage.Model = null;
                CoverImage.Visibility = Visibility.Collapsed;
            }

            if (info.HasTitle)
            {
                TitleText.Text = info.Title;
                TitleText.Visibility = Visibility.Visible;
            }
            else
            {
                TitleText.Text = string.Empty;
                TitleText.Visibility = Visibility.Collapsed;
            }

            if (info.HasSourceName)
            {
                SourceText.Text = info.SourceName;
                SourceBadge.Visibility = Visibility.Visible;
            }
            else
            {
                SourceText.Text = string.Empty;
                SourceBadge.Visibility = Visibility.Collapsed;
            }

            if (info.HasDuration)
            {
                DurationText.Text = info.DurationText;
                DurationBadge.Visibility = Visibility.Visible;
            }
            else
            {
                DurationText.Text = string.Empty;
                DurationBadge.Visibility = Visibility.Collapsed;
            }

            OpenExternalButton.Visibility = !string.IsNullOrWhiteSpace(info.MediaUrl)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void RootGrid_Tapped(object sender, TappedRoutedEventArgs e)
        {
            // 防止点击视频区域或播放条时误触发外层帖子卡片跳转。
            e.Handled = true;
        }

        private void PosterLayer_Tapped(object sender, TappedRoutedEventArgs e)
        {
            e.Handled = true;
            _ = StartPlaybackAsync();
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            _ = StartPlaybackAsync();
        }

        private void RetryButton_Click(object sender, RoutedEventArgs e)
        {
            _ = StartPlaybackAsync();
        }

        private void OpenExternalButton_Click(object sender, RoutedEventArgs e)
        {
            string url = VideoInfo?.MediaUrl;
            if (!string.IsNullOrWhiteSpace(url))
            {
                _ = this.OpenLinkAsync(url);
            }
        }

        private void TryStartFirstFramePreview()
        {
            FeedVideoInfo info = VideoInfo;
            if (info == null || info.HasUsableCover || _isPlaying || _isPreviewLoaded || _isResolving)
            {
                return;
            }
            _ = LoadFirstFramePreviewAsync(info);
        }

        private async Task LoadFirstFramePreviewAsync(FeedVideoInfo info)
        {
            CancelPendingResolve();
            _resolveCts = new CancellationTokenSource();
            CancellationToken ct = _resolveCts.Token;
            _isResolving = true;

            try
            {
                (string playUrl, Dictionary<string, string> headers) = await ResolvePlayUrlAsync(info, ct);
                if (ct.IsCancellationRequested || !ReferenceEquals(VideoInfo, info) || _isPlaying) { return; }
                if (string.IsNullOrWhiteSpace(playUrl) || !Uri.TryCreate(playUrl, UriKind.Absolute, out Uri playUri)) { return; }

                MediaSource source = await CreateMediaSourceAsync(playUri, headers, ct);
                if (ct.IsCancellationRequested || !ReferenceEquals(VideoInfo, info) || _isPlaying)
                {
                    source.Dispose();
                    return;
                }

                DisposeMediaPlayerOnly();

                MediaPlayer player = new MediaPlayer
                {
                    AutoPlay = false,
                    IsMuted = true,
                };
                player.Source = source;

                MediaPlayerElement element = new MediaPlayerElement
                {
                    AreTransportControlsEnabled = false,
                    AutoPlay = false,
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    IsHitTestVisible = false,
                };
                element.SetMediaPlayer(player);

                _mediaSource = source;
                _mediaPlayer = player;
                _playerElement = element;
                _isPreviewLoaded = true;

                PlayerHost.Child = element;
                PlayerHost.Visibility = Visibility.Visible;
            }
            catch
            {
                // 首帧预加载失败时静默保持暗底封面与播放按钮即可。
            }
            finally
            {
                _isResolving = false;
            }
        }

        private async Task StartPlaybackAsync()
        {
            FeedVideoInfo info = VideoInfo;
            if (info == null) { return; }

            // 如果首帧预览已经加载好播放器，直接取消静音并开播，避免二次请求。
            if (_isPreviewLoaded && _mediaPlayer != null && _playerElement != null)
            {
                PausePreviousActivePlayer(this);
                _isPlaying = true;
                _isPreviewLoaded = false;

                _mediaPlayer.MediaFailed += MediaPlayer_MediaFailed;
                _mediaPlayer.IsMuted = false;
                _playerElement.IsHitTestVisible = true;
                _playerElement.AreTransportControlsEnabled = true;
                _playerElement.TransportControls = new MediaTransportControls
                {
                    IsCompact = false,
                    IsVolumeButtonVisible = true,
                    IsPlaybackRateButtonVisible = true,
                    IsZoomButtonVisible = false,
                };

                PosterLayer.Visibility = Visibility.Collapsed;
                FallbackOverlay.Visibility = Visibility.Collapsed;
                PlayerHost.Visibility = Visibility.Visible;
                _mediaPlayer.Play();
                return;
            }

            if (_isResolving)
            {
                CancelPendingResolve();
            }

            _resolveCts = new CancellationTokenSource();
            CancellationToken ct = _resolveCts.Token;

            _isResolving = true;
            SetLoadingState(true);

            try
            {
                (string playUrl, Dictionary<string, string> headers) = await ResolvePlayUrlAsync(info, ct);
                if (ct.IsCancellationRequested || !ReferenceEquals(VideoInfo, info)) { return; }

                if (string.IsNullOrWhiteSpace(playUrl) || !Uri.TryCreate(playUrl, UriKind.Absolute, out Uri playUri))
                {
                    ShowFallback("未能解析出可直接播放的视频地址");
                    return;
                }

                await AttachAndPlayAsync(playUri, headers, ct);
            }
            catch (OperationCanceledException)
            {
                // 列表回收或离开页面时取消，忽略即可。
            }
            catch
            {
                if (!ct.IsCancellationRequested)
                {
                    ShowFallback("视频加载失败，可在浏览器中打开观看");
                }
            }
            finally
            {
                _isResolving = false;
                if (!ct.IsCancellationRequested)
                {
                    SetLoadingState(false);
                }
            }
        }

        private async Task<(string Url, Dictionary<string, string> Headers)> ResolvePlayUrlAsync(FeedVideoInfo info, CancellationToken ct)
        {
            Dictionary<string, string> headers = info.PlayHeaders != null
                ? new Dictionary<string, string>(info.PlayHeaders, StringComparer.OrdinalIgnoreCase)
                : null;

            if (!string.IsNullOrWhiteSpace(info.RequestParams))
            {
                (string resolvedUrl, Dictionary<string, string> resolvedHeaders) = await RequestSignedUrlAsync(info.RequestParams, ct);
                if (resolvedHeaders != null && resolvedHeaders.Count > 0)
                {
                    headers = resolvedHeaders;
                }
                if (!string.IsNullOrWhiteSpace(resolvedUrl))
                {
                    return (resolvedUrl, headers);
                }
            }

            string candidateUrl = !string.IsNullOrWhiteSpace(info.DirectPlayUrl)
                ? info.DirectPlayUrl
                : (FeedVideoInfo.IsDirectVideoUrl(info.MediaUrl) ? info.MediaUrl : null);

            // 酷安腾讯云点播直链（video-qc.coolapk.com 等）未带 sign 参数时直接访问会报 need sign info，
            // 尝试通过 /v6/player/getUrl 换取带签名的临时播放链接。
            if (!string.IsNullOrWhiteSpace(candidateUrl) && FeedVideoInfo.NeedsCoolapkSign(candidateUrl))
            {
                JsonObject fallbackParams = new JsonObject { ["url"] = candidateUrl };
                (string signedUrl, Dictionary<string, string> signedHeaders) = await RequestSignedUrlAsync(fallbackParams.ToJsonString(), ct);
                if (signedHeaders != null && signedHeaders.Count > 0)
                {
                    headers = signedHeaders;
                }
                if (!string.IsNullOrWhiteSpace(signedUrl))
                {
                    return (signedUrl, headers);
                }
            }

            return (candidateUrl, headers);
        }

        private static async Task<(string Url, Dictionary<string, string> Headers)> RequestSignedUrlAsync(string requestParams, CancellationToken ct)
        {
            ApiResult<JsonNode> result = await AppServices.Feeds.GetVideoPlayUrlAsync(requestParams);
            ct.ThrowIfCancellationRequested();

            if (!result.IsSuccess || result.Data == null)
            {
                Logger.LogWarning("player/getUrl failed: {Error}", result.ErrorMessage);
                return (null, null);
            }

            return ExtractPlayUrlFromResponse(result.Data);
        }

        private static (string Url, Dictionary<string, string> Headers) ExtractPlayUrlFromResponse(JsonNode data)
        {
            if (data == null) { return (null, null); }

            if (data is JsonValue)
            {
                string str = data.ToString()?.Trim();
                if (IsHttpUrl(str)) { return (str, null); }
                if (!string.IsNullOrEmpty(str) && (str[0] == '{' || str[0] == '['))
                {
                    try { return ExtractPlayUrlFromResponse(JsonNode.Parse(str)); }
                    catch (JsonException) { return (null, null); }
                }
                return (null, null);
            }

            if (data is JsonArray array)
            {
                foreach (JsonNode item in array)
                {
                    (string itemUrl, Dictionary<string, string> itemHeaders) = ExtractPlayUrlFromResponse(item);
                    if (!string.IsNullOrWhiteSpace(itemUrl))
                    {
                        return (itemUrl, itemHeaders);
                    }
                }
                return (null, null);
            }

            if (data is JsonObject obj)
            {
                Dictionary<string, string> headers = null;
                if (obj.TryGetPropertyValue("playHeaders", out JsonNode headerNode) && headerNode != null)
                {
                    headers = ParseHeadersNode(headerNode);
                }

                string url = ReadFirstUrl(obj, "url", "playUrl", "play_url", "videoUrl", "video_url", "media_url", "mediaUrl", "rawUrl", "src");
                if (!string.IsNullOrWhiteSpace(url))
                {
                    return (url, headers);
                }

                string[] nestedKeys = new[] { "urlList", "urls", "list", "data", "video" };
                foreach (string key in nestedKeys)
                {
                    if (obj.TryGetPropertyValue(key, out JsonNode nested) && nested != null)
                    {
                        (string nestedUrl, Dictionary<string, string> nestedHeaders) = ExtractPlayUrlFromResponse(nested);
                        if (!string.IsNullOrWhiteSpace(nestedUrl))
                        {
                            return (nestedUrl, nestedHeaders ?? headers);
                        }
                    }
                }

                return (null, headers);
            }

            return (null, null);
        }

        private static string ReadFirstUrl(JsonObject obj, params string[] keys)
        {
            foreach (string key in keys)
            {
                if (obj.TryGetPropertyValue(key, out JsonNode val) && val != null)
                {
                    string candidate = val.ToString()?.Trim();
                    if (IsHttpUrl(candidate))
                    {
                        return candidate;
                    }
                }
            }
            return null;
        }

        private static bool IsHttpUrl(string value)
            => !string.IsNullOrWhiteSpace(value)
                && Uri.TryCreate(value, UriKind.Absolute, out Uri uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        private static Dictionary<string, string> ParseHeadersNode(JsonNode node)
        {
            JsonObject obj = node as JsonObject;
            if (obj == null)
            {
                string raw = node.ToString()?.Trim();
                if (!string.IsNullOrEmpty(raw) && raw[0] == '{')
                {
                    try { obj = JsonNode.Parse(raw) as JsonObject; }
                    catch (JsonException) { return null; }
                }
            }
            if (obj == null || obj.Count == 0) { return null; }

            Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, JsonNode> pair in obj)
            {
                string val = pair.Value?.ToString();
                if (!string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(val))
                {
                    dict[pair.Key] = val;
                }
            }
            return dict.Count > 0 ? dict : null;
        }

        private async Task AttachAndPlayAsync(Uri playUri, Dictionary<string, string> headers, CancellationToken ct)
        {
            PausePreviousActivePlayer(this);
            DisposeMediaPlayerOnly();

            MediaSource source = await CreateMediaSourceAsync(playUri, headers, ct);
            ct.ThrowIfCancellationRequested();

            MediaPlayer player = new MediaPlayer
            {
                AutoPlay = true,
            };
            player.MediaFailed += MediaPlayer_MediaFailed;
            player.Source = source;

            MediaPlayerElement element = new MediaPlayerElement
            {
                AreTransportControlsEnabled = true,
                AutoPlay = true,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                TransportControls = new MediaTransportControls
                {
                    IsCompact = false,
                    IsVolumeButtonVisible = true,
                    IsPlaybackRateButtonVisible = true,
                    IsZoomButtonVisible = false,
                }
            };
            element.SetMediaPlayer(player);

            _mediaSource = source;
            _mediaPlayer = player;
            _playerElement = element;
            _isPlaying = true;
            _isPreviewLoaded = false;

            PlayerHost.Child = element;
            PlayerHost.Visibility = Visibility.Visible;
            PosterLayer.Visibility = Visibility.Collapsed;
            FallbackOverlay.Visibility = Visibility.Collapsed;
        }

        private static async Task<MediaSource> CreateMediaSourceAsync(Uri playUri, Dictionary<string, string> headers, CancellationToken ct)
        {
            bool isAdaptive = playUri.AbsolutePath.EndsWith(".m3u8", StringComparison.OrdinalIgnoreCase)
                || playUri.AbsolutePath.EndsWith(".mpd", StringComparison.OrdinalIgnoreCase);

            if (isAdaptive)
            {
                HttpClient httpClient = new HttpClient();
                if (headers != null)
                {
                    foreach (KeyValuePair<string, string> pair in headers)
                    {
                        httpClient.DefaultRequestHeaders.TryAppendWithoutValidation(pair.Key, pair.Value);
                    }
                }
                AdaptiveMediaSourceCreationResult adaptive = await AdaptiveMediaSource.CreateFromUriAsync(playUri, httpClient);
                ct.ThrowIfCancellationRequested();
                if (adaptive.Status == AdaptiveMediaSourceCreationStatus.Success && adaptive.MediaSource != null)
                {
                    return MediaSource.CreateFromAdaptiveMediaSource(adaptive.MediaSource);
                }
            }

            return MediaSource.CreateFromUri(playUri);
        }

        private void MediaPlayer_MediaFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!ReferenceEquals(_mediaPlayer, sender)) { return; }
                DisposeMediaPlayerOnly();
                ShowFallback("视频播放失败，可在浏览器中打开观看");
            });
        }

        private void PausePlayback()
        {
            try
            {
                _mediaPlayer?.Pause();
            }
            catch
            {
                // 忽略播放器已释放时的异常。
            }
        }

        private static void PausePreviousActivePlayer(FeedVideoPlayerControl current)
        {
            FeedVideoPlayerControl previous = null;
            lock (ActiveLock)
            {
                if (_activePlayer != null && _activePlayer.TryGetTarget(out FeedVideoPlayerControl target) && !ReferenceEquals(target, current))
                {
                    previous = target;
                }
                _activePlayer = new WeakReference<FeedVideoPlayerControl>(current);
            }

            previous?.DispatcherQueue?.TryEnqueue(previous.PausePlayback);
        }

        private void SetLoadingState(bool loading)
        {
            LoadingRing.IsActive = loading;
            LoadingOverlay.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;
            PlayButton.Visibility = loading ? Visibility.Collapsed : Visibility.Visible;
            if (loading)
            {
                FallbackOverlay.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowFallback(string message)
        {
            FallbackMessageText.Text = message;
            FallbackOverlay.Visibility = Visibility.Visible;
            PosterLayer.Visibility = Visibility.Visible;
            PlayerHost.Visibility = Visibility.Collapsed;
            PlayButton.Visibility = Visibility.Collapsed;
            LoadingRing.IsActive = false;
            LoadingOverlay.Visibility = Visibility.Collapsed;
        }

        private void CancelPendingResolve()
        {
            if (_resolveCts != null)
            {
                _resolveCts.Cancel();
                _resolveCts.Dispose();
                _resolveCts = null;
            }
            _isResolving = false;
        }

        private void DisposeMediaPlayerOnly()
        {
            if (_playerElement != null)
            {
                _playerElement.SetMediaPlayer(null);
                _playerElement = null;
            }
            PlayerHost.Child = null;
            PlayerHost.Visibility = Visibility.Collapsed;

            if (_mediaPlayer != null)
            {
                _mediaPlayer.MediaFailed -= MediaPlayer_MediaFailed;
                try { _mediaPlayer.Pause(); } catch { }
                _mediaPlayer.Source = null;
                _mediaPlayer.Dispose();
                _mediaPlayer = null;
            }

            if (_mediaSource != null)
            {
                _mediaSource.Dispose();
                _mediaSource = null;
            }

            _isPreviewLoaded = false;
            _isPlaying = false;
        }

        private void ResetPlayer()
        {
            CancelPendingResolve();
            DisposeMediaPlayerOnly();
            PosterLayer.Visibility = Visibility.Visible;
            PlayButton.Visibility = Visibility.Visible;
            LoadingRing.IsActive = false;
            LoadingOverlay.Visibility = Visibility.Collapsed;
            FallbackOverlay.Visibility = Visibility.Collapsed;
        }
    }
}
