using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.WinUI;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Services;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels
{
    /// <summary>
    /// 主窗口 Shell ViewModel：管理登录用户信息、通知计数模型，以及带取消防抖的搜索联想。
    /// </summary>
    public partial class MainViewModel : ObservableObject
    {
        private DispatcherQueue _dispatcherQueue;
        private CancellationTokenSource _searchCts;
        private bool _isActivated;

        [ObservableProperty]
        public partial string UserName { get; private set; }

        [ObservableProperty]
        public partial ImageModel UserAvatar { get; private set; }

        public NotificationsModel Notifications => AppServices.NotificationPolling.Model;

        public ObservableCollection<Entity> SearchSuggestions { get; } = new ObservableCollection<Entity>();

        public void Activate(DispatcherQueue dispatcherQueue)
        {
            _dispatcherQueue = dispatcherQueue;
            if (!_isActivated)
            {
                AppServices.Auth.LoginChanged += OnLoginChanged;
                _isActivated = true;
            }

            AppServices.NotificationPolling.Start();
            _ = RefreshUserProfileAsync(isLogin: true);
        }

        public void Deactivate()
        {
            if (_isActivated)
            {
                AppServices.Auth.LoginChanged -= OnLoginChanged;
                _isActivated = false;
            }

            AppServices.NotificationPolling.Stop();
            CancelPendingSearch();
        }

        public void Logout() => AppServices.Auth.Logout();

        public async Task UpdateSearchSuggestionsAsync(string keyword)
        {
            CancelPendingSearch();

            if (string.IsNullOrWhiteSpace(keyword))
            {
                SearchSuggestions.Clear();
                return;
            }

            CancellationTokenSource cts = new CancellationTokenSource();
            _searchCts = cts;
            CancellationToken token = cts.Token;

            try
            {
                await Task.Delay(250, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                (bool isSucceed, JsonNode result) = await Task.Run(() => AppServices.Search.SuggestWordsAsync(keyword), token);
                if (token.IsCancellationRequested) { return; }

                SearchSuggestions.Clear();
                if (!isSucceed || result is not JsonArray array || array.Count == 0) { return; }

                List<Entity> entities = await Task.Run(() => ParseSearchEntities(array), token);
                if (token.IsCancellationRequested) { return; }

                foreach (Entity entity in entities)
                {
                    SearchSuggestions.Add(entity);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                AppServices.CreateLogger(nameof(MainViewModel)).LogDebug(ex, ex.ExceptionToMessage());
            }
        }

        private static List<Entity> ParseSearchEntities(JsonArray array)
        {
            List<Entity> list = new List<Entity>(array.Count);
            foreach (JsonNode node in array)
            {
                switch ((string)node["entityType"])
                {
                    case "apk":
                        list.Add(AppModel.FromJson(node as JsonObject));
                        break;
                    case "searchWord":
                    default:
                        list.Add(SearchWord.FromJson(node as JsonObject));
                        break;
                }
            }
            return list;
        }

        private void OnLoginChanged(string sender, bool isLogin)
        {
            if (_dispatcherQueue != null)
            {
                _ = _dispatcherQueue.EnqueueAsync(() => RefreshUserProfileAsync(isLogin));
            }
            else
            {
                _ = RefreshUserProfileAsync(isLogin);
            }
        }

        private async Task RefreshUserProfileAsync(bool isLogin)
        {
            if (isLogin && await AppServices.Auth.CheckLoginAsync())
            {
                string uid = AppServices.Settings.Get<string>(SettingKeys.Uid);
                if (!string.IsNullOrEmpty(uid))
                {
                    ApiResult<(string UID, string UserName, string UserAvatar)> userResult =
                        await AppServices.HttpClient.GetUserInfoByNameAsync(uid);
                    if (!userResult.IsSuccess) { return; }

                    (string UID, string UserName, string UserAvatar) profile = userResult.Data;
                    if (profile.UID != uid) { return; }

                    UserName = profile.UserName;
                    UserAvatar = new ImageModel(profile.UserAvatar, ImageType.Avatar);
                    return;
                }
            }

            UserName = null;
            UserAvatar = null;
        }

        private void CancelPendingSearch()
        {
            CancellationTokenSource previous = Interlocked.Exchange(ref _searchCts, null);
            if (previous != null)
            {
                previous.Cancel();
                previous.Dispose();
            }
        }
    }
}
