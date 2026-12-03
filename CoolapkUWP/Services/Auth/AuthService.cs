using CoolapkUWP.Helpers;
using System;
using System.Threading.Tasks;
using Windows.Foundation;

namespace CoolapkUWP.Services
{
    public sealed class AuthService : IAuthService
    {
        private readonly ISettingsService _settings;
        private readonly ICoolapkHttpClient _httpClient;
        private readonly ICoolapkRequestClient _requestClient;

        public event TypedEventHandler<string, bool> LoginChanged;

        public string CurrentUid => _settings.Get<string>(SettingKeys.Uid);

        public bool IsLoggedIn => !string.IsNullOrEmpty(CurrentUid);

        public AuthService(ISettingsService settings, ICoolapkHttpClient httpClient, ICoolapkRequestClient requestClient)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _requestClient = requestClient ?? throw new ArgumentNullException(nameof(requestClient));

            RestoreCookieFromSettings();
        }

        private void RestoreCookieFromSettings()
        {
            string uid = _settings.Get<string>(SettingKeys.Uid);
            string userName = _settings.Get<string>(SettingKeys.UserName);
            string token = _settings.Get<string>(SettingKeys.Token);

            if (!string.IsNullOrEmpty(uid) && !string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(token))
            {
                _httpClient.SetLoginCookie(uid, userName, token);
                LoginChanged?.Invoke(uid, true);
            }
        }

        public async Task<bool> LoginAsync()
        {
            (string uid, string userName, string token) = ReadCookies();
            if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(userName) || !await _requestClient.CheckLoginAsync())
            {
                Logout();
                return false;
            }

            _settings.Set(SettingKeys.Uid, uid);
            _settings.Set(SettingKeys.Token, token);
            _settings.Set(SettingKeys.UserName, userName);
            LoginChanged?.Invoke(uid, true);
            return true;
        }

        public async Task<bool> LoginAsync(string uid, string userName, string token)
        {
            if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(token))
            {
                return false;
            }

            _httpClient.SetLoginCookie(uid, userName, token);
            if (await _requestClient.CheckLoginAsync())
            {
                _settings.Set(SettingKeys.Uid, uid);
                _settings.Set(SettingKeys.Token, token);
                _settings.Set(SettingKeys.UserName, userName);
                LoginChanged?.Invoke(uid, true);
                return true;
            }

            Logout();
            return false;
        }

        public async Task<bool> CheckLoginAsync()
        {
            (string uid, string userName, string token) = ReadCookies();
            return !string.IsNullOrEmpty(uid)
                && !string.IsNullOrEmpty(token)
                && !string.IsNullOrEmpty(userName)
                && await _requestClient.CheckLoginAsync();
        }

        public void Logout()
        {
            _httpClient.RemoveLoginCookie();
            _settings.Set(SettingKeys.Uid, string.Empty);
            _settings.Set(SettingKeys.Token, string.Empty);
            _settings.Set(SettingKeys.UserName, string.Empty);
            LoginChanged?.Invoke(string.Empty, false);
        }

        private (string uid, string userName, string token) ReadCookies()
        {
            string uid = string.Empty;
            string token = string.Empty;
            string userName = string.Empty;
            foreach ((string name, string value) in _httpClient.GetCoolapkCookies(UriHelper.CoolapkUri))
            {
                switch (name)
                {
                    case "uid":
                        uid = value;
                        break;
                    case "username":
                        userName = value;
                        break;
                    case "token":
                        token = value;
                        break;
                }
            }
            return (uid, userName, token);
        }
    }
}
