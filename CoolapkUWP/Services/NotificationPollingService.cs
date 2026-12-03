using CoolapkUWP.Common;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CommunityToolkit.WinUI;
using Microsoft.Extensions.Logging;
using System;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface INotificationPollingService
    {
        NotificationsModel Model { get; }
        void Start();
        void Stop();
        Task RefreshAsync();
    }

    /// <summary>
    /// 通知计数轮询服务：受登录状态与窗口生命周期控制，定期刷新并同步 <see cref="NotificationsModel"/>。
    /// </summary>
    public sealed class NotificationPollingService : INotificationPollingService, IDisposable
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(1);

        private readonly INotificationApi _notificationApi;
        private readonly IAuthService _authService;
        private readonly ISettingsService _settings;
        private readonly ILogger _logger;
        private readonly object _gate = new object();

        private CancellationTokenSource _cts;
        private bool _isDisposed;

        public NotificationsModel Model { get; } = new NotificationsModel();

        public NotificationPollingService(
            INotificationApi notificationApi,
            IAuthService authService,
            ISettingsService settings,
            ILoggerFactory loggerFactory)
        {
            _notificationApi = notificationApi ?? throw new ArgumentNullException(nameof(notificationApi));
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _logger = (loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory))).CreateLogger(nameof(NotificationPollingService));

            _authService.LoginChanged += OnLoginChanged;
        }

        public void Start()
        {
            CancellationToken token;
            lock (_gate)
            {
                if (_isDisposed || _cts != null) { return; }
                _cts = new CancellationTokenSource();
                token = _cts.Token;
            }

            _ = RunPollingLoopAsync(token);
        }

        public void Stop()
        {
            CancellationTokenSource cts;
            lock (_gate)
            {
                cts = _cts;
                _cts = null;
            }

            if (cts != null)
            {
                cts.Cancel();
                cts.Dispose();
            }
        }

        public async Task RefreshAsync()
        {
            if (string.IsNullOrEmpty(_settings.Get<string>(SettingKeys.Uid)))
            {
                await RunOnUiAsync(Model.Clear).ConfigureAwait(false);
                return;
            }

            if (!NetworkInterface.GetIsNetworkAvailable()) { return; }

            try
            {
                ApiResult<NotificationNumbersDto> result = await _notificationApi.GetNotificationNumbersAsync().ConfigureAwait(false);
                if (!result.IsSuccess || result.Data == null) { return; }
                await RunOnUiAsync(() => Model.Apply(result.Data)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, ex.ExceptionToMessage());
                await RunOnUiAsync(Model.Clear).ConfigureAwait(false);
            }
        }

        private async Task RunPollingLoopAsync(CancellationToken cancellationToken)
        {
            await RefreshAsync().ConfigureAwait(false);

            try
            {
                using PeriodicTimer timer = new PeriodicTimer(PollInterval);
                while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
                {
                    await RefreshAsync().ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void OnLoginChanged(string sender, bool isLogin)
        {
            if (isLogin)
            {
                _ = RefreshAsync();
            }
            else
            {
                _ = RunOnUiAsync(Model.Clear);
            }
        }

        private static Task RunOnUiAsync(Action action)
        {
            var queue = WindowContext.DispatcherQueue;
            if (queue != null && !queue.HasThreadAccess)
            {
                return queue.EnqueueAsync(action);
            }
            action();
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            if (_isDisposed) { return; }
            _isDisposed = true;
            _authService.LoginChanged -= OnLoginChanged;
            Stop();
            Model.Clear();
        }
    }
}
