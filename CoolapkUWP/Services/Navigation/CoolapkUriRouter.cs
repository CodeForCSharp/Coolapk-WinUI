using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.ViewModels.FeedPages;
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 纯路由解析器：将酷安内链、外部 URI 与卡片对象解析为强类型 <see cref="AppRoute"/>，不依赖 UI。
    /// </summary>
    public static partial class CoolapkUriRouter
    {
        [GeneratedRegex(@"\w*?.?coolapk.\w*/")]
        private static partial Regex CoolapkHostRegex();

        public static AppRoute Parse(string link)
        {
            if (string.IsNullOrWhiteSpace(link))
            {
                return null;
            }

            if (TryParseCardKeyword(link, out AppRoute specialRoute))
            {
                return specialRoute;
            }

            string origin = link;

            if (link.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                link = link.Replace("http://", string.Empty).Replace("https://", string.Empty);
                if (link.StartsWith("image.coolapk.com", StringComparison.OrdinalIgnoreCase))
                {
                    return new ImagePreviewRoute(origin);
                }

                if (CoolapkHostRegex().IsMatch(link))
                {
                    link = CoolapkHostRegex().Replace(link, string.Empty);
                }
                else
                {
                    return new BrowserRoute(origin);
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
            else if (link.StartsWith("#/search", StringComparison.OrdinalIgnoreCase))
            {
                link = link.Substring(1);
            }

            if (link.FirstOrDefault() != '/')
            {
                link = $"/{link}";
            }

            if (link.StartsWith("/search", StringComparison.OrdinalIgnoreCase))
            {
                return ParseSearchRoute(link);
            }

            if (link == "/contacts/fans")
            {
                return new UserFollowRoute(IsFollowing: false);
            }
            if (link == "/user/myFollowList")
            {
                return new UserFollowRoute(IsFollowing: true);
            }
            if (link.StartsWith("/page?", StringComparison.OrdinalIgnoreCase))
            {
                return new DataListRoute(link);
            }
            if (link.StartsWith("/u/", StringComparison.OrdinalIgnoreCase))
            {
                return new UserSpaceRoute(ExtractSegment(link, 3));
            }
            if (link.StartsWith("/feed/", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractSegment(link, 6);
                return int.TryParse(id, out _)
                    ? new FeedRoute(id, FeedShellKind.Feed)
                    : new UnsupportedRoute();
            }
            if (link.StartsWith("/picture/", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractSegment(link, 9);
                return int.TryParse(id, out _) ? new FeedRoute(id, FeedShellKind.Feed) : null;
            }
            if (link.StartsWith("/question/", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractSegment(link, 10);
                return int.TryParse(id, out _) ? new FeedRoute(id, FeedShellKind.Question) : null;
            }
            if (link.StartsWith("/vote/", StringComparison.OrdinalIgnoreCase))
            {
                string id = ExtractSegment(link, 6);
                return int.TryParse(id, out _) ? new FeedRoute(id, FeedShellKind.Vote) : null;
            }
            if (link.StartsWith("/t/", StringComparison.OrdinalIgnoreCase))
            {
                return new FeedListRoute(FeedListType.TagPageList, ExtractSegment(link, 3));
            }
            if (link.StartsWith("/dyh/", StringComparison.OrdinalIgnoreCase))
            {
                return new FeedListRoute(FeedListType.DyhPageList, ExtractSegment(link, 5));
            }
            if (link.StartsWith("/product/", StringComparison.OrdinalIgnoreCase))
            {
                return link.StartsWith("/product/categoryList", StringComparison.OrdinalIgnoreCase)
                    ? new DataListRoute(link)
                    : new FeedListRoute(FeedListType.ProductPageList, ExtractSegment(link, 9));
            }
            if (link.StartsWith("/goods/", StringComparison.OrdinalIgnoreCase)
                || link.StartsWith("/album/", StringComparison.OrdinalIgnoreCase))
            {
                return new BrowserRoute("https://www.coolapk.com" + link);
            }
            if (link.StartsWith("/collection/", StringComparison.OrdinalIgnoreCase))
            {
                return new FeedListRoute(FeedListType.CollectionPageList, ExtractSegment(link, 12));
            }
            if (link.StartsWith("/mp/", StringComparison.OrdinalIgnoreCase))
            {
                return new BrowserRoute(origin, IsHtmlArticle: true);
            }
            if (origin.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || link.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return new BrowserRoute(origin);
            }
            if (origin.Contains("://"))
            {
                return new ExternalUriRoute(origin);
            }

            return null;
        }

        public static AppRoute ParseCard(object tag)
        {
            if (tag is AppRoute route)
            {
                return route;
            }
            if (tag is string str)
            {
                return Parse(str);
            }
            if (tag is SourceFeedModel feed)
            {
                return string.IsNullOrEmpty(feed.Url) ? null : Parse(feed.Url);
            }
            if (tag is IHasTitle model)
            {
                if (string.IsNullOrEmpty(model.Url) || model.Url == "/topic/quickList?quickType=list")
                {
                    return null;
                }

                string url = model.Url;
                if (url == "Login")
                {
                    return new BrowserRoute(UriHelper.LoginUri);
                }
                if (url.StartsWith("/search", StringComparison.OrdinalIgnoreCase)
                    || url.StartsWith("#/search", StringComparison.OrdinalIgnoreCase)
                    || url.StartsWith("coolmarket://search", StringComparison.OrdinalIgnoreCase)
                    || url.StartsWith("coolapk://search", StringComparison.OrdinalIgnoreCase))
                {
                    AppRoute searchRoute = Parse(url);
                    if (searchRoute is SearchRoute sr && string.IsNullOrWhiteSpace(sr.Keyword) && !string.IsNullOrWhiteSpace(model.Title))
                    {
                        return sr with { Keyword = model.Title.Trim() };
                    }
                    return searchRoute;
                }
                if (url.StartsWith("/page", StringComparison.Ordinal) || url.StartsWith('#'))
                {
                    return new DataListRoute(url, model.Title);
                }

                return Parse(url);
            }

            return null;
        }

        private static bool TryParseCardKeyword(string url, out AppRoute route)
        {
            if (url.Contains("我的常去"))
            {
                route = new HistoryRoute(HistoryKind.Recent);
                return true;
            }
            if (url.Contains("浏览历史"))
            {
                route = new HistoryRoute(HistoryKind.Hit);
                return true;
            }
            if (url.Contains("我关注的话题"))
            {
                route = new DataListRoute("#/topic/userFollowTagList", "我关注的话题");
                return true;
            }
            if (url.Contains("我的收藏单"))
            {
                route = null;
                return true;
            }
            if (url.Contains("我的问答"))
            {
                route = new UserFeedsRoute("questionAndAnswer");
                return true;
            }

            route = null;
            return false;
        }

        private static SearchRoute ParseSearchRoute(string link)
        {
            string keyword = string.Empty;
            string searchType = string.Empty;

            int queryIndex = link.IndexOf('?');
            if (queryIndex >= 0 && queryIndex + 1 < link.Length)
            {
                string query = link.Substring(queryIndex + 1);
                foreach (string part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    int eq = part.IndexOf('=');
                    if (eq <= 0) { continue; }
                    string key = part.Substring(0, eq);
                    string rawVal = part.Substring(eq + 1).Replace('+', ' ');
                    string val = Uri.UnescapeDataString(rawVal).Trim();

                    if (key.Equals("q", StringComparison.OrdinalIgnoreCase)
                        || key.Equals("searchValue", StringComparison.OrdinalIgnoreCase)
                        || key.Equals("keyword", StringComparison.OrdinalIgnoreCase)
                        || key.Equals("key", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrEmpty(val))
                        {
                            keyword = val;
                        }
                    }
                    else if (key.Equals("type", StringComparison.OrdinalIgnoreCase)
                        || key.Equals("pageType", StringComparison.OrdinalIgnoreCase))
                    {
                        searchType = val;
                    }
                }
            }

            int pivotIndex = searchType.ToLowerInvariant() switch
            {
                "user" => 1,
                "topic" or "tag" or "feedtopic" => 2,
                "feed" or "all" => 0,
                _ => -1,
            };

            return new SearchRoute(keyword, pivotIndex);
        }

        private static string ExtractSegment(string value, int startIndex)
        {
            int end = value.IndexOf('?', startIndex);
            return end > startIndex ? value.Substring(startIndex, end - startIndex) : value.Substring(startIndex);
        }
    }
}
