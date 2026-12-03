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

    public enum UriType
    {
        DataList,
        CheckLoginInfo,
        CreateFeed,
        CreateFeedReply,
        CreateReplyReply,
        GetAnswers,
        GetAppDetail,
        GetAppFeeds,
        GetCollectionContents,
        GetCollectionDetail,
        GetCollectionList,
        GetDyhDetail,
        GetDyhFeeds,
        GetProductDetail,
        GetProductDetailByName,
        GetProductFeeds,
        GetFeedDetail,
        GetFeedReplies,
        GetFeedInfos,
        GetVoteComments,
        GetChangeHistoryList,
        GetHotReplies,
        GetIndexPage,
        GetIndexPageNames,
        GetMyPageCard,
        GetChats,
        GetNotifications,
        GetNotificationNumbers,
        GetReplyReplies,
        GetSearchWords,
        GetTagDetail,
        GetTagFeeds,
        GetTopicDetail,
        GetDeviceFeeds,
        GetUserFeeds,
        GetUserPageList,
        GetUserGoodsList,
        GetUserHistory,
        GetUserList,
        GetUserRecentHistory,
        GetUserSpace,
        GetUserProfile,
        GetUserFollows,
        PostUserFollow,
        PostTopicFollow,
        PostDyhFollow,
        PostCollectionFollow,
        PostFeedLike,
        PostReplyLike,
        PostCollectionLike,
        PostUserUnfollow,
        PostTopicUnfollow,
        PostDyhUnfollow,
        PostCollectionUnfollow,
        PostFeedUnlike,
        PostReplyUnlike,
        PostCollectionUnlike,
        OperateProductFollow,
        OSSUploadPrepare,
        RequestValidate,
        UploadImage,
        Search,
        SearchFeeds,
        SearchTags,
        SearchUsers,
        SearchWords,
        SearchCreateTags,
        SearchCreateUsers,

        GetDevMyList,
        GetITHomeFeed,
        GetBilibiliFeed
    }

    public static class UriHelper
    {
        private static bool IsUseAPI2 => AppServices.Settings.Get<bool>(SettingKeys.IsUseAPI2);

        public static readonly Uri BaseUri = new Uri("https://api.coolapk.com");
        public static readonly Uri Base2Uri = new Uri("https://api2.coolapk.com");
        public static readonly Uri CoolapkUri = new Uri("https://www.coolapk.com");

        public static readonly Uri ITHomeUri = new Uri("https://qapi.ithome.com");
        public static readonly Uri DevUri = new Uri("https://developer.coolapk.com");
        public static readonly Uri BilibiliUri = new Uri("https://api.vc.bilibili.com");

        public const string LoginUri = "https://account.coolapk.com/auth/loginByCoolapk";

        public static Uri GetUri(UriType type, params object[] args)
        {
            string u = string.Format(GetTemplate(type), args);
            return new Uri(IsUseAPI2 ? Base2Uri : BaseUri, u);
        }

        public static Uri GetOldUri(UriType type, params object[] args)
        {
            string u = string.Format(GetTemplate(type), args);
            return new Uri(BaseUri, u);
        }

        public static Uri GetLinkUri(UriType type, LinkType linkType = LinkType.Coolapk, params object[] args)
        {
            string u = string.Format(GetTemplate(type), args);
            Uri BaseUri;
            switch (linkType)
            {
                case LinkType.ITHome:
                    BaseUri = ITHomeUri;
                    break;
                case LinkType.Coolapk:
                    BaseUri = CoolapkUri;
                    break;
                case LinkType.Bilibili:
                    BaseUri = BilibiliUri;
                    break;
                default:
                    BaseUri = null;
                    break;
            }
            return new Uri(BaseUri, u);
        }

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
        /// 地址里已有的 # / ? = & 要先转掉，否则会被当成外层请求的参数。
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

        private static string GetTemplate(UriType type)
        {
            switch (type)
            {
                case UriType.DataList: return "/v6/page/dataList?url={0}{1}";
                case UriType.CheckLoginInfo: return "/v6/account/checkLoginInfo?checkInit=1";
                case UriType.CreateFeed: return "/v6/feed/createFeed";
                case UriType.CreateFeedReply: return "/v6/feed/reply?id={0}&type=feed";
                case UriType.CreateReplyReply: return "/v6/feed/reply?id={0}&type=reply";
                case UriType.GetAnswers: return "/v6/question/answerList?id={0}&sort={1}&page={2}{3}{4}";
                case UriType.GetAppDetail: return "/v6/apk/detail?id={0}&installed=0";
                case UriType.GetAppFeeds: return "/v6/page/dataList?url=%23/feed/apkCommentList?isIncludeTop=1&id={0}&subTitle=&page={1}{2}{3}";
                case UriType.GetCollectionContents: return "/v6/collection/itemList?id={0}&page={1}{2}";
                case UriType.GetCollectionDetail: return "/v6/collection/detail?id={0}";
                case UriType.GetCollectionList: return "/v6/collection/list?uid={0}&page={1}{2}";
                case UriType.GetDyhDetail: return "/v6/dyh/detail?dyhId={0}";
                case UriType.GetDyhFeeds: return "/v6/dyhArticle/list?dyhId={0}&type={1}&page={2}{3}{4}";
                case UriType.GetProductDetail: return "/v6/product/detail?id={0}";
                case UriType.GetProductDetailByName: return "/v6/product/detail?name={0}";
                case UriType.GetProductFeeds: return "/v6/page/dataList?url=%2Fpage%3Furl%3D%2Fproduct%2FfeedList&id={0}&type={4}&page={1}{2}{3}";
                case UriType.GetFeedDetail: return "/v6/feed/detail?id={0}";
                case UriType.GetFeedReplies: return "/v6/feed/replyList?id={0}&listType={1}&page={2}{3}&discussMode=1&feedType=feed&blockStatus=0&fromFeedAuthor={4}";
                case UriType.GetFeedInfos: return "/v6/feed/{4}List?id={0}&page={1}{2}{3}";
                case UriType.GetVoteComments: return "/v6/vote/commentList?fid={0}{1}&page={2}{3}{4}";
                case UriType.GetChangeHistoryList: return "/v6/feed/changeHistoryList?id={0}";
                case UriType.GetHotReplies: return "/v6/feed/hotReplyList?id={0}&page={1}{2}&discussMode=1";
                case UriType.GetIndexPage: return "/v6{0}{1}page={2}";
                case UriType.GetIndexPageNames: return "/v6/main/init";
                case UriType.GetMyPageCard: return "/v6/account/loadConfig?key=my_page_card_config";
                case UriType.GetChats: return "/v6/message/list?page={0}{1}{2}";
                case UriType.GetNotifications: return "/v6/notification/{0}?page={1}{2}{3}";
                case UriType.GetNotificationNumbers: return "/v6/notification/checkCount";
                case UriType.GetReplyReplies: return "/v6/feed/replyList?id={0}&listType=&page={1}{2}&discussMode=0&feedType=feed_reply&blockStatus=0&fromFeedAuthor=0";
                case UriType.GetSearchWords: return "/v6/search/suggestSearchWordsNew?searchValue={0}&type=app";
                case UriType.GetTagDetail: return "/v6/topic/newTagDetail?tag={0}";
                case UriType.GetTagFeeds: return "/v6/topic/tagFeedList?tag={0}&page={1}{2}{3}&listType={4}&blockStatus=0";
                case UriType.GetTopicDetail: return "/v6/topic/tagDetail?tag={0}";
                case UriType.GetDeviceFeeds: return "/v6/topic/deviceFeedList?tag={0}&page={1}{2}{3}&listType={4}&blockStatus=0";
                case UriType.GetUserFeeds: return "/v6/user/{4}List?uid={0}&page={1}{2}{3}&showAnonymous=0&isIncludeTop=1&showDoing=0";
                case UriType.GetUserPageList: return "/v6/page/dataList?url={0}&title={1}&subTitle=&page={2}{3}{4}&pageContext=user_space";
                case UriType.GetUserGoodsList: return "/v6/goodsList/list?uid={0}&page={1}{2}{3}";
                case UriType.GetUserHistory: return "/v6/user/hitHistoryList?page={0}{1}{2}";
                case UriType.GetUserList: return "/v6/user/{0}?uid={1}&page={2}{3}{4}&isIncludeTop=1";
                case UriType.GetUserRecentHistory: return "/v6/user/recentHistoryList?page={0}{1}{2}";
                case UriType.GetUserSpace: return "/v6/user/space?uid={0}";
                case UriType.GetUserProfile: return "/v6/user/profile?uid={0}";
                case UriType.GetUserFollows: return "/v6/user/{0}?uid={1}&page={2}";
                case UriType.PostUserFollow: return "/v6/user/follow?uid={0}";
                case UriType.PostTopicFollow: return "/v6/feed/followTag?tag={0}";
                case UriType.PostDyhFollow: return "/v6/dyh/follow?dyhId={0}";
                case UriType.PostCollectionFollow: return "/v6/collection/follow?id={0}";
                case UriType.PostFeedLike: return "/v6/feed/like?id={0}&detail=0";
                case UriType.PostReplyLike: return "/v6/feed/likeReply?id={0}&detail=0";
                case UriType.PostCollectionLike: return "/v6/collection/like?id={0}";
                case UriType.PostUserUnfollow: return "/v6/user/unfollow?uid={0}";
                case UriType.PostDyhUnfollow: return "/v6/dyh/unFollow?dyhId={0}";
                case UriType.PostTopicUnfollow: return "/v6/feed/unFollowTag?tag={0}";
                case UriType.PostCollectionUnfollow: return "/v6/collection/unFollow?id={0}";
                case UriType.PostFeedUnlike: return "/v6/feed/unlike?id={0}&detail=0";
                case UriType.PostReplyUnlike: return "/v6/feed/unLikeReply?id={0}&detail=0";
                case UriType.PostCollectionUnlike: return "/v6/collection/unLike?id={0}";
                case UriType.OperateProductFollow: return "/v6/product/changeFollowStatus";
                case UriType.OSSUploadPrepare: return "/v6/upload/ossUploadPrepare";
                case UriType.RequestValidate: return "/v6/account/requestValidate";
                case UriType.UploadImage: return "/v6/feed/uploadImage?fieldName=picFile&uploadDir={0}";
                case UriType.Search: return "/v6/search?type={0}&searchValue={1}&page={2}{3}&showAnonymous=-1";
                case UriType.SearchFeeds: return "/v6/search?type=feed&feedType={0}&sort={1}&searchValue={2}&page={3}{4}&showAnonymous=-1";
                case UriType.SearchTags: return "/v6/search?type=feedTopic&searchValue={0}&page={1}{2}&showAnonymous=-1";
                case UriType.SearchUsers: return "/v6/search?type=user&searchValue={0}&page={1}{2}&showAnonymous=-1";
                case UriType.SearchWords: return "/v6/search/suggestSearchWordsNew?searchValue={0}&type=app";
                case UriType.SearchCreateTags: return "/v6/feed/searchTag?q={0}&page={1}{2}";
                case UriType.SearchCreateUsers: return "/v6/user/search?q={0}&page={1}{2}";
                //开发者中心
                case UriType.GetDevMyList: return "/do?c=apk&m=myList&listType={0}&p={1}";
                //IT之家
                case UriType.GetITHomeFeed: return "/api/content/getcontentdetail?id={0}";
                //BibiBili
                case UriType.GetBilibiliFeed: return "/dynamic_svr/v1/dynamic_svr/get_dynamic_detail";
                default: throw new ArgumentException($"{typeof(UriType).FullName}值错误");
            }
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
