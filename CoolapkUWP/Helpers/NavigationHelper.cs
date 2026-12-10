using CoolapkUWP.Models.Images;
using CoolapkUWP.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using System;
using System.Threading.Tasks;

namespace CoolapkUWP.Helpers
{
    /// <summary>
    /// 导航扩展方法薄包装，具体路由解析与 Frame 分发由 <see cref="AppServices.Navigation"/> 承担。
    /// </summary>
    internal static class NavigationHelper
    {
        public static Task<bool> NavigateAsync(this DependencyObject host, AppRoute route, NavigationTarget target = NavigationTarget.Auto)
            => AppServices.Navigation.NavigateAsync(host, route, target);

        public static Task<bool> NavigateAsync(this DependencyObject host, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
            => AppServices.Navigation.NavigateAsync(host, pageType, parameter, infoOverride);

        public static Task<bool> ShowImageAsync(this DependencyObject host, ImageModel image)
            => AppServices.Navigation.ShowImageAsync(host, image);

        public static Task<bool> OpenLinkAsync(this DependencyObject host, string link, NavigationTarget target = NavigationTarget.Auto)
            => AppServices.Navigation.OpenLinkAsync(host, link, target);
    }
}
