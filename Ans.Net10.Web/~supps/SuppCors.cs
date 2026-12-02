// rev 2026-12-02

using Microsoft.AspNetCore.Cors.Infrastructure;

namespace Ans.Net10.Web
{

    /// <summary>
    /// Вспомогательный класс для централизованного конфигурирования, каталогизации 
    /// и регистрации профилей безопасности CORS (Cross-Origin Resource Sharing).
    /// </summary>
    public static class SuppCors
    {

        /* consts */


        public const string CORS_ALLOW_ALL = "ALLOW ALL";
        public const string CORS_ALLOW_TRUSTED = "ALLOW TRUSTED";
        public const string CORS_ALLOW_LOCAL = "ALLOW LOCAL";
        public const string CORS_ALLOW_CREDENTIALS = "ALLOW CREDENTIALS";
        public const string CORS_ALLOW_READ_ONLY = "ALLOW READ ONLY";


        /* methods */


        /// <summary>
        /// Регистрирует стандартные профили политик CORS в параметрах инфраструктуры ASP.NET Core.
        /// </summary>
        /// <param name="corsOptions">Параметры конфигурации CORS платформы.</param>
        /// <param name="options">Параметры конфигурации библиотеки <see cref="LibWebOptions"/>.</param>
        public static void RegisterPolicies(
            Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions corsOptions,
            LibWebOptions options)
        {
            ArgumentNullException.ThrowIfNull(corsOptions);
            ArgumentNullException.ThrowIfNull(options);

            foreach (var pair1 in BuildPolicies(options))
                corsOptions.AddPolicy(pair1.Key, pair1.Value);
        }


        /// <summary>
        /// Формирует словарь готовых политик <see cref="CorsPolicy"/> для всех стандартных профилей CORS.
        /// </summary>
        /// <param name="options">Параметры конфигурации библиотеки <see cref="LibWebOptions"/>.</param>
        /// <returns>Словарь политик CORS, индексированный по именам профилей.</returns>
        public static Dictionary<string, CorsPolicy> BuildPolicies(
            LibWebOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);

            var localOrigins1 = _normalizeOrigins(options.Cors?.LocalOrigins);
            var trustedOrigins1 = _normalizeOrigins(options.Cors?.TrustedOrigins);
            var credOrigins1 = options.UseDeveloperMode
                ? [.. trustedOrigins1, .. localOrigins1]
                : trustedOrigins1;

            return new Dictionary<string, CorsPolicy>(StringComparer.OrdinalIgnoreCase)
            {
                [CORS_ALLOW_ALL] = new CorsPolicyBuilder()
                    .AllowAnyOrigin()
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .Build(),

                [CORS_ALLOW_LOCAL] = new CorsPolicyBuilder()
                    .WithOrigins(localOrigins1)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .Build(),

                [CORS_ALLOW_TRUSTED] = new CorsPolicyBuilder()
                    .WithOrigins(trustedOrigins1)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .Build(),

                [CORS_ALLOW_CREDENTIALS] = new CorsPolicyBuilder()
                    .WithOrigins(credOrigins1)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                    .Build(),

                [CORS_ALLOW_READ_ONLY] = new CorsPolicyBuilder()
                    .AllowAnyOrigin()
                    .AllowAnyHeader()
                    .WithMethods("GET", "HEAD", "OPTIONS")
                    .Build()
            };
        }


        /* privates */


        private static string[] _normalizeOrigins(
            string[]? origins)
        {
            if (origins is null || origins.Length == 0)
                return [];

            return [.. origins
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim().TrimEnd('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)];
        }

    }

}
