using System;
using System.Net;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 网络与接口调用的统一返回结构，隔离底层请求与 UI 弹窗提示。
    /// </summary>
    public readonly struct ApiResult<T>
    {
        public bool IsSuccess { get; }
        public T Data { get; }
        public string ErrorMessage { get; }
        public string ServerMessage { get; }
        public HttpStatusCode? StatusCode { get; }
        public Exception Exception { get; }

        private ApiResult(
            bool isSuccess,
            T data,
            string errorMessage,
            string serverMessage,
            HttpStatusCode? statusCode,
            Exception exception)
        {
            IsSuccess = isSuccess;
            Data = data;
            ErrorMessage = errorMessage;
            ServerMessage = serverMessage;
            StatusCode = statusCode;
            Exception = exception;
        }

        public static ApiResult<T> Success(T data, string serverMessage = null, HttpStatusCode? statusCode = HttpStatusCode.OK)
            => new ApiResult<T>(true, data, null, serverMessage, statusCode, null);

        public static ApiResult<T> Failure(
            string errorMessage = null,
            HttpStatusCode? statusCode = null,
            Exception exception = null,
            T data = default,
            string serverMessage = null)
            => new ApiResult<T>(false, data, errorMessage, serverMessage, statusCode, exception);

        public void Deconstruct(out bool isSucceed, out T result)
        {
            isSucceed = IsSuccess;
            result = Data;
        }
    }
}
