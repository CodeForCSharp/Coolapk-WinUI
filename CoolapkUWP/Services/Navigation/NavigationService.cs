using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Pages;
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
    /// 统一导航服务：结合 <see cref="RouteResolver"/> 与 <see cref="PaneNavigation"/> 完成目标 Frame 分发与页面跳转。
    /// </summary>
    public sealed class NavigationService : INavigationService
    {
        private readonly RouteResolver _resolver;
        private readonly IShellStatusService _shellStatus;
        private readonly ILogger _logger;

        public NavigationService(
            ISettingsService settings,
            ICoolapkHttpClient httpClient,
            IShellStatusService shellStatus,
            ILoggerFactory loggerFactory)
        {
            _resolver = new RouteResolver(settings, httpClient);
            _shellStatus = shellStatus ?? throw new ArgumentNullException(nameof(shellStatus));
            _logger = (loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory))).CreateLogger(nameof(NavigationService));
        }

        public async Task<bool> NavigateAsync(DependencyObject host, AppRoute route, NavigationTarget target = NavigationTarget.Auto)
        {
            RouteAction action = await _resolver.ResolveAsync(route);
            switch (action)
            {
                case null:
                    return false;

                case ShowMessageAction message:
                    _shellStatus.ShowMessage(message.Message);
                    return true;

                case ShowImageAction image:
                    return await ShowImageAsync(host, image.Image);

                case LaunchUriAction launch:
                {
                    Frame launcherHost = host as Frame ?? ResolveMainPage(host)?.NavigationViewFrame;
                    return launcherHost != null
                        && await launcherHost.DispatcherQueue.EnqueueAsync(async () => await Launcher.LaunchUriAsync(launch.Uri));
                }

                case NavigatePageAction page:
                {
                    Frame destination = ResolveDestinationFrame(host, target, page.PageType);
                    return destination != null && await NavigateFrameAsync(destination, page.PageType, page.Parameter);
                }

                default:
                    return false;
            }
        }

        public Task<bool> NavigateAsync(DependencyObject host, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
        {
            Frame destination = host is Frame directFrame
                ? directFrame
                : ResolveMainPage(host).ResolveFrame(NavigationTarget.Auto, pageType);
            return NavigateFrameAsync(destination, pageType, parameter, infoOverride);
        }

        public Task<bool> ShowImageAsync(DependencyObject host, ImageModel image)
        {
            MainPage mainPage = ResolveMainPage(host);
            return mainPage.DispatcherQueue.EnqueueAsync(() => mainPage.Frame.Navigate(typeof(ShowImagePage), image));
        }

        public Task<bool> OpenLinkAsync(DependencyObject host, string link, NavigationTarget target = NavigationTarget.Auto)
            => NavigateAsync(host, CoolapkUriRouter.Parse(link), target);

        public bool HandleCardTap(DependencyObject host, object tag)
        {
            AppRoute route = CoolapkUriRouter.ParseCard(tag);
            if (route == null)
            {
                return false;
            }

            _ = NavigateAsync(host, route);
            return true;
        }

        private async Task<bool> NavigateFrameAsync(Frame frame, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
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

        private static Frame ResolveDestinationFrame(DependencyObject host, NavigationTarget target, Type pageType)
        {
            if (host is Frame directFrame)
            {
                return directFrame;
            }

            MainPage mainPage = ResolveMainPage(host);
            // 从侧栏里点开的链接继续留在侧栏，避免把主栏的列表换掉。
            NavigationTarget effectiveTarget = target == NavigationTarget.Auto && host is not MainPage && PaneNavigation.Hosts(host)
                ? NavigationTarget.Detail
                : target;
            return mainPage.ResolveFrame(effectiveTarget, pageType);
        }

        private static MainPage ResolveMainPage(DependencyObject host)
            => host is MainPage page ? page : host?.FindAscendant<MainPage>() ?? App.MainPage;
    }
}
