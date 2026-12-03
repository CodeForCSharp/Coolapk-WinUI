using CoolapkUWP.Helpers;
using CoolapkUWP.Protocol;
using Microsoft.Extensions.Logging;
using System;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 轻量级 NativeAOT 友好的组合根：显式装配基础设施与业务服务，避免静态 Helper 间的循环耦合。
    /// </summary>
    public static class AppServices
    {
        public static ILoggerFactory LoggerFactory { get; } = new LoggerFactory(new ILoggerProvider[] { new FileLoggerProvider() });

        public static ISettingsService Settings { get; } = new LocalSettingsService();

        public static IShellStatusService ShellStatus { get; } = new ShellStatusService();

        public static TokenCreator TokenCreator { get; } = new TokenCreator(Settings);

        public static ICoolapkHttpClient HttpClient { get; } = new CoolapkHttpClient(Settings, TokenCreator, LoggerFactory);

        public static ICoolapkRequestClient RequestClient { get; } = new CoolapkRequestClient(HttpClient, LoggerFactory);

        public static IAuthService Auth { get; } = new AuthService(Settings, HttpClient, RequestClient);

        public static IFeedApi Feeds { get; } = new FeedApi(RequestClient);

        public static IUserApi Users { get; } = new UserApi(RequestClient);

        public static IDiscoveryApi Discovery { get; } = new DiscoveryApi(RequestClient);

        public static ISearchApi Search { get; } = new SearchApi(RequestClient);

        public static INotificationApi Notifications { get; } = new NotificationApi(RequestClient);

        public static INotificationPollingService NotificationPolling { get; } = new NotificationPollingService(Notifications, Auth, Settings, LoggerFactory);

        public static INavigationService Navigation { get; } = new NavigationService(Settings, HttpClient, ShellStatus, LoggerFactory);

        private static readonly Lazy<IImageCacheService> _imageCache =
            new Lazy<IImageCacheService>(() => new ImageCacheService(Settings, HttpClient, LoggerFactory));

        public static IImageCacheService ImageCache => _imageCache.Value;

        public static ILogger CreateLogger(string categoryName) => LoggerFactory.CreateLogger(categoryName);

        public static ILogger<T> CreateLogger<T>() => LoggerFactory.CreateLogger<T>();
    }
}
