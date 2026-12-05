// rev 2026-12-04

using Ans.Net10.Common;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace Ans.Net10.Web.Auth
{

    /// <summary>
    /// Предоставляет константы для настройки схемы аутентификации по API-ключам.
    /// </summary>
    public static class ApiKeyDefaults
    {
        /// <summary>
        /// Имя схемы аутентификации по API-ключам по умолчанию.
        /// </summary>
        public const string AuthenticationScheme = "ApiKey";

        /// <summary>
        /// Имя HTTP-заголовка для передачи API-ключа по умолчанию.
        /// </summary>
        public const string DefaultHeaderName = "X-Api-Key";
    }



    /// <summary>
    /// Параметры схемы аутентификации <see cref="ApiKeyAuthenticationHandler"/>.
    /// </summary>
    public class ApiKeyAuthenticationOptions
        : AuthenticationSchemeOptions
    {
    }



    /// <summary>
    /// Обработчик аутентификации ASP.NET Core, выполняющий проверку входящих HTTP-запросов 
    /// на основе персональных API-ключей, заданных в конфигурации приложения.
    /// </summary>
    public sealed partial class ApiKeyAuthenticationHandler
        : AuthenticationHandler<ApiKeyAuthenticationOptions>
    {

        private static readonly string DUMMY_HASH = SuppSystemAccess.HashKey("Ans.Net10.Web.ApiKeyDummyConstantTime.v1");

        private readonly LibWebOptions _libOptions;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ApiKeyAuthenticationHandler> _logger;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="ApiKeyAuthenticationHandler"/>.
        /// </summary>
        public ApiKeyAuthenticationHandler(
            IOptionsMonitor<ApiKeyAuthenticationOptions> options,
            ILoggerFactory loggerFactory,
            UrlEncoder encoder,
            LibWebOptions libOptions,
            IMemoryCache cache)
            : base(options, loggerFactory, encoder)
        {
            ArgumentNullException.ThrowIfNull(libOptions);
            ArgumentNullException.ThrowIfNull(cache);

            _libOptions = libOptions;
            _cache = cache;
            _logger = loggerFactory.CreateLogger<ApiKeyAuthenticationHandler>();
        }


        /* functions */


        /// <inheritdoc />
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var apiKeyOptions1 = _libOptions.ApiKey;
            if (apiKeyOptions1 is null || apiKeyOptions1.Clients is not { Count: > 0 })
                return Task.FromResult(AuthenticateResult.NoResult());

            var headerName1 = string.IsNullOrWhiteSpace(apiKeyOptions1.HeaderName)
                ? ApiKeyDefaults.DefaultHeaderName
                : apiKeyOptions1.HeaderName.Trim();

            if (!Request.Headers.TryGetValue(headerName1, out var headerValues1))
                return Task.FromResult(AuthenticateResult.NoResult());

            var incomingKey1 = headerValues1.ToString().Trim();
            if (string.IsNullOrEmpty(incomingKey1))
                return Task.FromResult(AuthenticateResult.Fail("API key header is empty."));

            var ip1 = Context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var network1 = new NetworkService(Context, _libOptions);

            if (network1.IsDeny)
            {
                _log.DeniedByBlacklist(_logger, ip1);
                return Task.FromResult(AuthenticateResult.Fail("Access denied from blacklisted subnet."));
            }

            if (!(apiKeyOptions1.AllowInDeveloperMode && _libOptions.UseDeveloperMode)
                && !string.IsNullOrWhiteSpace(apiKeyOptions1.AllowedSubnet)
                && !network1.IsRelateZone(apiKeyOptions1.AllowedSubnet, requireTrustedProxyInProd: true))
            {
                _log.DeniedBySubnet(_logger, ip1, apiKeyOptions1.AllowedSubnet);
                return Task.FromResult(AuthenticateResult.Fail("Access denied from unauthorized subnet."));
            }

            var maxFails1 = apiKeyOptions1.MaxFailedAttemptsPerIp;
            var blockDuration1 = TimeSpan.FromMinutes(apiKeyOptions1.BlockDurationMinutes);
            var ipFailCacheKey1 = $"ans_apikey_fail:{ip1}";

            if (_getFailCount(ipFailCacheKey1) >= maxFails1)
            {
                _log.BlockedByRateLimit(_logger, ip1);
                return Task.FromResult(AuthenticateResult.Fail("Too many failed API key attempts."));
            }

            var clientName1 = _resolveClientName(incomingKey1, apiKeyOptions1);
            if (clientName1 is null)
            {
                _incrementFailCount(ipFailCacheKey1, blockDuration1);
                _log.InvalidApiKey(_logger, ip1);
                return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
            }

            _cache.Remove(ipFailCacheKey1);

            var claims1 = new[]
            {
                new Claim(ClaimTypes.Name, clientName1),
                new Claim(ClaimTypes.AuthenticationMethod, Scheme.Name)
            };
            var identity1 = new ClaimsIdentity(claims1, Scheme.Name);
            var principal1 = new ClaimsPrincipal(identity1);
            var ticket1 = new AuthenticationTicket(principal1, Scheme.Name);

            return Task.FromResult(AuthenticateResult.Success(ticket1));
        }


        /* privates */


        private string? _resolveClientName(
            string incomingKey,
            ApiKeyOptions apiKeyOptions)
        {
            var clients1 = apiKeyOptions.Clients!;
            var keySha256_1 = SuppCrypto.ComputeSha256(incomingKey);
            var validCacheKey1 = $"ans_apikey_ok:{keySha256_1}";

            if (_cache.TryGetValue<string>(validCacheKey1, out var cachedClient1)
                && cachedClient1 is not null
                && clients1.ContainsKey(cachedClient1))
            {
                return cachedClient1;
            }

            string? matchedClient1 = null;
            foreach (var kv1 in clients1)
            {
                if (matchedClient1 is null
                    && !string.IsNullOrWhiteSpace(kv1.Key)
                    && SuppSystemAccess.VerifyKey(incomingKey, kv1.Value))
                {
                    matchedClient1 = kv1.Key;
                }
            }

            if (matchedClient1 is null)
            {
                _ = SuppSystemAccess.VerifyKey(incomingKey, DUMMY_HASH);
                return null;
            }

            var cacheMinutes1 = Math.Clamp(apiKeyOptions.CacheDurationMinutes, 1, 1440);
            _cache.Set(
                validCacheKey1,
                matchedClient1,
                new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(cacheMinutes1)
                });

            return matchedClient1;
        }


        private int _getFailCount(
            string cacheKey)
        {
            return _cache.TryGetValue<StrongBox<int>>(cacheKey, out var box1) && box1 is not null
                ? Volatile.Read(ref box1.Value)
                : 0;
        }


        private void _incrementFailCount(
            string cacheKey,
            TimeSpan blockDuration)
        {
            var box1 = _cache.GetOrCreate(cacheKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = blockDuration;
                return new StrongBox<int>(0);
            })!;
            Interlocked.Increment(ref box1.Value);
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "API key authentication denied for blacklisted IP {IpAddress}.")]
            public static partial void DeniedByBlacklist(
                ILogger logger, string ipAddress);

            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "API key authentication denied for IP {IpAddress}: not in allowed subnet '{AllowedSubnet}'.")]
            public static partial void DeniedBySubnet(
                ILogger logger, string ipAddress, string allowedSubnet);

            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "API key authentication blocked due to too many failed attempts from IP {IpAddress}.")]
            public static partial void BlockedByRateLimit(
                ILogger logger, string ipAddress);

            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "API key authentication failed: invalid key provided from IP {IpAddress}.")]
            public static partial void InvalidApiKey(
                ILogger logger, string ipAddress);
        }

    }

}
