using CoolapkUWP.Services;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace CoolapkUWP.Helpers
{
    /// <summary> 程序支持的能从服务器中获取的数据的类型。 </summary>
    public enum LinkType
    {
        ITHome,
        Coolapk,
        Bilibili
    }

    public static class UriHelper
    {
        public static readonly Uri BaseUri = new Uri("https://api.coolapk.com");
        public static readonly Uri Base2Uri = new Uri("https://api2.coolapk.com");
        public static readonly Uri CoolapkUri = new Uri("https://www.coolapk.com");

        public static readonly Uri ITHomeUri = new Uri("https://qapi.ithome.com");
        public static readonly Uri DevUri = new Uri("https://developer.coolapk.com");
        public static readonly Uri BilibiliUri = new Uri("https://api.vc.bilibili.com");

        public const string LoginUri = "https://account.coolapk.com/auth/loginByCoolapk";

        /// <summary>
        /// 拼接分页参数：仅在 p &gt; 1 时附加 firstItem/lastItem。
        /// </summary>
        public static string GetPagingArgs(int p, string firstItem, string lastItem)
            => p > 1 ? $"&firstItem={firstItem}&lastItem={lastItem}" : string.Empty;

        /// <summary>
        /// 拼接可选查询参数：值为空时返回空字符串。
        /// </summary>
        public static string GetOptionalArg(string name, string value)
            => string.IsNullOrEmpty(value) ? string.Empty : $"&{name}={value}";

        /// <summary>
        /// 把接口下发的 tab 地址编进 dataList 的 url 参数。
        /// 地址里已有的 # / ? = &amp; 要先转掉，否则会被当成外层请求的参数。
        /// </summary>
        public static string EncodeDataListUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) { return string.Empty; }
            if (url.StartsWith("/page?url=", StringComparison.Ordinal))
            {
                url = url.Substring("/page?url=".Length);
            }
            return Uri.EscapeDataString(url);
        }

        /// <summary>
        /// 将首页卡片 URL 规范化为可请求的 dataList 页面地址。
        /// </summary>
        public static string NormalizePageUri(string uri)
        {
            if (uri.StartsWith("url="))
            {
                uri = uri.Replace("url=", string.Empty);
            }

            if (uri.IndexOf("/page", StringComparison.Ordinal) == -1 && (uri.StartsWith("#", StringComparison.Ordinal) || (!uri.Contains("/main/") && !uri.Contains("/user/") && !uri.Contains("/apk/") && !uri.Contains("/appForum/") && !uri.Contains("/picture/") && !uri.Contains("/topic/") && !uri.Contains("/discovery/"))))
            {
                uri = "/page/dataList?url=" + uri;
            }
            else if (uri.IndexOf("/page", StringComparison.Ordinal) == 0 && !uri.Contains("/page/dataList"))
            {
                uri = uri.Replace("/page", "/page/dataList");
            }
            return uri.Replace("#", "%23");
        }

        public static async Task<string> ExpandShortUrlAsync(this Uri shortUrl)
        {
            try
            {
                using HttpClientHandler handler = new HttpClientHandler { AllowAutoRedirect = false };
                using HttpClient client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };
                using HttpResponseMessage response = await client.GetAsync(shortUrl, HttpCompletionOption.ResponseHeadersRead);
                if (response.StatusCode == HttpStatusCode.Found || response.StatusCode == HttpStatusCode.MovedPermanently)
                {
                    Uri location = response.Headers.Location;
                    return location?.ToString() ?? shortUrl.ToString();
                }
            }
            catch (Exception ex)
            {
                AppServices.CreateLogger(nameof(UriHelper)).LogDebug(ex, ex.ExceptionToMessage());
            }
            return shortUrl.ToString();
        }

        public static Uri ValidateAndGetUri(this string url)
        {
            if (string.IsNullOrWhiteSpace(url)) { return null; }
            Uri uri = null;
            try
            {
                uri = url.Contains("://") ? new Uri(url)
                    : url[0] == '/' ? new Uri(CoolapkUri, url)
                    : new Uri($"https://{url}");
            }
            catch (FormatException ex)
            {
                AppServices.CreateLogger(nameof(UriHelper)).LogWarning(ex, ex.ExceptionToMessage());
            }
            return uri;
        }
    }
}
