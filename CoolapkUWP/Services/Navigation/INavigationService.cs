using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using System;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface INavigationService
    {
        Task<bool> NavigateAsync(DependencyObject host, AppRoute route, NavigationTarget target = NavigationTarget.Auto);
        Task<bool> NavigateAsync(DependencyObject host, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null);
        Task<bool> ShowImageAsync(DependencyObject host, ImageModel image);
        Task<bool> OpenLinkAsync(DependencyObject host, string link, NavigationTarget target = NavigationTarget.Auto);
        bool HandleCardTap(DependencyObject host, object tag);
    }
}
