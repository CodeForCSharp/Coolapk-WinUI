using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Pages;
using CoolapkUWP.Pages.BrowserPages;
using CoolapkUWP.Pages.FeedPages;
using CoolapkUWP.ViewModels.BrowserPages;
using CoolapkUWP.ViewModels.FeedPages;
using CommunityToolkit.WinUI;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using System;
using System.Threading.Tasks;
using Launcher = Windows.System.Launcher;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 统一导航服务：接收 <see cref="CoolapkRoute"/> 或页面类型，结合 <see cref="PaneNavigation"/> 完成目标 Frame 分发。
    /// </summary>
    public sealed class NavigationService : INavigationService
    {
        private readonly ISettingsService _settings;
        private readonly ICoolapkHttpClient _httpClient;
        private readonly IShellStatusService _shellStatus;
        private readonly ILogger _logger;

        public NavigationService(
            ISettingsService settings,
            ICoolapkHttpClient httpClient,
            IShellStatusService shellStatus,
            ILoggerFactory loggerFactory)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _shellStatus = shellStatus ?? throw new ArgumentNullException(nameof(shellStatus));
            _logger = (loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory))).CreateLogger(nameof(NavigationService));
        }

        public Task<bool> NavigateAsync(DependencyObject element, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
            => NavigateAsync(ResolveMainPage(element), pageType, parameter, infoOverride);

        public Task<bool> NavigateAsync(MainPage mainPage, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
        {
            Frame frame = mainPage.ResolveFrame(NavigationTarget.Auto, pageType);
            return NavigateAsync(frame, pageType, parameter, infoOverride);
        }

        public async Task<bool> NavigateAsync(Frame frame, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
        {
            try
            {
                return await frame.DispatcherQueue.EnqueueAsync(() =>
                    infoOverride is null
                        ? frame.Navigate(pageType, parameter)
                        : frame.Navigate(pageType, parameter, infoOverride));
            }
            catch (Exception e)
            {
                _logger.LogError(e, e.ExceptionToMessage());
                return false;
            }
        }

        public Task<bool> ShowImageAsync(DependencyObject element, ImageModel image)
            => ShowImageAsync(ResolveMainPage(element), image);

        public Task<bool> ShowImageAsync(MainPage mainPage, ImageModel image)
            => mainPage.DispatcherQueue.EnqueueAsync(() => mainPage.Frame.Navigate(typeof(ShowImagePage), image));

        public Task<bool> OpenLinkAsync(DependencyObject element, string link)
        {
            MainPage mainPage = ResolveMainPage(element);
            // 从侧栏里点开的链接继续留在侧栏，避免把主栏的列表换掉。
            NavigationTarget target = PaneNavigation.Hosts(element) ? NavigationTarget.Detail : NavigationTarget.Auto;
            return OpenLinkAsync(mainPage, link, target);
        }

        public Task<bool> OpenLinkAsync(MainPage mainPage, string link, NavigationTarget target = NavigationTarget.Auto)
            => NavigateToRouteAsync(mainPage.NavigationViewFrame, mainPage, target, CoolapkUriRouter.Parse(link));

        public Task<bool> OpenLinkAsync(Frame frame, string link)
            => NavigateToRouteAsync(frame, null, NavigationTarget.Primary, CoolapkUriRouter.Parse(link));

        public bool HandleCardTap(DependencyObject host, object tag)
        {
            CoolapkRoute route = CoolapkUriRouter.ParseCard(tag);
            if (route.Kind == CoolapkRouteKind.None)
            {
                return false;
            }

            MainPage mainPage = ResolveMainPage(host);
            NavigationTarget target = PaneNavigation.Hosts(host) ? NavigationTarget.Detail : NavigationTarget.Auto;
            _ = NavigateToRouteAsync(mainPage.NavigationViewFrame, mainPage, target, route);
            return true;
        }

        public async Task<bool> NavigateToRouteAsync(Frame frame, MainPage host, NavigationTarget target, CoolapkRoute route)
        {
            if (route == null || route.Kind == CoolapkRouteKind.None)
            {
                return false;
            }

            switch (route.Kind)
            {
                case CoolapkRouteKind.Unsupported:
                    _shellStatus.ShowMessage(route.Title ?? "暂不支持");
                    return true;

                case CoolapkRouteKind.ImagePreview:
                    MainPage owner = host ?? frame?.FindAscendant<MainPage>() ?? App.MainPage;
                    return await ShowImageAsync(owner, new ImageModel(route.Target, ImageType.SmallImage));

                case CoolapkRouteKind.WebBrowser:
                    return await NavigateResolvedAsync(frame, host, target, typeof(BrowserPage), new BrowserViewModel(route.Target));

                case CoolapkRouteKind.HtmlArticle:
                    return await NavigateResolvedAsync(frame, host, target, typeof(HTMLPage), new HTMLViewModel(route.Target));

                case CoolapkRouteKind.ExternalUri:
                {
                    Uri uri = route.Target.ValidateAndGetUri();
                    if (uri == null) { return false; }
                    Frame launcherHost = frame ?? host?.NavigationViewFrame;
                    return await launcherHost.DispatcherQueue.EnqueueAsync(async () => await Launcher.LaunchUriAsync(uri));
                }

                case CoolapkRouteKind.AdaptivePage:
                    return await NavigateResolvedAsync(frame, host, target, typeof(AdaptivePage), new AdaptiveViewModel(route.Target));

                case CoolapkRouteKind.HistoryList:
                    return await NavigateResolvedAsync(frame, host, target, typeof(AdaptivePage), AdaptiveViewModel.GetHistoryProvider(route.Target));

                case CoolapkRouteKind.UserFeeds:
                {
                    string uid = _settings.Get<string>(SettingKeys.Uid);
                    if (string.IsNullOrEmpty(uid)) { return false; }
                    return await NavigateResolvedAsync(frame, host, target, typeof(AdaptivePage), AdaptiveViewModel.GetUserFeedsProvider(uid, route.Target));
                }

                case CoolapkRouteKind.UserFollowList:
                {
                    string uid = _settings.Get<string>(SettingKeys.Uid);
                    return await NavigateResolvedAsync(frame, host, target, typeof(AdaptivePage), AdaptiveViewModel.GetUserListProvider(uid, route.Flag, "我"));
                }

                case CoolapkRouteKind.UserSpace:
                {
                    string uid = route.Target;
                    if (!int.TryParse(uid, out _))
                    {
                        ApiResult<(string UID, string UserName, string UserAvatar)> userResult = await _httpClient.GetUserInfoByNameAsync(uid);
                        userResult.NotifyOnFailure();
                        uid = userResult.Data.UID;
                    }
                    return await NavigateFeedListAsync(frame, host, target, FeedListType.UserPageList, uid);
                }

                case CoolapkRouteKind.FeedDetail:
                    return await NavigateResolvedAsync(frame, host, target, typeof(FeedShellPage), new FeedDetailViewModel(route.Target));

                case CoolapkRouteKind.Question:
                    return await NavigateResolvedAsync(frame, host, target, typeof(FeedShellPage), new QuestionViewModel(route.Target));

                case CoolapkRouteKind.Vote:
                    return await NavigateResolvedAsync(frame, host, target, typeof(FeedShellPage), new VoteViewModel(route.Target));

                case CoolapkRouteKind.TagFeedList:
                    return await NavigateFeedListAsync(frame, host, target, FeedListType.TagPageList, route.Target);

                case CoolapkRouteKind.DyhFeedList:
                    return await NavigateFeedListAsync(frame, host, target, FeedListType.DyhPageList, route.Target);

                case CoolapkRouteKind.ProductFeedList:
                    return await NavigateFeedListAsync(frame, host, target, FeedListType.ProductPageList, route.Target);

                case CoolapkRouteKind.CollectionFeedList:
                    return await NavigateFeedListAsync(frame, host, target, FeedListType.CollectionPageList, route.Target);

                default:
                    return false;
            }
        }

        private async Task<bool> NavigateFeedListAsync(Frame frame, MainPage host, NavigationTarget target, FeedListType listType, string id)
        {
            FeedListViewModel provider = FeedListViewModel.GetProvider(listType, id);
            return provider != null && await NavigateResolvedAsync(frame, host, target, typeof(FeedListPage), provider);
        }

        private Task<bool> NavigateResolvedAsync(Frame frame, MainPage host, NavigationTarget target, Type pageType, object parameter)
        {
            Frame destination = host?.ResolveFrame(target, pageType) ?? frame;
            return NavigateAsync(destination, pageType, parameter);
        }

        private static MainPage ResolveMainPage(DependencyObject element)
            => element is MainPage page ? page : element?.FindAscendant<MainPage>() ?? App.MainPage;
    }
}
