// rev 2026-12-02

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace Ans.Net10.Web.Services
{

    /// <summary>
    /// Служба проверки прав доступа к системным эндпоинтам и диагностическим представлениям библиотеки.
    /// </summary>
    public sealed partial class AnsSystemAccessService
    {

        private const string COOKIE_NAME = ".Ans.SystemAccess";
        private const string PROTECTOR_PURPOSE = "Ans.Net10.Web.SystemAccess.v1";
        private static readonly string DUMMY_HASH = SuppSystemAccess.HashKey("Ans.Net10.Web.DummyConstantTimeKey.v1");
        private static readonly SemaphoreSlim _loginSemaphore = new(4, 4);

        private readonly CurrentContext _current;
        private readonly IAuthorizationService _authorizationService;
        private readonly IDataProtector _protector;
        private readonly IMemoryCache _cache;
        private readonly ILogger<AnsSystemAccessService> _logger;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="AnsSystemAccessService"/>.
        /// </summary>
        /// <param name="current">Текущий оркестровый контекст обработки HTTP-запроса.</param>
        /// <param name="authorizationService">Служба проверки политик авторизации ASP.NET Core.</param>
        /// <param name="dataProtectionProvider">Провайдер криптографической защиты данных.</param>
        /// <param name="cache">Кэш в памяти для отслеживания неудачных попыток входа.</param>
        /// <param name="logger">Экземпляр логгера.</param>
        public AnsSystemAccessService(
            CurrentContext current,
            IAuthorizationService authorizationService,
            IDataProtectionProvider dataProtectionProvider,
            IMemoryCache cache,
            ILogger<AnsSystemAccessService> logger)
        {
            _current = current;
            _authorizationService = authorizationService;
            _protector = dataProtectionProvider.CreateProtector(PROTECTOR_PURPOSE);
            _cache = cache;
            _logger = logger;
        }


        /* readonly properties */


        /// <summary>
        /// Возвращает признак наличия записей в списке персональных ключей доступа (<see cref="SystemHelpersOptions.AccessList"/>).
        /// </summary>
        public bool HasAccessList
            => _current.Options.SystemHelpers.AccessList is { Count: > 0 };


        /// <summary>
        /// Возвращает имя пользователя, авторизованного по персональному ключу через сессионную куку, либо <see langword="null"/>.
        /// </summary>
        public string? AuthenticatedKeyUser
            => _getAuthenticatedCookieUser(_current.HttpContext);


        /// <summary>
        /// Возвращает строковое представление IP-адреса текущего клиента.
        /// </summary>
        public string ClientIp
            => _current.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";


        /// <summary>
        /// Возвращает перечень групп подсетей из <see cref="SubnetsOptions"/>, которым принадлежит IP-адрес клиента,
        /// либо <see langword="null"/>, если совпадений нет.
        /// </summary>
        public string? ClientSubnets
            => _getMatchedSubnets();


        /* functions */


        /// <summary>
        /// Асинхронно проверяет, разрешен ли текущему запросу доступ к системным ресурсам.
        /// </summary>
        /// <returns><see langword="true"/>, если доступ разрешен; иначе — <see langword="false"/>.</returns>
        public async ValueTask<bool> HasAccessAsync()
        {
            var ctx1 = _current.HttpContext;
            var sys1 = _current.Options.SystemHelpers;

            if (sys1.AllowInDeveloperMode && _current.Options.UseDeveloperMode)
                return true;

            if (_current.Network.IsDeny)
                return false;

            if (_checkSubnet(sys1.AllowedSubnet))
                return true;

            if (!string.IsNullOrWhiteSpace(sys1.RequiredPolicy)
                && ctx1.User.Identity?.IsAuthenticated == true)
            {
                var authRes1 = await _authorizationService
                    .AuthorizeAsync(ctx1.User, null, sys1.RequiredPolicy)
                    .ConfigureAwait(false);
                if (authRes1.Succeeded)
                    return true;
            }

            if (HasAccessList && _getAuthenticatedCookieUser(ctx1) is not null)
                return true;

            return false;
        }


        /// <summary>
        /// Асинхронно выполняет аутентификацию пользователя по имени и персональному ключу с установкой защищенной куки.
        /// </summary>
        /// <param name="username">Имя пользователя из списка доступа.</param>
        /// <param name="key">Персональный ключ доступа.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Результат попытки входа <see cref="SystemAccessLoginResult"/>.</returns>
        public async ValueTask<SystemAccessLoginResult> TryLoginAsync(
            string? username,
            string? key,
            CancellationToken cancellationToken = default)
        {
            var ctx1 = _current.HttpContext;
            if (!HasAccessList)
                return SystemAccessLoginResult.InvalidCredentials;

            var sys1 = _current.Options.SystemHelpers;
            var maxIpFails1 = sys1.LoginMaxFailedAttemptsPerIp;
            var maxUserFails1 = sys1.LoginMaxFailedAttemptsPerUser;
            var blockDuration1 = TimeSpan.FromMinutes(sys1.LoginBlockDurationMinutes);

            var ip1 = ctx1.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var ipCacheKey1 = $"ans_sys_fail:{ip1}";
            if (_getFailCount(ipCacheKey1) >= maxIpFails1)
            {
                _log.BlockedByRateLimit(_logger, ip1);
                return SystemAccessLoginResult.TooManyAttempts;
            }

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(key))
            {
                _incrementFailCount(ipCacheKey1, blockDuration1);
                return SystemAccessLoginResult.InvalidCredentials;
            }

            var trimmedUser1 = username.Trim();
            var userCacheKey1 = $"ans_sys_fail_user:{trimmedUser1.ToLowerInvariant()}";
            if (_getFailCount(userCacheKey1) >= maxUserFails1)
            {
                _log.BlockedUserByRateLimit(_logger, trimmedUser1, ip1);
                return SystemAccessLoginResult.TooManyAttempts;
            }

            if (!await _loginSemaphore.WaitAsync(500, cancellationToken).ConfigureAwait(false))
                return SystemAccessLoginResult.TooManyAttempts;

            try
            {
                if (_getFailCount(ipCacheKey1) >= maxIpFails1
                    || _getFailCount(userCacheKey1) >= maxUserFails1)
                    return SystemAccessLoginResult.TooManyAttempts;

                string? matchedUser1 = null;
                string? storedHash1 = null;

                foreach (var kv1 in sys1.AccessList!)
                {
                    if (string.Equals(kv1.Key, trimmedUser1, StringComparison.OrdinalIgnoreCase))
                    {
                        matchedUser1 = kv1.Key;
                        storedHash1 = kv1.Value;
                        break;
                    }
                }

                var isValidKey1 = SuppSystemAccess.VerifyKey(key, storedHash1 ?? DUMMY_HASH);
                if (!isValidKey1 || matchedUser1 is null)
                {
                    _incrementFailCount(ipCacheKey1, blockDuration1);
                    _incrementFailCount(userCacheKey1, blockDuration1);
                    _log.FailedLogin(_logger, trimmedUser1, ip1);
                    return SystemAccessLoginResult.InvalidCredentials;
                }

                _cache.Remove(ipCacheKey1);
                _cache.Remove(userCacheKey1);

                var lifetimeHours1 = Math.Clamp(sys1.CookieLifetimeHours, 1, 168);
                var expiresUtc1 = DateTimeOffset.UtcNow.AddHours(lifetimeHours1);
                var payload1 = $"{matchedUser1}|{expiresUtc1.ToUnixTimeSeconds()}";
                var protected1 = _protector.Protect(payload1);

                ctx1.Response.Cookies.Append(COOKIE_NAME, protected1, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = ctx1.Request.IsHttps,
                    SameSite = SameSiteMode.Strict,
                    Expires = expiresUtc1,
                    IsEssential = true
                });

                _log.SucceededLogin(_logger, matchedUser1, ip1);
                return SystemAccessLoginResult.Success;
            }
            finally
            {
                _loginSemaphore.Release();
            }
        }


        /* methods */


        /// <summary>
        /// Завершает сессию доступа по персональному ключу и удаляет защищенную куку.
        /// </summary>
        public void Logout()
        {
            var ctx1 = _current.HttpContext;
            var user1 = _getAuthenticatedCookieUser(ctx1);
            ctx1.Response.Cookies.Delete(COOKIE_NAME, new CookieOptions
            {
                HttpOnly = true,
                Secure = ctx1.Request.IsHttps,
                SameSite = SameSiteMode.Strict
            });

            if (user1 is not null)
                _log.LogoutUser(_logger, user1);
        }


        /* privates */


        private bool _checkSubnet(
            string? allowedSubnet)
        {
            if (string.IsNullOrWhiteSpace(allowedSubnet))
                return false;

            if (!_current.Options.UseDeveloperMode
                && _current.Options.Proxy is not { UseForwardedHeaders: true })
                return false;

            return allowedSubnet.Trim().ToLowerInvariant() switch
            {
                "admin" => _current.Network.IsAdmin,
                "safe" => _current.Network.IsSafe,
                "allow" => _current.Network.IsAllow,
                _ => false
            };
        }


        private string? _getAuthenticatedCookieUser(
            HttpContext ctx)
        {
            if (!HasAccessList)
                return null;

            if (!ctx.Request.Cookies.TryGetValue(COOKIE_NAME, out var rawCookie1)
                || string.IsNullOrWhiteSpace(rawCookie1))
                return null;

            try
            {
                var unprotected1 = _protector.Unprotect(rawCookie1);
                var sep1 = unprotected1.LastIndexOf('|');
                if (sep1 <= 0)
                    return null;

                var user1 = unprotected1[..sep1];
                if (!long.TryParse(unprotected1[(sep1 + 1)..], CultureInfo.InvariantCulture, out var expUnix1))
                    return null;

                if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= expUnix1)
                    return null;

                foreach (var kv1 in _current.Options.SystemHelpers.AccessList!)
                {
                    if (string.Equals(kv1.Key, user1, StringComparison.OrdinalIgnoreCase))
                        return kv1.Key;
                }
                return null;
            }
            catch (CryptographicException)
            {
                return null;
            }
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


        private string? _getMatchedSubnets()
        {
            var ip1 = _current.HttpContext.Connection.RemoteIpAddress;
            var subnets1 = _current.Options.Subnets;
            if (ip1 is null || subnets1 is null)
                return null;

            List<string>? matched1 = null;

            if (_current.Network.IsAdmin)
                (matched1 ??= []).Add("Admin");
            if (_current.Network.IsSafe)
                (matched1 ??= []).Add("Safe");
            if (_current.Network.IsRelate(subnets1.UnsafeSubnets))
                (matched1 ??= []).Add("Unsafe");
            if (_current.Network.IsAllow)
                (matched1 ??= []).Add("Allow");
            if (_current.Network.IsRelate(subnets1.DenySubnets))
                (matched1 ??= []).Add("Deny");

            return matched1 is { Count: > 0 }
                ? string.Join(", ", matched1)
                : null;
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "System access blocked for user '{Username}' due to too many failed attempts from IP {IpAddress}.")]
            public static partial void BlockedUserByRateLimit(
                ILogger logger, string username, string ipAddress);

            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "System access login failed for user '{Username}' from IP {IpAddress}.")]
            public static partial void FailedLogin(
                ILogger logger, string username, string ipAddress);

            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "System access blocked due to too many failed attempts from IP {IpAddress}.")]
            public static partial void BlockedByRateLimit(
                ILogger logger, string ipAddress);

            [LoggerMessage(
                Level = LogLevel.Information,
                Message = "System access granted to user '{Username}' from IP {IpAddress}.")]
            public static partial void SucceededLogin(
                ILogger logger, string username, string ipAddress);

            [LoggerMessage(
                Level = LogLevel.Information,
                Message = "System access session closed for user '{Username}'.")]
            public static partial void LogoutUser(
                ILogger logger, string username);
        }

    }



    /// <summary>
    /// Перечисление результатов попытки аутентификации по персональному ключу системного доступа.
    /// </summary>
    public enum SystemAccessLoginResult
    {
        /// <summary>
        /// Вход выполнен успешно.
        /// </summary>
        Success = 0,

        /// <summary>
        /// Неверное имя пользователя или персональный ключ.
        /// </summary>
        InvalidCredentials = 1,

        /// <summary>
        /// Превышено количество неудачных попыток входа.
        /// </summary>
        TooManyAttempts = 2
    }

}
