using CoolapkUWP.Data.Dtos;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface IDiscoveryApi
    {
        Task<ApiResult<ProductDetailDto>> GetProductDetailByNameAsync(string name, CancellationToken cancellationToken = default);
        Task<ApiResult<ProductDetailDto>> GetProductDetailAsync(string id, CancellationToken cancellationToken = default);
        Task<ApiResult<JsonNode>> GetTopicDetailAsync(string tag);
        Task<ApiResult<JsonNode>> GetIndexPageAsync(string path, int page);
        Task<ApiResult<JsonNode>> GetIndexPageNamesAsync();
        Task<ApiResult<JsonNode>> GetDataListAsync(string encodedUrl, string extraQuery = "");
        Task<ApiResult<List<CollectionContentsDto>>> GetCollectionContentsAsync(string id, int page = 1, CancellationToken cancellationToken = default);
        Task<ApiResult<JsonNode>> SetTopicFollowAsync(string tag, bool follow);
        Task<ApiResult<JsonNode>> SetDyhFollowAsync(string dyhId, bool follow);
        Task<ApiResult<JsonNode>> SetCollectionFollowAsync(string id, bool follow);
        Task<ApiResult<JsonNode>> SetCollectionLikeAsync(string id, bool like);
        Task<ApiResult<JsonNode>> SetProductFollowAsync(HttpContent content);
    }

    public sealed class DiscoveryApi : IDiscoveryApi
    {
        private readonly ICoolapkRequestClient _requestClient;

        public DiscoveryApi(ICoolapkRequestClient requestClient)
        {
            _requestClient = requestClient ?? throw new ArgumentNullException(nameof(requestClient));
        }

        public Task<ApiResult<ProductDetailDto>> GetProductDetailByNameAsync(string name, CancellationToken cancellationToken = default)
            => _requestClient.GetAsync<ProductDetailDto>(CoolapkEndpoints.Discovery.ProductDetailByName(name), cancellationToken);

        public Task<ApiResult<ProductDetailDto>> GetProductDetailAsync(string id, CancellationToken cancellationToken = default)
            => _requestClient.GetAsync<ProductDetailDto>(CoolapkEndpoints.Discovery.ProductDetail(id), cancellationToken);

        public Task<ApiResult<JsonNode>> GetTopicDetailAsync(string tag)
            => _requestClient.GetDataAsync(CoolapkEndpoints.Discovery.TopicDetail(tag));

        public Task<ApiResult<JsonNode>> GetIndexPageAsync(string path, int page)
            => _requestClient.GetDataAsync(CoolapkEndpoints.Discovery.IndexPage(path, page));

        public Task<ApiResult<JsonNode>> GetIndexPageNamesAsync()
            => _requestClient.GetDataAsync(CoolapkEndpoints.Discovery.IndexPageNames());

        public Task<ApiResult<JsonNode>> GetDataListAsync(string encodedUrl, string extraQuery = "")
            => _requestClient.GetDataAsync(CoolapkEndpoints.Discovery.DataList(encodedUrl, extraQuery));

        public Task<ApiResult<List<CollectionContentsDto>>> GetCollectionContentsAsync(string id, int page = 1, CancellationToken cancellationToken = default)
            => _requestClient.GetListAsync<CollectionContentsDto>(CoolapkEndpoints.Discovery.CollectionContents(id, page), cancellationToken);

        public Task<ApiResult<JsonNode>> SetTopicFollowAsync(string tag, bool follow)
        {
            Uri uri = follow ? CoolapkEndpoints.Discovery.TopicFollow(tag) : CoolapkEndpoints.Discovery.TopicUnfollow(tag);
            return _requestClient.GetDataAsync(uri);
        }

        public Task<ApiResult<JsonNode>> SetDyhFollowAsync(string dyhId, bool follow)
        {
            Uri uri = follow ? CoolapkEndpoints.Discovery.DyhFollow(dyhId) : CoolapkEndpoints.Discovery.DyhUnfollow(dyhId);
            return _requestClient.GetDataAsync(uri);
        }

        public Task<ApiResult<JsonNode>> SetCollectionFollowAsync(string id, bool follow)
        {
            Uri uri = follow ? CoolapkEndpoints.Discovery.CollectionFollow(id) : CoolapkEndpoints.Discovery.CollectionUnfollow(id);
            return _requestClient.GetDataAsync(uri);
        }

        public Task<ApiResult<JsonNode>> SetCollectionLikeAsync(string id, bool like)
        {
            Uri uri = like ? CoolapkEndpoints.Discovery.CollectionLike(id) : CoolapkEndpoints.Discovery.CollectionUnlike(id);
            return _requestClient.GetDataAsync(uri);
        }

        public Task<ApiResult<JsonNode>> SetProductFollowAsync(HttpContent content)
            => _requestClient.PostDataAsync(CoolapkEndpoints.Discovery.OperateProductFollow(), content);
    }
}
