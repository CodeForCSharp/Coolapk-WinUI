using CoolapkUWP.Data.Dtos;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    public interface INotificationApi
    {
        Task<ApiResult<NotificationNumbersDto>> GetNotificationNumbersAsync(CancellationToken cancellationToken = default);
    }

    public sealed class NotificationApi : INotificationApi
    {
        private readonly ICoolapkRequestClient _requestClient;

        public NotificationApi(ICoolapkRequestClient requestClient)
        {
            _requestClient = requestClient ?? throw new ArgumentNullException(nameof(requestClient));
        }

        public Task<ApiResult<NotificationNumbersDto>> GetNotificationNumbersAsync(CancellationToken cancellationToken = default)
            => _requestClient.GetAsync<NotificationNumbersDto>(CoolapkEndpoints.Notification.CheckCount(), cancellationToken);
    }
}
