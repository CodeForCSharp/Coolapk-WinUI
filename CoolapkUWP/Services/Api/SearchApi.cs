using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface ISearchApi
    {
        Task<ApiResult<JsonNode>> SuggestWordsAsync(string keyword);
    }

    public sealed class SearchApi : ISearchApi
    {
        private readonly ICoolapkRequestClient _requestClient;

        public SearchApi(ICoolapkRequestClient requestClient)
        {
            _requestClient = requestClient ?? throw new ArgumentNullException(nameof(requestClient));
        }

        public Task<ApiResult<JsonNode>> SuggestWordsAsync(string keyword)
            => _requestClient.GetDataAsync(CoolapkEndpoints.Search.SuggestWords(keyword));
    }
}
