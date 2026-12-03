using Microsoft.Extensions.Logging;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// HTTP 管道 Handler：统一记录非 2xx 响应的状态码与摘要响应体。
    /// </summary>
    internal sealed class HttpLoggingHandler : DelegatingHandler
    {
        private readonly ILogger _logger;

        public HttpLoggingHandler(ILoggerFactory loggerFactory, HttpMessageHandler innerHandler) : base(innerHandler)
        {
            _logger = (loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory))).CreateLogger(nameof(HttpLoggingHandler));
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode && response.Content != null)
            {
                string content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                string body = string.IsNullOrEmpty(content)
                    ? string.Empty
                    : $" body={content.Substring(0, Math.Min(500, content.Length))}";
                _logger.LogError($"HTTP {(int)response.StatusCode} {response.ReasonPhrase}: {request.RequestUri}{body}");
            }
            return response;
        }
    }
}
