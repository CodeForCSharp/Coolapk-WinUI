using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface ICoolapkHttpClient
    {
        HttpClient Client { get; }
        void SetRequestHeaders();
        void ApplyDefaultHeaders(HttpRequestMessage request);
        void SetLoginCookie();
        void SetLoginCookie(string uid, string userName, string token);
        void RemoveLoginCookie();
        IEnumerable<(string name, string value)> GetCoolapkCookies(Uri uri);
        Task<ApiResult<string>> GetStringAsync(Uri uri, string request = "XMLHttpRequest");
        Task<ApiResult<string>> PostAsync(Uri uri, HttpContent content);
        Task<ApiResult<T>> SendAndReadAsync<T>(HttpRequestMessage request, Func<HttpResponseMessage, Task<ApiResult<T>>> reader, string requestedWith = "XMLHttpRequest", CancellationToken cancellationToken = default);
        Task<ApiResult<(string UID, string UserName, string UserAvatar)>> GetUserInfoByNameAsync(string name);
    }
}
