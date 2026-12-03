using CoolapkUWP.Models.Images;
using CoolapkUWP.Pages;
using CoolapkUWP.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
        public static Task<bool> NavigateAsync(this DependencyObject element, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
            => AppServices.Navigation.NavigateAsync(element, pageType, parameter, infoOverride);

        public static Task<bool> NavigateAsync(this MainPage mainPage, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
            => AppServices.Navigation.NavigateAsync(mainPage, pageType, parameter, infoOverride);

        public static Task<bool> NavigateAsync(this Frame frame, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null)
            => AppServices.Navigation.NavigateAsync(frame, pageType, parameter, infoOverride);

        public static Task<bool> ShowImageAsync(this DependencyObject element, ImageModel image)
            => AppServices.Navigation.ShowImageAsync(element, image);

        public static Task<bool> ShowImageAsync(this MainPage mainPage, ImageModel image)
            => AppServices.Navigation.ShowImageAsync(mainPage, image);

        public static Task<bool> OpenLinkAsync(this DependencyObject element, string link)
            => AppServices.Navigation.OpenLinkAsync(element, link);

        public static Task<bool> OpenLinkAsync(this MainPage mainPage, string link)
            => AppServices.Navigation.OpenLinkAsync(mainPage, link, NavigationTarget.Auto);

        public static Task<bool> OpenLinkAsync(this MainPage mainPage, string link, NavigationTarget target)
            => AppServices.Navigation.OpenLinkAsync(mainPage, link, target);

        public static Task<bool> OpenLinkAsync(this Frame frame, string link)
            => AppServices.Navigation.OpenLinkAsync(frame, link);
    }
}
