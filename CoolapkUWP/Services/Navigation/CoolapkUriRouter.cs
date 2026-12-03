using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 纯路由解析器：将酷安内链、外部 URI 与卡片对象解析为 <see cref="CoolapkRoute"/>，不依赖 UI。
    /// </summary>
    public static partial class CoolapkUriRouter
    {
        [GeneratedRegex(@"\w*?.?coolapk.\w*/")]
        private static partial Regex CoolapkHostRegex();

        public static CoolapkRoute Parse(string link)
        {
            if (string.IsNullOrWhiteSpace(link))
            {
                return new CoolapkRoute(CoolapkRouteKind.None);
            }

            if (TryParseCardKeyword(link, out CoolapkRoute specialRoute))
            {
                return specialRoute;
            }

            string origin = link;

            if (link.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                link = link.Replace("http://", string.Empty).Replace("https://", string.Empty);
                if (link.StartsWith("image.coolapk.com", StringComparison.OrdinalIgnoreCase))
                {
                    return new CoolapkRoute(CoolapkRouteKind.ImagePreview, origin);
                }

                if (CoolapkHostRegex().IsMatch(link))
                {
                    link = CoolapkHostRegex().Replace(link, string.Empty);
                }
                else
                {
                    return new CoolapkRoute(CoolapkRouteKind.WebBrowser, origin);
                }
            }
            else if (link.StartsWith("coolapk://", StringComparison.OrdinalIgnoreCase))
            {
                link = link.Substring(10);
            }
            else if (link.StartsWith("coolmarket://", StringComparison.OrdinalIgnoreCase))
            {
                link = link.Substring(13);
            }

            if (link.FirstOrDefault() != '/')
            {
                link = $"/{link}";
            }

            if (link == "/contacts/fans")
            {
                return new CoolapkRoute(CoolapkRouteKind.UserFollowList, Flag: false);
            }
            if (link == "/user/myFollowList")
            {
                return new CoolapkRoute(CoolapkRouteKind.UserFollowList, Flag: true);
            }
            if (link.StartsWith("/page?", StringComparison.OrdinalIgnoreCase))
            {
                return new CoolapkRoute(CoolapkRouteKind.AdaptivePage, link.Substring(6));
            }
            if (link.StartsWith("/u/", StringComparison.OrdinalIgnoreCase))
            {
                return new CoolapkRoute(CoolapkRouteKind.UserSpace, ExtractSegment(link, 3));
            }
            if (link.StartsWith("/feed/", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractSegment(link, 6);
                return int.TryParse(id, out _)
                    ? new CoolapkRoute(CoolapkRouteKind.FeedDetail, id)
                    : new CoolapkRoute(CoolapkRouteKind.Unsupported, Title: "暂不支持");
            }
            if (link.StartsWith("/picture/", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractSegment(link, 9);
                return int.TryParse(id, out _)
                    ? new CoolapkRoute(CoolapkRouteKind.FeedDetail, id)
                    : new CoolapkRoute(CoolapkRouteKind.None);
            }
            if (link.StartsWith("/question/", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractSegment(link, 10);
                return int.TryParse(id, out _)
                    ? new CoolapkRoute(CoolapkRouteKind.Question, id)
                    : new CoolapkRoute(CoolapkRouteKind.None);
            }
            if (link.StartsWith("/vote/", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractSegment(link, 6);
                return int.TryParse(id, out _)
                    ? new CoolapkRoute(CoolapkRouteKind.Vote, id)
                    : new CoolapkRoute(CoolapkRouteKind.None);
            }
            if (link.StartsWith("/t/", StringComparison.OrdinalIgnoreCase))
            {
                return new CoolapkRoute(CoolapkRouteKind.TagFeedList, ExtractSegment(link, 3));
            }
            if (link.StartsWith("/dyh/", StringComparison.OrdinalIgnoreCase))
            {
                return new CoolapkRoute(CoolapkRouteKind.DyhFeedList, ExtractSegment(link, 5));
            }
            if (link.StartsWith("/product/", StringComparison.OrdinalIgnoreCase))
            {
                return link.StartsWith("/product/categoryList", StringComparison.OrdinalIgnoreCase)
                    ? new CoolapkRoute(CoolapkRouteKind.AdaptivePage, link)
                    : new CoolapkRoute(CoolapkRouteKind.ProductFeedList, ExtractSegment(link, 9));
            }
            if (link.StartsWith("/goods/", StringComparison.OrdinalIgnoreCase)
                || link.StartsWith("/album/", StringComparison.OrdinalIgnoreCase))
            {
                return new CoolapkRoute(CoolapkRouteKind.WebBrowser, "https://www.coolapk.com" + link);
            }
            if (link.StartsWith("/collection/", StringComparison.OrdinalIgnoreCase))
            {
                return new CoolapkRoute(CoolapkRouteKind.CollectionFeedList, ExtractSegment(link, 12));
            }
            if (link.StartsWith("/mp/", StringComparison.OrdinalIgnoreCase))
            {
                return new CoolapkRoute(CoolapkRouteKind.HtmlArticle, origin);
            }
            if (origin.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || link.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return new CoolapkRoute(CoolapkRouteKind.WebBrowser, origin);
            }
            if (origin.Contains("://"))
            {
                return new CoolapkRoute(CoolapkRouteKind.ExternalUri, origin);
            }

            return new CoolapkRoute(CoolapkRouteKind.None);
        }

        public static CoolapkRoute ParseCard(object tag)
        {
            if (tag is string str)
            {
                return Parse(str);
            }
            if (tag is SourceFeedModel feed)
            {
                return string.IsNullOrEmpty(feed.Url) ? new CoolapkRoute(CoolapkRouteKind.None) : Parse(feed.Url);
            }
            if (tag is IHasTitle model)
            {
                if (string.IsNullOrEmpty(model.Url) || model.Url == "/topic/quickList?quickType=list")
                {
                    return new CoolapkRoute(CoolapkRouteKind.None);
                }

                string url = model.Url;
                if (url == "Login")
                {
                    return new CoolapkRoute(CoolapkRouteKind.WebBrowser, UriHelper.LoginUri);
                }
                if (url.IndexOf("/page", StringComparison.Ordinal) == 0)
                {
                    return new CoolapkRoute(CoolapkRouteKind.AdaptivePage, $"{url.Replace("/page", "/page/dataList")}&title={model.Title}");
                }
                if (url.IndexOf('#') == 0)
                {
                    return new CoolapkRoute(CoolapkRouteKind.AdaptivePage, $"{url}&title={model.Title}");
                }

                return Parse(url);
            }

            return new CoolapkRoute(CoolapkRouteKind.None);
        }

        private static bool TryParseCardKeyword(string url, out CoolapkRoute route)
        {
            if (url.Contains("我的常去"))
            {
                route = new CoolapkRoute(CoolapkRouteKind.HistoryList, "我的常去");
                return true;
            }
            if (url.Contains("浏览历史"))
            {
                route = new CoolapkRoute(CoolapkRouteKind.HistoryList, "浏览历史");
                return true;
            }
            if (url.Contains("我关注的话题"))
            {
                route = new CoolapkRoute(CoolapkRouteKind.AdaptivePage, "#/topic/userFollowTagList");
                return true;
            }
            if (url.Contains("我的收藏单"))
            {
                route = new CoolapkRoute(CoolapkRouteKind.None);
                return true;
            }
            if (url.Contains("我的问答"))
            {
                route = new CoolapkRoute(CoolapkRouteKind.UserFeeds, "questionAndAnswer");
                return true;
            }

            route = null;
            return false;
        }

        private static string ExtractSegment(string value, int startIndex)
        {
            int end = value.IndexOf('?', startIndex);
            return end > startIndex ? value.Substring(startIndex, end - startIndex) : value.Substring(startIndex);
        }
    }
}
