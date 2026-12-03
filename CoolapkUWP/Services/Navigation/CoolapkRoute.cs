namespace CoolapkUWP.Services
{
    public enum CoolapkRouteKind
    {
        None,
        FeedDetail,
        Question,
        Vote,
        UserSpace,
        UserFollowList,
        UserFeeds,
        TagFeedList,
        DyhFeedList,
        ProductFeedList,
        CollectionFeedList,
        AdaptivePage,
        HistoryList,
        ImagePreview,
        HtmlArticle,
        WebBrowser,
        ExternalUri,
        Unsupported
    }

    public sealed record CoolapkRoute(
        CoolapkRouteKind Kind,
        string Target = null,
        string Title = null,
        bool Flag = false);
}
