using CoolapkUWP.Services;
using System.Net.Http;

namespace CoolapkUWP.Helpers
{
    /// <summary>
    /// 表现层辅助：将网络请求返回的 <see cref="ApiResult{T}"/> 错误/提示统一转交 <see cref="IShellStatusService"/>。
    /// </summary>
    internal static class ApiResultExtensions
    {
        public static ApiResult<T> NotifyOnFailure<T>(this ApiResult<T> result, IShellStatusService shellStatus = null)
        {
            if (result.IsSuccess)
            {
                return result;
            }

            IShellStatusService status = shellStatus ?? AppServices.ShellStatus;
            if (result.Exception is HttpRequestException httpEx)
            {
                status.ShowHttpExceptionMessage(httpEx);
            }
            else if (!string.IsNullOrEmpty(result.ErrorMessage))
            {
                status.ShowMessage(result.ErrorMessage);
            }
            return result;
        }

        public static ApiResult<T> NotifyServerMessage<T>(this ApiResult<T> result, IShellStatusService shellStatus = null)
        {
            if (!string.IsNullOrEmpty(result.ServerMessage))
            {
                (shellStatus ?? AppServices.ShellStatus).ShowMessage(result.ServerMessage);
            }
            return result;
        }
    }
}
