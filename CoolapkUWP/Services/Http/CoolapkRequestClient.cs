using CoolapkUWP.Data;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Upload;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public sealed class CoolapkRequestClient : ICoolapkRequestClient
    {
        private static readonly JsonContext _jsonContext = JsonContext.Default;
        private readonly ICoolapkHttpClient _httpClient;
        private readonly ILogger _logger;

        public CoolapkRequestClient(ICoolapkHttpClient httpClient, ILoggerFactory loggerFactory)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _logger = (loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory))).CreateLogger(nameof(CoolapkRequestClient));
        }

        public async Task<ApiResult<JsonNode>> GetDataAsync(Uri uri)
        {
            ApiResult<string> raw = await _httpClient.GetStringAsync(uri, "XMLHttpRequest").ConfigureAwait(false);
            if (!raw.IsSuccess || string.IsNullOrEmpty(raw.Data))
            {
                return ApiResult<JsonNode>.Failure(raw.ErrorMessage, raw.StatusCode, raw.Exception);
            }

            JsonObject token;
            try { token = JsonNode.Parse(raw.Data).AsObject(); }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ExceptionToMessage());
                return ApiResult<JsonNode>.Failure("加载失败", raw.StatusCode, ex);
            }

            if (!token.TryGetPropertyValue("data", out JsonNode data) && token.TryGetPropertyValue("message", out JsonNode message))
            {
                return ApiResult<JsonNode>.Failure(message?.ToString(), raw.StatusCode);
            }

            bool hasData = data != null && !string.IsNullOrWhiteSpace(data.ToString());
            return hasData
                ? ApiResult<JsonNode>.Success(data, statusCode: raw.StatusCode)
                : ApiResult<JsonNode>.Failure(statusCode: raw.StatusCode, data: data);
        }

        public async Task<ApiResult<string>> GetStringAsync(Uri uri, string request = "com.coolapk.market")
        {
            ApiResult<string> raw = await _httpClient.GetStringAsync(uri, request).ConfigureAwait(false);
            if (!raw.IsSuccess || string.IsNullOrWhiteSpace(raw.Data))
            {
                return ApiResult<string>.Failure(raw.ErrorMessage ?? "加载失败", raw.StatusCode, raw.Exception, raw.Data);
            }
            return raw;
        }

        public async Task<ApiResult<JsonNode>> PostDataAsync(Uri uri, HttpContent content = null)
        {
            ApiResult<string> raw = await _httpClient.PostAsync(uri, content).ConfigureAwait(false);
            if (!raw.IsSuccess || string.IsNullOrEmpty(raw.Data))
            {
                return ApiResult<JsonNode>.Failure(raw.ErrorMessage, raw.StatusCode, raw.Exception);
            }

            JsonObject token;
            try { token = JsonNode.Parse(raw.Data).AsObject(); }
            catch (Exception ex)
            {
                _logger.LogError(ex, ex.ExceptionToMessage());
                return ApiResult<JsonNode>.Failure("加载失败", raw.StatusCode, ex);
            }

            if (!token.TryGetPropertyValue("data", out JsonNode data) && token.TryGetPropertyValue("message", out JsonNode message))
            {
                bool isSucceed = token.TryGetPropertyValue("error", out JsonNode error) && error.ToInt32Safe() == 0;
                string messageText = message?.ToString();
                return isSucceed
                    ? ApiResult<JsonNode>.Success(token, serverMessage: messageText, statusCode: raw.StatusCode)
                    : ApiResult<JsonNode>.Failure(messageText, raw.StatusCode, data: token, serverMessage: messageText);
            }

            if (data != null && !string.IsNullOrWhiteSpace(data.ToString()))
            {
                return ApiResult<JsonNode>.Success(data, statusCode: raw.StatusCode);
            }

            bool hasToken = token != null && !string.IsNullOrEmpty(token.ToString());
            return hasToken
                ? ApiResult<JsonNode>.Success(token, statusCode: raw.StatusCode)
                : ApiResult<JsonNode>.Failure(statusCode: raw.StatusCode, data: token);
        }

        public async Task<ApiResult<string>> PostStringAsync(Uri uri, HttpContent content = null)
        {
            ApiResult<string> raw = await _httpClient.PostAsync(uri, content).ConfigureAwait(false);
            if (!raw.IsSuccess || string.IsNullOrEmpty(raw.Data))
            {
                return ApiResult<string>.Failure(raw.ErrorMessage ?? "加载失败", raw.StatusCode, raw.Exception);
            }
            return raw;
        }

        public async Task<ApiResult<List<string>>> UploadImagesAsync(IEnumerable<UploadFileFragment> images)
        {
            List<string> responses = new List<string>();
            string errorMessage = null;

            using (MultipartFormDataContent content = new MultipartFormDataContent())
            {
                string json = JsonSerializer.Serialize(images, _jsonContext.UploadFileFragmentArray);
                using (StringContent uploadBucket = new StringContent("image"))
                using (StringContent uploadDir = new StringContent("feed"))
                using (StringContent is_anonymous = new StringContent("0"))
                using (StringContent uploadFileList = new StringContent(json))
                {
                    content.Add(uploadBucket, "uploadBucket");
                    content.Add(uploadDir, "uploadDir");
                    content.Add(is_anonymous, "is_anonymous");
                    content.Add(uploadFileList, "uploadFileList");

                    ApiResult<JsonNode> prepareResult = await PostDataAsync(UriHelper.GetUri(UriType.OSSUploadPrepare), content).ConfigureAwait(false);
                    if (!prepareResult.IsSuccess)
                    {
                        return ApiResult<List<string>>.Failure(prepareResult.ErrorMessage ?? "上传失败", prepareResult.StatusCode, prepareResult.Exception, responses);
                    }

                    UploadPicturePrepareResult data = prepareResult.Data.Deserialize(_jsonContext.UploadPicturePrepareResult);
                    Dictionary<string, UploadFileFragment> imageMap = new Dictionary<string, UploadFileFragment>();
                    foreach (UploadFileFragment fragment in images)
                    {
                        imageMap[fragment.MD5] = fragment;
                    }

                    foreach (UploadFileInfo info in data.FileInfo)
                    {
                        if (!imageMap.TryGetValue(info.MD5, out UploadFileFragment image)) { continue; }
                        using (Stream stream = image.Bytes.GetStream())
                        {
                            string response = await Task.Run(() => OSSUploadHelper.OssUpload(data.UploadPrepareInfo, info, stream, "image/png")).ConfigureAwait(false);
                            if (!string.IsNullOrEmpty(response))
                            {
                                try
                                {
                                    JsonObject token = JsonNode.Parse(response).AsObject();
                                    if (token.TryGetPropertyValue("data", out JsonNode value)
                                        && value.AsObject().TryGetPropertyValue("url", out JsonNode url)
                                        && !string.IsNullOrEmpty(url.ToString()))
                                    {
                                        responses.Add(url.ToString());
                                    }
                                }
                                catch (Exception ex)
                                {
                                    _logger.LogError(ex, ex.ExceptionToMessage());
                                    errorMessage = "上传失败";
                                }
                            }
                        }
                    }
                }
            }

            return errorMessage == null
                ? ApiResult<List<string>>.Success(responses)
                : ApiResult<List<string>>.Failure(errorMessage, data: responses);
        }

        public async Task<bool> CheckLoginAsync()
        {
            ApiResult<JsonNode> result = await GetDataAsync(UriHelper.GetUri(UriType.CheckLoginInfo)).ConfigureAwait(false);
            return result.IsSuccess;
        }

        public static string GetId(JsonNode token, string idName)
        {
            if (token == null) { return string.Empty; }

            JsonObject obj = token.AsObject();

            // 列表首项可能是无 entityId 的装饰卡片（如 configCard），此时返回空字符串即可，
            // 不应抛异常导致整页加载失败。
            if (obj.TryGetPropertyValue(idName, out JsonNode jToken) && !string.IsNullOrEmpty(jToken?.ToString())) { return jToken.ToString(); }
            if (obj.TryGetPropertyValue("entityId", out JsonNode v1) && !string.IsNullOrEmpty(v1?.ToString())) { return v1.ToString(); }
            if (obj.TryGetPropertyValue("id", out JsonNode v2) && !string.IsNullOrEmpty(v2?.ToString())) { return v2.ToString(); }

            return string.Empty;
        }
    }
}
