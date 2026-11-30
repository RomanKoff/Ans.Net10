// rev 2026-11-30

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

namespace Ans.Net10.Web
{

    /*
	
		При регистрации сервисов (DI):
		builder.Services.configure<ForwardedHeadersOptions>(options =>
		{
			SuppForwardedHeaders.Configure(options, webOptions);
		});

		В самом начале конвейера middleware (до вызова UseRouting и UseAuthorization):
		// Это middleware должно стоять ПЕРВЫМ в приложении!
		app.UseForwardedHeaders();

	 */


    /// <summary>
    /// Вспомогательный класс для настройки интеграции веб-приложения с обратными прокси-серверами (YARP, Nginx, Apache, IIS).
    /// </summary>
    public static class SuppForwardedHeaders
    {

        /// <summary>
        /// Настраивает параметры обработки прокси-заголовков на основе конфигурации библиотеки, 
        /// используя современные типы данных платформы .NET 10.
        /// </summary>
        /// <param name="forwardedHeadersOptions">Системные опции ForwardedHeaders платформы.</param>
        /// <param name="libWebAppOptions">Загруженные параметры конфигурации библиотеки.</param>
        /// <exception cref="ArgumentNullException">
        /// Вызывается, если параметры <paramref name="forwardedHeadersOptions"/> или <paramref name="libWebAppOptions"/> равны <see langword="null"/>.
        /// </exception>
        public static void Configure(
            ForwardedHeadersOptions forwardedHeadersOptions,
            LibWebOptions libWebAppOptions)
        {
            ArgumentNullException.ThrowIfNull(forwardedHeadersOptions);
            ArgumentNullException.ThrowIfNull(libWebAppOptions);

            if (libWebAppOptions.Proxy?.UseForwardedHeaders != true)
                return;

            forwardedHeadersOptions.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor
                | ForwardedHeaders.XForwardedProto
                | ForwardedHeaders.XForwardedHost;

            forwardedHeadersOptions.ForwardLimit = Math.Max(1, libWebAppOptions.Proxy.ForwardLimit);
            forwardedHeadersOptions.KnownIPNetworks.Clear();
            forwardedHeadersOptions.KnownProxies.Clear();

            var knownProxiesStr1 = libWebAppOptions.Proxy.KnownProxies;
            if (!string.IsNullOrEmpty(knownProxiesStr1))
            {
                var ips1 = knownProxiesStr1.Split(
                    ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var s1 in ips1)
                {
                    if (IPAddress.TryParse(s1, out var ip1))
                        forwardedHeadersOptions.KnownProxies.Add(ip1);
                    else if (System.Net.IPNetwork.TryParse(s1, out var network1))
                        forwardedHeadersOptions.KnownIPNetworks.Add(network1);
                }
            }
            else
            {
                forwardedHeadersOptions.KnownProxies.Add(IPAddress.Loopback);
                forwardedHeadersOptions.KnownProxies.Add(IPAddress.IPv6Loopback);
            }
        }


        /// <summary>
        /// Подключает обработку стандартных заголовков <c>X-Forwarded-*</c> и доверенного заголовка <c>X-Forwarded-Prefix</c>
        /// для корректной работы виртуальных подпутей (например, <c>/en</c>, <c>/c</c>) за обратным прокси.
        /// </summary>
        /// <param name="app">Экземпляр веб-приложения <see cref="WebApplication"/>.</param>
        /// <param name="options">Параметры конфигурации библиотеки <see cref="LibWebOptions"/>.</param>
        /// <returns>Экземпляр <see cref="WebApplication"/> для цепочки вызовов.</returns>
        public static WebApplication UseAnsForwardedHeaders(
            this WebApplication app,
            LibWebOptions options)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(options);

            if (options.Proxy?.UseForwardedHeaders != true)
                return app;

            var forwardedOptions1 = new ForwardedHeadersOptions();
            Configure(forwardedOptions1, options);

            // Проверка доверенности непосредственного отправителя запроса до перезаписи RemoteIpAddress
            app.Use(async (context, next) =>
            {
                var prefix1 = context.Request.Headers["X-Forwarded-Prefix"].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(prefix1)
                    && _isTrustedProxy(context.Connection.RemoteIpAddress, forwardedOptions1))
                {
                    var normalizedPrefix1 = prefix1.StartsWith('/')
                        ? prefix1.TrimEnd('/')
                        : $"/{prefix1.TrimEnd('/')}";

                    if (normalizedPrefix1.Length > 1)
                    {
                        context.Request.PathBase = new PathString(normalizedPrefix1);
                        if (context.Request.Path.StartsWithSegments(normalizedPrefix1, out var remainingPath1))
                        {
                            context.Request.Path = remainingPath1.HasValue ? remainingPath1 : new PathString("/");
                        }
                    }
                }

                await next();
            });

            app.UseForwardedHeaders(forwardedOptions1);
            return app;
        }


        /* privates */


        private static bool _isTrustedProxy(
            IPAddress? remoteIp,
            ForwardedHeadersOptions options)
        {
            if (remoteIp is null)
                return false;

            var ipToCheck1 = remoteIp.IsIPv4MappedToIPv6
                ? remoteIp.MapToIPv4()
                : remoteIp;

            foreach (var proxyIp1 in options.KnownProxies)
            {
                var normalizedProxy1 = proxyIp1.IsIPv4MappedToIPv6
                    ? proxyIp1.MapToIPv4()
                    : proxyIp1;

                if (normalizedProxy1.Equals(ipToCheck1))
                    return true;
            }

            foreach (var network1 in options.KnownIPNetworks)
            {
                if (network1.Contains(ipToCheck1))
                    return true;
            }

            return false;
        }

    }

}
