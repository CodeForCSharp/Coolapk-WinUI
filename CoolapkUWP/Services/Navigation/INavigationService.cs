using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Pages;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using System;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface INavigationService
    {
        Task<bool> NavigateAsync(DependencyObject element, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null);
        Task<bool> NavigateAsync(MainPage mainPage, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null);
        Task<bool> NavigateAsync(Frame frame, Type pageType, object parameter = null, NavigationTransitionInfo infoOverride = null);
        Task<bool> ShowImageAsync(DependencyObject element, ImageModel image);
        Task<bool> ShowImageAsync(MainPage mainPage, ImageModel image);
        Task<bool> OpenLinkAsync(DependencyObject element, string link);
        Task<bool> OpenLinkAsync(MainPage mainPage, string link, NavigationTarget target = NavigationTarget.Auto);
        Task<bool> OpenLinkAsync(Frame frame, string link);
        Task<bool> NavigateToRouteAsync(Frame frame, MainPage host, NavigationTarget target, CoolapkRoute route);
        bool HandleCardTap(DependencyObject host, object tag);
    }
}
