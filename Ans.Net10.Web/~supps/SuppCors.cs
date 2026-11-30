// rev 2026-11-29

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

        public static void RegisterPolicies(
            Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions corsOptions,
            LibWebOptions options)
        {
            ArgumentNullException.ThrowIfNull(corsOptions);
            ArgumentNullException.ThrowIfNull(options);

            var localOrigins1 = options.Cors?.LocalOrigins ?? [];
            var trustedOrigins1 = options.Cors?.TrustedOrigins ?? [];

            // 1. ALLOW ALL: Полная свобода (только при явном выборе профиля)
            corsOptions.AddPolicy(CORS_ALLOW_ALL, policy =>
            {
                policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
            });

            // 2. ALLOW LOCAL: Разрешаем только локальные фронтенд-серверы отладки
            corsOptions.AddPolicy(CORS_ALLOW_LOCAL, policy =>
            {
                policy.WithOrigins(localOrigins1).AllowAnyHeader().AllowAnyMethod();
            });

            // 3. ALLOW TRUSTED: Строгий продакшн-режим для закрытых корпоративных контуров
            corsOptions.AddPolicy(CORS_ALLOW_TRUSTED, policy =>
            {
                policy.WithOrigins(trustedOrigins1).AllowAnyHeader().AllowAnyMethod();
            });

            // 4. ALLOW CREDENTIALS: Междоменная авторизация по кукам/заголовкам для доверенных источников
            var credOrigins1 = options.UseDeveloperMode
                ? [.. trustedOrigins1, .. localOrigins1]
                : trustedOrigins1;
            corsOptions.AddPolicy(CORS_ALLOW_CREDENTIALS, policy =>
            {
                policy.WithOrigins(credOrigins1).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
            });

            // 5. ALLOW READ ONLY: Режим безопасного чтения (только GET/HEAD/OPTIONS запросы контента)
            corsOptions.AddPolicy(CORS_ALLOW_READ_ONLY, policy =>
            {
                policy.AllowAnyOrigin().AllowAnyHeader().WithMethods("GET", "HEAD", "OPTIONS");
            });
        }

    }

}
