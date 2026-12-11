using CoolapkUWP.ViewModels.FeedPages;

namespace CoolapkUWP.Services
{
    public enum FeedShellKind
    {
        Feed,
        Question,
        Vote,
    }

    public enum HistoryKind
    {
        Recent,
        Hit,
    }

    /// <summary>
    /// 强类型应用路由模型：每种目标页用独立 record 表达参数，避免弱类型字段复用和字符串拼接传参。
    /// </summary>
    public abstract record AppRoute;

    public sealed record FeedRoute(string Id, FeedShellKind Kind = FeedShellKind.Feed) : AppRoute;

    public sealed record FeedListRoute(FeedListType ListType, string Id) : AppRoute;

    public sealed record UserSpaceRoute(string UserIdentifier) : AppRoute;

    public sealed record UserFollowRoute(bool IsFollowing, string Uid = null, string DisplayName = "我") : AppRoute;

    public sealed record UserFeedsRoute(string Branch, string Uid = null) : AppRoute;

    public sealed record DataListRoute(string Url, string Title = null, string SubTitle = null) : AppRoute;

    public sealed record SearchRoute(string Keyword, int PivotIndex = -1) : AppRoute;

    public sealed record HistoryRoute(HistoryKind Kind) : AppRoute;

    public sealed record BrowserRoute(string Url, bool IsHtmlArticle = false) : AppRoute;

    public sealed record ImagePreviewRoute(string Url) : AppRoute;

    public sealed record ExternalUriRoute(string Url) : AppRoute;

    public sealed record UnsupportedRoute(string Message = "暂不支持") : AppRoute;
}
