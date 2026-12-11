using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Models.Images;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CoolapkUWP.Models.Feeds
{
    /// <summary>
    /// 视频帖子的媒体元数据，解析自 media_type / media_url / media_pic / media_info。
    /// </summary>
    public sealed class FeedVideoInfo
    {
        public int MediaType { get; }
        public string Title { get; }
        public ImageModel Cover { get; }
        public string MediaUrl { get; }
        public string DirectPlayUrl { get; }
        public string RequestParams { get; }
        public string SourceName { get; }
        public int DurationSeconds { get; }
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyDictionary<string, string> PlayHeaders { get; }

        public string DurationText => FormatDuration(DurationSeconds);
        public bool HasTitle => !string.IsNullOrWhiteSpace(Title);
        public bool HasDuration => DurationSeconds > 0;
        public bool HasSourceName => !string.IsNullOrWhiteSpace(SourceName);
        public bool IsVertical => Height > Width && Width > 0;
        public bool HasUsableCover => Cover != null
            && !string.IsNullOrWhiteSpace(Cover.Uri)
            && !NeedsCoolapkSign(Cover.Uri);
        public bool CanPlayInline => !string.IsNullOrWhiteSpace(RequestParams) || !string.IsNullOrWhiteSpace(DirectPlayUrl);

        private FeedVideoInfo(
            int mediaType,
            string title,
            ImageModel cover,
            string mediaUrl,
            string directPlayUrl,
            string requestParams,
            string sourceName,
            int durationSeconds,
            int width,
            int height,
            IReadOnlyDictionary<string, string> playHeaders)
        {
            MediaType = mediaType;
            Title = title ?? string.Empty;
            Cover = cover;
            MediaUrl = mediaUrl ?? string.Empty;
            DirectPlayUrl = directPlayUrl ?? string.Empty;
            RequestParams = requestParams ?? string.Empty;
            SourceName = sourceName ?? string.Empty;
            DurationSeconds = durationSeconds;
            Width = width;
            Height = height;
            PlayHeaders = playHeaders;
        }

        public static FeedVideoInfo TryCreate(FeedDto dto)
        {
            if (dto == null) { return null; }

            JsonObject infoObj = ParseMediaInfoObject(dto.MediaInfo);
            string mediaUrl = dto.MediaUrl?.Trim();
            string infoUrl = ReadString(infoObj, "url");
            string rawRequestParams = ReadString(infoObj, "requestParams")
                ?? ReadString(infoObj, "request_params")
                ?? ReadString(infoObj, "params")
                ?? ReadString(infoObj, "extraAnalysisParams");
            string requestParams = UnwrapRequestParams(rawRequestParams);
            string coverUrl = dto.MediaPic?.Trim();
            if (string.IsNullOrWhiteSpace(coverUrl) || NeedsCoolapkSign(coverUrl))
            {
                string infoCover = ReadString(infoObj, "cover");
                if (!string.IsNullOrWhiteSpace(infoCover) && !NeedsCoolapkSign(infoCover))
                {
                    coverUrl = infoCover;
                }
                else if (string.IsNullOrWhiteSpace(coverUrl))
                {
                    coverUrl = infoCover;
                }
            }

            string title = ReadString(infoObj, "name");
            if (string.IsNullOrWhiteSpace(title))
            {
                title = ReadString(infoObj, "title");
            }

            string sourceName = ReadString(infoObj, "sourceName");
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                sourceName = MapSourceName(ReadString(infoObj, "source"));
            }

            int rawDuration = ReadInt(infoObj, "duration");
            // Coolapk media_info.duration 单位是毫秒（如 80992 = 81s）
            int duration = rawDuration > 0 ? (int)Math.Round(rawDuration / 1000.0) : 0;
            int width = ReadInt(infoObj, "width");
            int height = ReadInt(infoObj, "height");
            Dictionary<string, string> headers = ParseHeaders(infoObj);

            string directPlayUrl = null;
            if (IsDirectVideoUrl(infoUrl))
            {
                directPlayUrl = infoUrl;
            }
            else if (IsDirectVideoUrl(mediaUrl))
            {
                directPlayUrl = mediaUrl;
            }

            bool isVideo = dto.MediaType > 0
                || string.Equals(dto.FeedType, "video", StringComparison.OrdinalIgnoreCase)
                || !string.IsNullOrWhiteSpace(requestParams)
                || !string.IsNullOrWhiteSpace(directPlayUrl)
                || (infoObj != null && (duration > 0 || !string.IsNullOrWhiteSpace(coverUrl)));

            if (!isVideo)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(mediaUrl) && string.IsNullOrWhiteSpace(directPlayUrl) && string.IsNullOrWhiteSpace(requestParams))
            {
                return null;
            }

            ImageModel cover = !string.IsNullOrWhiteSpace(coverUrl)
                ? new ImageModel(coverUrl, ImageType.SmallImage)
                : null;

            return new FeedVideoInfo(
                dto.MediaType,
                title,
                cover,
                mediaUrl ?? directPlayUrl,
                directPlayUrl,
                requestParams,
                sourceName,
                duration,
                width,
                height,
                headers);
        }

        public static bool NeedsCoolapkSign(string url)
        {
            if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out Uri uri)) { return false; }
            string host = uri.Host;
            bool isCoolapkVideoHost = host.EndsWith(".coolapk.com", StringComparison.OrdinalIgnoreCase)
                && host.IndexOf("video", StringComparison.OrdinalIgnoreCase) >= 0;
            bool hasSign = uri.Query.IndexOf("sign=", StringComparison.OrdinalIgnoreCase) >= 0;
            return isCoolapkVideoHost && !hasSign;
        }

        public static bool IsDirectVideoUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) { return false; }
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri uri)) { return false; }
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) { return false; }

            string path = uri.AbsolutePath.ToLowerInvariant();
            return path.EndsWith(".mp4", StringComparison.Ordinal)
                || path.EndsWith(".m3u8", StringComparison.Ordinal)
                || path.EndsWith(".webm", StringComparison.Ordinal)
                || path.EndsWith(".mov", StringComparison.Ordinal)
                || path.EndsWith(".m4v", StringComparison.Ordinal)
                || path.EndsWith(".flv", StringComparison.Ordinal);
        }

        private static JsonObject ParseMediaInfoObject(JsonNode node)
        {
            if (node == null) { return null; }
            if (node is JsonObject obj) { return obj; }

            string raw = node.ToString();
            if (string.IsNullOrWhiteSpace(raw)) { return null; }
            raw = raw.Trim();
            if (raw.Length < 2 || raw[0] != '{') { return null; }

            try
            {
                return JsonNode.Parse(raw) as JsonObject;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string ReadString(JsonObject obj, string key)
        {
            if (obj == null || !obj.TryGetPropertyValue(key, out JsonNode value) || value == null)
            {
                return null;
            }
            return value.ToString()?.Trim();
        }

        private static int ReadInt(JsonObject obj, string key)
        {
            string raw = ReadString(obj, key);
            if (string.IsNullOrWhiteSpace(raw)) { return 0; }
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intVal))
            {
                return intVal;
            }
            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double dblVal))
            {
                return (int)Math.Round(dblVal);
            }
            return 0;
        }

        private static Dictionary<string, string> ParseHeaders(JsonObject obj)
        {
            if (obj == null || !obj.TryGetPropertyValue("playHeaders", out JsonNode node) || node == null)
            {
                return null;
            }

            JsonObject headerObj = ParseMediaInfoObject(node);
            if (headerObj == null || headerObj.Count == 0) { return null; }

            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, JsonNode> pair in headerObj)
            {
                string val = pair.Value?.ToString();
                if (!string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(val))
                {
                    result[pair.Key] = val;
                }
            }
            return result.Count > 0 ? result : null;
        }

        private static string UnwrapRequestParams(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) { return null; }
            string trimmed = raw.Trim();
            if (trimmed[0] != '{') { return trimmed; }

            JsonObject obj;
            try { obj = JsonNode.Parse(trimmed) as JsonObject; }
            catch (JsonException) { return trimmed; }

            if (obj == null || obj.Count == 0) { return null; }

            // 如果顶层已经包含 fromType，直接作为 params 发送。
            if (obj.ContainsKey("fromType"))
            {
                return obj.ToJsonString();
            }

            // 否则是 { "普通": { "fromType": "...", ... }, "高清": { ... } } 结构，按清晰度优先级取出内层对象。
            string[] preferredKeys = new[] { "原画", "超清", "高清", "标清", "普通" };
            foreach (string key in preferredKeys)
            {
                if (obj.TryGetPropertyValue(key, out JsonNode val) && val is JsonObject inner)
                {
                    return inner.ToJsonString();
                }
            }

            foreach (KeyValuePair<string, JsonNode> pair in obj)
            {
                if (pair.Value is JsonObject inner)
                {
                    return inner.ToJsonString();
                }
            }

            return trimmed;
        }

        private static string MapSourceName(string source)
            => source switch
            {
                "1" => "哔哩哔哩",
                "2" => "优酷",
                "3" => "腾讯视频",
                "4" => "微博",
                "6" => "抖音",
                "10" => "西瓜视频",
                "11" => "酷安",
                _ => string.Empty,
            };

        private static string FormatDuration(int totalSeconds)
        {
            if (totalSeconds <= 0) { return string.Empty; }
            TimeSpan ts = TimeSpan.FromSeconds(totalSeconds);
            return ts.TotalHours >= 1
                ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
        }
    }
}
