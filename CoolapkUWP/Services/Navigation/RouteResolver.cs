using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Pages.BrowserPages;
using CoolapkUWP.Pages.FeedPages;
using CoolapkUWP.ViewModels.BrowserPages;
using CoolapkUWP.ViewModels.FeedPages;
using System;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public abstract record RouteAction;

    public sealed record NavigatePageAction(Type PageType, object Parameter) : RouteAction;

    public sealed record ShowImageAction(ImageModel Image) : RouteAction;

    public sealed record LaunchUriAction(Uri Uri) : RouteAction;

    public sealed record ShowMessageAction(string Message) : RouteAction;

    /// <summary>
    /// 路由解析器：将强类型 <see cref="AppRoute"/> 转换为具体导航动作（页面+ViewModel、图片预览、外部跳转或提示）。
    /// 新增页面路由时只需在此补充一条匹配分支，无需改动 <see cref="NavigationService"/> 的窗口/分栏分发逻辑。
    /// </summary>
    public sealed class RouteResolver
    {
        private readonly ISettingsService _settings;
        private readonly ICoolapkHttpClient _httpClient;

        public RouteResolver(ISettingsService settings, ICoolapkHttpClient httpClient)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        public async Task<RouteAction> ResolveAsync(AppRoute route)
        {
            switch (route)
            {
                case null:
                    return null;

                case UnsupportedRoute unsupported:
                    return new ShowMessageAction(unsupported.Message ?? "暂不支持");

                case ImagePreviewRoute image:
                    return new ShowImageAction(new ImageModel(image.Url, ImageType.SmallImage));

                case BrowserRoute browser:
                    return browser.IsHtmlArticle
                        ? new NavigatePageAction(typeof(HTMLPage), new HTMLViewModel(browser.Url))
                        : new NavigatePageAction(typeof(BrowserPage), new BrowserViewModel(browser.Url));

                case ExternalUriRoute external:
                {
                    Uri uri = external.Url.ValidateAndGetUri();
                    return uri != null ? new LaunchUriAction(uri) : null;
                }

                case DataListRoute dataList:
                    return new NavigatePageAction(typeof(AdaptivePage), new AdaptiveViewModel(dataList.Url, dataList.Title, dataList.SubTitle));

                case SearchRoute search:
                    return new NavigatePageAction(typeof(SearchingPage), new SearchingViewModel(search.Keyword, search.PivotIndex));

                case HistoryRoute history:
                    return new NavigatePageAction(typeof(AdaptivePage), AdaptiveViewModel.GetHistoryProvider(history.Kind));

                case UserFeedsRoute userFeeds:
                {
                    string uid = userFeeds.Uid ?? _settings.Get<string>(SettingKeys.Uid);
                    return string.IsNullOrEmpty(uid)
                        ? null
                        : new NavigatePageAction(typeof(AdaptivePage), AdaptiveViewModel.GetUserFeedsProvider(uid, userFeeds.Branch));
                }

                case UserFollowRoute follow:
                {
                    string uid = follow.Uid ?? _settings.Get<string>(SettingKeys.Uid);
                    return string.IsNullOrEmpty(uid)
                        ? null
                        : new NavigatePageAction(typeof(AdaptivePage), AdaptiveViewModel.GetUserListProvider(uid, follow.IsFollowing, follow.DisplayName ?? "我"));
                }

                case UserSpaceRoute userSpace:
                {
                    string uid = userSpace.UserIdentifier;
                    if (!int.TryParse(uid, out _))
                    {
                        ApiResult<(string UID, string UserName, string UserAvatar)> userResult = await _httpClient.GetUserInfoByNameAsync(uid);
                        userResult.NotifyOnFailure();
                        uid = userResult.Data.UID;
                    }
                    FeedListViewModel provider = FeedListViewModel.GetProvider(FeedListType.UserPageList, uid);
                    return provider != null ? new NavigatePageAction(typeof(FeedListPage), provider) : null;
                }

                case FeedRoute feed:
                {
                    FeedShellViewModel vm = feed.Kind switch
                    {
                        FeedShellKind.Question => new QuestionViewModel(feed.Id),
                        FeedShellKind.Vote => new VoteViewModel(feed.Id),
                        _ => new FeedDetailViewModel(feed.Id),
                    };
                    return new NavigatePageAction(typeof(FeedShellPage), vm);
                }

                case FeedListRoute feedList:
                {
                    FeedListViewModel provider = FeedListViewModel.GetProvider(feedList.ListType, feedList.Id);
                    return provider != null ? new NavigatePageAction(typeof(FeedListPage), provider) : null;
                }

                default:
                    return null;
            }
        }
    }
}
