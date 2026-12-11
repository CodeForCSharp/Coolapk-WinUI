using CoolapkUWP.Helpers;
using System;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 酷安与外部站点的强类型 API 端点构造器，按业务域分组。
    /// </summary>
    public static class CoolapkEndpoints
    {
        private static Uri ApiBase
            => AppServices.Settings.Get<bool>(SettingKeys.IsUseAPI2) ? UriHelper.Base2Uri : UriHelper.BaseUri;

        private static Uri Build(string relativePath) => new Uri(ApiBase, relativePath);

        private static Uri BuildOld(string relativePath) => new Uri(UriHelper.BaseUri, relativePath);

        private static string OptionalPaging(string firstItem, string lastItem)
            => UriHelper.GetOptionalArg("firstItem", firstItem) + UriHelper.GetOptionalArg("lastItem", lastItem);

        public static class Feed
        {
            public static Uri Create() => Build("/v6/feed/createFeed");

            public static Uri CreateFeedReply(string id) => Build($"/v6/feed/reply?id={id}&type=feed");

            public static Uri CreateReplyReply(string id) => Build($"/v6/feed/reply?id={id}&type=reply");

            public static Uri Detail(string id) => Build($"/v6/feed/detail?id={id}");

            public static Uri ChangeHistoryDetail(string id) => BuildOld($"/v6/feed/{id}");

            public static Uri Replies(string id, string listType, int page, string firstItem = null, string lastItem = null, bool authorOnly = false)
                => Build($"/v6/feed/replyList?id={id}&listType={listType}&page={page}{UriHelper.GetPagingArgs(page, firstItem, lastItem)}&discussMode=1&feedType=feed&blockStatus=0&fromFeedAuthor={(authorOnly ? 1 : 0)}");

            public static Uri HotReplies(string id, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/feed/hotReplyList?id={id}&page={page}{(page > 1 ? $"&firstItem={firstItem}&lastItem={lastItem}" : string.Empty)}&discussMode=1");

            public static Uri ReplyReplies(string id, int page, string lastItem = null)
                => Build($"/v6/feed/replyList?id={id}&listType=&page={page}{(page > 1 ? $"&lastItem={lastItem}" : string.Empty)}&discussMode=0&feedType=feed_reply&blockStatus=0&fromFeedAuthor=0");

            public static Uri Answers(string id, string sort, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/question/answerList?id={id}&sort={sort}&page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri VoteComments(string fid, string extraKey, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/vote/commentList?fid={fid}{UriHelper.GetOptionalArg("extra_key", extraKey)}&page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri CreateUserVote() => Build("/v6/vote/createUserVote");

            public static Uri Like(string id) => BuildOld($"/v6/feed/like?id={id}&detail=0");

            public static Uri Unlike(string id) => BuildOld($"/v6/feed/unlike?id={id}&detail=0");

            public static Uri LikeReply(string id) => BuildOld($"/v6/feed/likeReply?id={id}&detail=0");

            public static Uri UnlikeReply(string id) => BuildOld($"/v6/feed/unLikeReply?id={id}&detail=0");
        }

        public static class User
        {
            public static Uri CheckLoginInfo() => Build("/v6/account/checkLoginInfo?checkInit=1");

            public static Uri MyPageCard() => Build("/v6/account/loadConfig?key=my_page_card_config");

            public static Uri Feeds(string uid, string listType, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/user/{listType}List?uid={uid}&page={page}{OptionalPaging(firstItem, lastItem)}&showAnonymous=0&isIncludeTop=1&showDoing=0");

            public static Uri PageList(string encodedUrl, string encodedTitle, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/page/dataList?url={encodedUrl}&title={encodedTitle}&subTitle=&page={page}{OptionalPaging(firstItem, lastItem)}&pageContext=user_space");

            public static Uri GoodsList(string uid, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/goodsList/list?uid={uid}&page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri HitHistory(int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/user/hitHistoryList?page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri RecentHistory(int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/user/recentHistoryList?page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri List(string listType, string uid, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/user/{listType}?uid={uid}&page={page}{OptionalPaging(firstItem, lastItem)}&isIncludeTop=1");

            public static Uri Space(string uid) => Build($"/v6/user/space?uid={uid}");

            public static Uri Profile(string uid) => Build($"/v6/user/profile?uid={uid}");

            public static Uri Follow(string uid) => Build($"/v6/user/follow?uid={uid}");

            public static Uri Unfollow(string uid) => Build($"/v6/user/unfollow?uid={uid}");
        }

        public static class Discovery
        {
            public static Uri DataList(string encodedUrl, string extraQuery = "")
                => Build($"/v6/page/dataList?url={encodedUrl}{extraQuery}");

            public static Uri IndexPage(string path, int page, string extraPaging = "")
            {
                string join = path.Contains('?') ? "&" : "?";
                return Build($"/v6{path}{join}page={page}{extraPaging}");
            }

            /// <summary>
            /// 将酷安列表/标签/排序项的各类相对地址（/v6/...、/page?...、/page/dataList?...、#/...、原生接口路径等）
            /// 统一规范化为可传给 <see cref="IndexPage"/> 的路径。
            /// </summary>
            public static string NormalizeListPath(string url, string title = null, string subTitle = null, bool preferDataList = false)
            {
                if (string.IsNullOrWhiteSpace(url)) { return string.Empty; }

                string path = url.Trim();
                if (path.StartsWith("/v6/", StringComparison.Ordinal))
                {
                    return path.Substring(3).Replace("#", "%23");
                }
                if (path.StartsWith("url=", StringComparison.Ordinal))
                {
                    path = path.Substring(4);
                }

                if (path.StartsWith("/page/dataList", StringComparison.Ordinal))
                {
                    path = EncodeRawInnerUrlIfNeeded(path, "/page/dataList?url=");
                    return AppendTitleParams(path, title, subTitle).Replace("#", "%23");
                }
                if (path.StartsWith("/page?", StringComparison.Ordinal) || path == "/page")
                {
                    path = "/page/dataList" + path.Substring(5);
                    path = EncodeRawInnerUrlIfNeeded(path, "/page/dataList?url=");
                    return AppendTitleParams(path, title, subTitle).Replace("#", "%23");
                }

                if (!preferDataList && IsDirectApiPath(path))
                {
                    return path.Replace("#", "%23");
                }

                string encodedUrl = Uri.EscapeDataString(path);
                return AppendTitleParams("/page/dataList?url=" + encodedUrl, title, subTitle);
            }

            /// <summary>
            /// 若 /page/dataList?url= 后直接跟着未转义的 #/... 或 /...，把整个内层地址做一次转义，
            /// 防止其中的 ? 与 &amp; 泄露成外层 dataList 的查询参数。
            /// </summary>
            private static string EncodeRawInnerUrlIfNeeded(string path, string prefix)
            {
                if (!path.StartsWith(prefix, StringComparison.Ordinal)) { return path; }
                string inner = path.Substring(prefix.Length);
                if (inner.StartsWith('#') || inner.StartsWith('/'))
                {
                    return prefix + Uri.EscapeDataString(inner);
                }
                return path;
            }

            public static Uri ResolveListUri(
                string url,
                string title = null,
                string subTitle = null,
                int page = 1,
                string firstItem = null,
                string lastItem = null,
                bool preferDataList = false)
            {
                string paging = page > 1 ? OptionalPaging(firstItem, lastItem) : string.Empty;
                return IndexPage(NormalizeListPath(url, title, subTitle, preferDataList), page, paging);
            }

            private static bool IsDirectApiPath(string path)
                => path.StartsWith('/')
                && (path.StartsWith("/main/", StringComparison.Ordinal)
                    || path.StartsWith("/user/", StringComparison.Ordinal)
                    || path.StartsWith("/apk/", StringComparison.Ordinal)
                    || path.StartsWith("/appForum/", StringComparison.Ordinal)
                    || path.StartsWith("/picture/", StringComparison.Ordinal)
                    || path.StartsWith("/topic/", StringComparison.Ordinal)
                    || path.StartsWith("/discovery/", StringComparison.Ordinal));

            private static string AppendTitleParams(string path, string title, string subTitle)
            {
                if (!string.IsNullOrEmpty(title) && !path.Contains("title=", StringComparison.OrdinalIgnoreCase))
                {
                    string join = path.Contains('?') ? "&" : "?";
                    path += $"{join}title={Uri.EscapeDataString(title)}";
                }
                if (!string.IsNullOrEmpty(subTitle) && !path.Contains("subTitle=", StringComparison.OrdinalIgnoreCase))
                {
                    string join = path.Contains('?') ? "&" : "?";
                    path += $"{join}subTitle={Uri.EscapeDataString(subTitle)}";
                }
                return path;
            }

            public static Uri IndexPageNames() => Build("/v6/main/init");

            public static Uri CollectionContents(string id, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/collection/itemList?id={id}&page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri CollectionDetail(string id) => Build($"/v6/collection/detail?id={id}");

            public static Uri CollectionList(string uid, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/collection/list?uid={uid}&page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri CollectionFollow(string id) => Build($"/v6/collection/follow?id={id}");

            public static Uri CollectionUnfollow(string id) => Build($"/v6/collection/unFollow?id={id}");

            public static Uri CollectionLike(string id) => Build($"/v6/collection/like?id={id}");

            public static Uri CollectionUnlike(string id) => Build($"/v6/collection/unLike?id={id}");

            public static Uri DyhDetail(string dyhId) => Build($"/v6/dyh/detail?dyhId={dyhId}");

            public static Uri DyhFeeds(string dyhId, string type, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/dyhArticle/list?dyhId={dyhId}&type={type}&page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri DyhFollow(string dyhId) => Build($"/v6/dyh/follow?dyhId={dyhId}");

            public static Uri DyhUnfollow(string dyhId) => Build($"/v6/dyh/unFollow?dyhId={dyhId}");

            public static Uri ProductDetail(string id) => Build($"/v6/product/detail?id={id}");

            public static Uri ProductDetailByName(string name) => Build($"/v6/product/detail?name={name}");

            public static Uri ProductFeeds(string id, string type, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/page/dataList?url=%2Fpage%3Furl%3D%2Fproduct%2FfeedList&id={id}&type={type}&page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri OperateProductFollow() => Build("/v6/product/changeFollowStatus");

            public static Uri TagDetail(string tag) => Build($"/v6/topic/newTagDetail?tag={tag}");

            public static Uri TopicDetail(string tag) => Build($"/v6/topic/tagDetail?tag={tag}");

            public static Uri TagFeeds(string tag, string listType, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/topic/tagFeedList?tag={tag}&page={page}{OptionalPaging(firstItem, lastItem)}&listType={listType}&blockStatus=0");

            public static Uri TopicFollow(string tag) => Build($"/v6/feed/followTag?tag={tag}");

            public static Uri TopicUnfollow(string tag) => Build($"/v6/feed/unFollowTag?tag={tag}");
        }

        public static class Search
        {
            public static Uri Feeds(string feedType, string sort, string keyword, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/search?type=feed&feedType={feedType}&sort={sort}&searchValue={keyword}&page={page}{UriHelper.GetPagingArgs(page, firstItem, lastItem)}&showAnonymous=-1");

            public static Uri Tags(string keyword, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/search?type=feedTopic&searchValue={keyword}&page={page}{UriHelper.GetPagingArgs(page, firstItem, lastItem)}&showAnonymous=-1");

            public static Uri Users(string keyword, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/search?type=user&searchValue={keyword}&page={page}{UriHelper.GetPagingArgs(page, firstItem, lastItem)}&showAnonymous=-1");

            public static Uri SuggestWords(string keyword)
                => Build($"/v6/search/suggestSearchWordsNew?searchValue={keyword}&type=app");

            public static Uri CreateTags(string query, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/feed/searchTag?q={query}&page={page}{UriHelper.GetPagingArgs(page, firstItem, lastItem)}");

            public static Uri CreateUsers(string query, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/user/search?q={query}&page={page}{UriHelper.GetPagingArgs(page, firstItem, lastItem)}");
        }

        public static class Notification
        {
            public static Uri List(string kind, int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/notification/{kind}?page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri Chats(int page, string firstItem = null, string lastItem = null)
                => Build($"/v6/message/list?page={page}{OptionalPaging(firstItem, lastItem)}");

            public static Uri CheckCount() => Build("/v6/notification/checkCount");
        }

        public static class Media
        {
            public static Uri UploadPrepare() => Build("/v6/upload/ossUploadPrepare");
            public static Uri PlayerGetUrl() => Build("/v6/player/getUrl");
        }

        public static class External
        {
            public static Uri ITHomeFeed(string id)
                => new Uri(UriHelper.ITHomeUri, $"/api/content/getcontentdetail?id={id}");

            public static Uri BilibiliFeed()
                => new Uri(UriHelper.BilibiliUri, "/dynamic_svr/v1/dynamic_svr/get_dynamic_detail");
        }
    }
}
