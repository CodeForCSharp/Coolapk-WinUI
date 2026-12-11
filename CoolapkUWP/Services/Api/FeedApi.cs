using System;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface IFeedApi
    {
        Task<ApiResult<JsonNode>> GetDetailAsync(string id);
        Task<ApiResult<JsonNode>> CreateFeedAsync(HttpContent content);
        Task<ApiResult<JsonNode>> CreateFeedReplyAsync(string id, HttpContent content);
        Task<ApiResult<JsonNode>> CreateReplyReplyAsync(string id, HttpContent content);
        Task<ApiResult<JsonNode>> SetFeedLikeAsync(string id, bool like, HttpContent content);
        Task<ApiResult<JsonNode>> SetReplyLikeAsync(string id, bool like, HttpContent content);
        Task<ApiResult<JsonNode>> CreateUserVoteAsync(HttpContent content);
        Task<ApiResult<JsonNode>> GetVideoPlayUrlAsync(string requestParams);
    }

    public sealed class FeedApi : IFeedApi
    {
        private readonly ICoolapkRequestClient _requestClient;

        public FeedApi(ICoolapkRequestClient requestClient)
        {
            _requestClient = requestClient ?? throw new ArgumentNullException(nameof(requestClient));
        }

        public Task<ApiResult<JsonNode>> GetDetailAsync(string id)
        {
            Uri uri = !string.IsNullOrEmpty(id) && id.Contains("changeHistoryDetail")
                ? CoolapkEndpoints.Feed.ChangeHistoryDetail(id)
                : CoolapkEndpoints.Feed.Detail(id);
            return _requestClient.GetDataAsync(uri);
        }

        public Task<ApiResult<JsonNode>> CreateFeedAsync(HttpContent content)
            => _requestClient.PostDataAsync(CoolapkEndpoints.Feed.Create(), content);

        public Task<ApiResult<JsonNode>> CreateFeedReplyAsync(string id, HttpContent content)
            => _requestClient.PostDataAsync(CoolapkEndpoints.Feed.CreateFeedReply(id), content);

        public Task<ApiResult<JsonNode>> CreateReplyReplyAsync(string id, HttpContent content)
            => _requestClient.PostDataAsync(CoolapkEndpoints.Feed.CreateReplyReply(id), content);

        public Task<ApiResult<JsonNode>> SetFeedLikeAsync(string id, bool like, HttpContent content)
        {
            Uri uri = like ? CoolapkEndpoints.Feed.Like(id) : CoolapkEndpoints.Feed.Unlike(id);
            return _requestClient.PostDataAsync(uri, content);
        }

        public Task<ApiResult<JsonNode>> SetReplyLikeAsync(string id, bool like, HttpContent content)
        {
            Uri uri = like ? CoolapkEndpoints.Feed.LikeReply(id) : CoolapkEndpoints.Feed.UnlikeReply(id);
            return _requestClient.PostDataAsync(uri, content);
        }

        public Task<ApiResult<JsonNode>> CreateUserVoteAsync(HttpContent content)
            => _requestClient.PostDataAsync(CoolapkEndpoints.Feed.CreateUserVote(), content);

        public Task<ApiResult<JsonNode>> GetVideoPlayUrlAsync(string requestParams)
        {
            FormUrlEncodedContent content = new FormUrlEncodedContent(new[]
            {
                new System.Collections.Generic.KeyValuePair<string, string>("params", requestParams ?? string.Empty)
            });
            return _requestClient.PostDataAsync(CoolapkEndpoints.Media.PlayerGetUrl(), content);
        }
    }
}
