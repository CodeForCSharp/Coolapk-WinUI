using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Exceptions;
using CoolapkUWP.Protocol;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public sealed class CoolapkHttpClient : ICoolapkHttpClient
    {
        private readonly ISettingsService _settings;
        private readonly TokenCreator _tokenCreator;
        private readonly ILogger _logger;
        private readonly HttpClientHandler _clientHandler;
        private readonly Action<UISettingChangedType> _uiSettingChangedHandler;
        private SemaphoreSlim _semaphoreSlim;

        public HttpClient Client { get; }

        public CoolapkHttpClient(ISettingsService settings, TokenCreator tokenCreator, ILoggerFactory loggerFactory)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _tokenCreator = tokenCreator ?? throw new ArgumentNullException(nameof(tokenCreator));
            _logger = (loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory))).CreateLogger(nameof(CoolapkHttpClient));

            _semaphoreSlim = new SemaphoreSlim(Math.Max(1, _settings.Get<int>(SettingKeys.SemaphoreSlimCount)));
            _clientHandler = new HttpClientHandler { CookieContainer = new CookieContainer() };
            Client = new HttpClient(_clientHandler);

            _uiSettingChangedHandler = _ => Client?.DefaultRequestHeaders?.ReplaceDarkMode();
            ThemeHelper.UISettingChanged.Add(_uiSettingChangedHandler);

            SetRequestHeaders();
        }

        public void SetSemaphoreSlim(int initialCount)
        {
            Interlocked.Exchange(ref _semaphoreSlim, new SemaphoreSlim(Math.Max(1, initialCount)));
        }

        public void SetLoginCookie()
        {
            string uid = _settings.Get<string>(SettingKeys.Uid);
            string userName = _settings.Get<string>(SettingKeys.UserName);
            string token = _settings.Get<string>(SettingKeys.Token);

            if (!string.IsNullOrEmpty(uid) && !string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(token))
            {
                SetLoginCookie(uid, userName, token);
            }
        }

        public void SetLoginCookie(string uid, string userName, string token)
        {
            if (string.IsNullOrEmpty(uid) || string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(token)) { return; }

            CookieContainer container = _clientHandler.CookieContainer;
            container.Add(new Cookie("uid", uid) { Domain = ".coolapk.com", Path = "/" });
            container.Add(new Cookie("username", userName) { Domain = ".coolapk.com", Path = "/" });
            container.Add(new Cookie("token", token) { Domain = ".coolapk.com", Path = "/" });
        }

        public void RemoveLoginCookie()
        {
            CookieCollection cookies = _clientHandler.CookieContainer.GetCookies(UriHelper.CoolapkUri);
            foreach (Cookie cookie in cookies)
            {
                if (cookie.Name == "uid" || cookie.Name == "username" || cookie.Name == "token")
                {
                    cookie.Expired = true;
                }
            }
        }

        public void SetRequestHeaders()
        {
            string culture = LanguageHelper.GetPrimaryLanguage();

            Client.DefaultRequestHeaders.Clear();
            Client.DefaultRequestHeaders.Add("X-Sdk-Int", TokenCreator.DeviceSdkInt);
            Client.DefaultRequestHeaders.Add("X-Sdk-Locale", culture);
            Client.DefaultRequestHeaders.Add("X-App-Mode", "universal");
            Client.DefaultRequestHeaders.Add("X-App-Channel", "coolapk");
            Client.DefaultRequestHeaders.Add("X-App-Id", "com.coolapk.market");
            Client.DefaultRequestHeaders.Add("X-App-Device", _tokenCreator.DeviceCode);
            Client.DefaultRequestHeaders.Add("X-Dark-Mode", ThemeHelper.IsDarkTheme() ? "1" : "0");
            // v16 服务端会同时校验 UA 和版本头，UA 要和设备码里的机型/构建号一致。
            Client.DefaultRequestHeaders.UserAgent.ParseAdd(TokenCreator.UserAgent);
            Client.DefaultRequestHeaders.Add("X-App-Version", TokenCreator.AppVersion);
            Client.DefaultRequestHeaders.Add("X-App-Supported", TokenCreator.AppCode.ToString());
            Client.DefaultRequestHeaders.Add("X-App-Code", TokenCreator.AppCode.ToString());
            Client.DefaultRequestHeaders.Add("X-Api-Version", "16");
        }

        public IEnumerable<(string name, string value)> GetCoolapkCookies(Uri uri)
        {
            foreach (Cookie item in _clientHandler.CookieContainer.GetCookies(GetHost(uri)))
            {
                if (item.Name == "uid" ||
                    item.Name == "username" ||
                    item.Name == "token")
                {
                    yield return (item.Name, item.Value);
                }
            }
        }

        public async Task<ApiResult<string>> PostAsync(Uri uri, HttpContent content)
        {
            try
            {
                if (await SzlmDuidClient.EnsureIdentityAsync(_tokenCreator, _settings, AppServices.LoggerFactory).ConfigureAwait(false))
                {
                    SetRequestHeaders();
                }

                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = content };
                AddRequestHeaders(request, "XMLHttpRequest");
                using HttpResponseMessage response = await Client.SendAsync(request).ConfigureAwait(false);
                string result = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    LogHttpError(uri, response, result);
                    return ApiResult<string>.Failure($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}", response.StatusCode);
                }
                return ApiResult<string>.Success(result, statusCode: response.StatusCode);
            }
            catch (HttpRequestException e)
            {
                _logger.LogError(e, e.ExceptionToMessage());
                return ApiResult<string>.Failure(e.Message, exception: e);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ExceptionToMessage());
                return ApiResult<string>.Failure(ex.Message, exception: ex);
            }
        }

        public async Task<ApiResult<string>> GetStringAsync(Uri uri, string request = "XMLHttpRequest")
        {
            try
            {
                if (await SzlmDuidClient.EnsureIdentityAsync(_tokenCreator, _settings, AppServices.LoggerFactory).ConfigureAwait(false))
                {
                    SetRequestHeaders();
                }

                using HttpRequestMessage httpRequest = new HttpRequestMessage(HttpMethod.Get, uri);
                AddRequestHeaders(httpRequest, request);
                using HttpResponseMessage response = await Client.SendAsync(httpRequest).ConfigureAwait(false);
                string result = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    LogHttpError(uri, response, result);
                    return ApiResult<string>.Failure($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}", response.StatusCode);
                }
                return ApiResult<string>.Success(result, statusCode: response.StatusCode);
            }
            catch (HttpRequestException e)
            {
                _logger.LogError(e, e.ExceptionToMessage());
                return ApiResult<string>.Failure(e.Message, exception: e);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ExceptionToMessage());
                return ApiResult<string>.Failure(ex.Message, exception: ex);
            }
        }

        public async Task<ApiResult<(string UID, string UserName, string UserAvatar)>> GetUserInfoByNameAsync(string name)
        {
            (string UID, string UserName, string UserAvatar) result = (string.Empty, string.Empty, string.Empty);

            if (string.IsNullOrEmpty(name))
            {
                throw new UserNameErrorException();
            }

            string str = string.Empty;
            try
            {
                str = await Client.GetStringAsync(new Uri($"https://www.coolapk.com/n/{name}")).ConfigureAwait(false);

                JsonObject token = JsonNode.Parse(str).AsObject();
                if (token.TryGetPropertyValue("dataRow", out JsonNode v1))
                {
                    JsonObject dataRow = v1.AsObject();

                    if (dataRow.TryGetPropertyValue("uid", out JsonNode uid))
                    {
                        result.UID = uid.ToString();
                    }

                    if (dataRow.TryGetPropertyValue("username", out JsonNode username))
                    {
                        result.UserName = username.ToString();
                    }

                    if (dataRow.TryGetPropertyValue("userAvatar", out JsonNode userAvatar))
                    {
                        result.UserAvatar = userAvatar.ToString();
                    }

                    return ApiResult<(string UID, string UserName, string UserAvatar)>.Success(result);
                }

                throw new Exception();
            }
            catch (HttpRequestException e)
            {
                _logger.LogError(e, e.ExceptionToMessage());
                return ApiResult<(string UID, string UserName, string UserAvatar)>.Failure(e.Message, exception: e, data: result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ExceptionToMessage());
                if (string.IsNullOrWhiteSpace(str)) { throw; }
                JsonObject o = JsonNode.Parse(str).AsObject();
                if (o == null) { throw; }
                else { throw new CoolapkMessageException(o); }
            }
        }

        public static Uri GetHost(Uri uri) => new Uri("https://" + uri.Host);

        private void AddRequestHeaders(HttpRequestMessage request, string requestName)
        {
            request.Headers.Add("X-App-Token", _tokenCreator.GetToken());
            if (requestName != null) { request.Headers.Add("X-Requested-With", requestName); }
        }

        private void LogHttpError(Uri uri, HttpResponseMessage response, string content)
        {
            string body = string.IsNullOrEmpty(content)
                ? string.Empty
                : $" body={content.Substring(0, Math.Min(500, content.Length))}";
            _logger.LogError($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}: {uri}{body}");
        }
    }

    internal static class HttpRequestHeadersExtensions
    {
        public static void ReplaceDarkMode(this HttpRequestHeaders headers)
        {
            const string name = "X-Dark-Mode";
            _ = headers.Remove(name);
            headers.Add(name, ThemeHelper.IsDarkTheme() ? "1" : "0");
        }
    }
}
