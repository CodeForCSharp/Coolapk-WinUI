using CoolapkUWP.Models.Upload;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface ICoolapkRequestClient
    {
        Task<ApiResult<T>> GetAsync<T>(Uri uri, CancellationToken cancellationToken = default);
        Task<ApiResult<List<T>>> GetListAsync<T>(Uri uri, CancellationToken cancellationToken = default);
        Task<ApiResult<T>> PostAsync<T>(Uri uri, HttpContent content = null, CancellationToken cancellationToken = default);
        Task<ApiResult<JsonNode>> GetDataAsync(Uri uri);
        Task<ApiResult<string>> GetStringAsync(Uri uri, string request = "com.coolapk.market");
        Task<ApiResult<JsonNode>> PostDataAsync(Uri uri, HttpContent content = null);
        Task<ApiResult<string>> PostStringAsync(Uri uri, HttpContent content = null);
        Task<ApiResult<List<string>>> UploadImagesAsync(IEnumerable<UploadFileFragment> images);
        Task<bool> CheckLoginAsync();
    }
}
