using CoolapkUWP.Protocol;
using Microsoft.Extensions.Logging;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// HTTP 管道 Handler：确保数盟 DUID 就绪并为酷安域请求自动注入 X-App-Token。
    /// </summary>
    internal sealed class CoolapkAuthHandler : DelegatingHandler
    {
        private readonly ISettingsService _settings;
        private readonly TokenCreator _tokenCreator;
        private readonly ILoggerFactory _loggerFactory;
        private readonly Action _onIdentityUpdated;

        public CoolapkAuthHandler(
            ISettingsService settings,
            TokenCreator tokenCreator,
            ILoggerFactory loggerFactory,
            Action onIdentityUpdated,
            HttpMessageHandler innerHandler) : base(innerHandler)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _tokenCreator = tokenCreator ?? throw new ArgumentNullException(nameof(tokenCreator));
            _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
            _onIdentityUpdated = onIdentityUpdated;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (IsCoolapkHost(request.RequestUri))
            {
                if (await SzlmDuidClient.EnsureIdentityAsync(_tokenCreator, _settings, _loggerFactory).ConfigureAwait(false))
                {
                    _onIdentityUpdated?.Invoke();
                }

                if (!request.Headers.Contains("X-App-Token"))
                {
                    request.Headers.Add("X-App-Token", _tokenCreator.GetToken());
                }
            }

            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        private static bool IsCoolapkHost(Uri uri)
            => uri != null && uri.Host.EndsWith("coolapk.com", StringComparison.OrdinalIgnoreCase);
    }
}
