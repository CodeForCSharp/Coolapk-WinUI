using System;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface IUserApi
    {
        Task<ApiResult<JsonNode>> GetSpaceAsync(string uid);
        Task<ApiResult<JsonNode>> GetProfileAsync(string uid);
        Task<ApiResult<JsonNode>> SetFollowAsync(string uid, bool follow);
    }

    public sealed class UserApi : IUserApi
    {
        private readonly ICoolapkRequestClient _requestClient;

        public UserApi(ICoolapkRequestClient requestClient)
        {
            _requestClient = requestClient ?? throw new ArgumentNullException(nameof(requestClient));
        }

        public Task<ApiResult<JsonNode>> GetSpaceAsync(string uid)
            => _requestClient.GetDataAsync(CoolapkEndpoints.User.Space(uid));

        public Task<ApiResult<JsonNode>> GetProfileAsync(string uid)
            => _requestClient.GetDataAsync(CoolapkEndpoints.User.Profile(uid));

        public Task<ApiResult<JsonNode>> SetFollowAsync(string uid, bool follow)
        {
            Uri uri = follow ? CoolapkEndpoints.User.Follow(uid) : CoolapkEndpoints.User.Unfollow(uid);
            return _requestClient.GetDataAsync(uri);
        }
    }
}
