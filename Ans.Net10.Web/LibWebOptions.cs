// rev 2026-12-24

using Ans.Net10.Common;
using Ans.Net10.Common.Services;

namespace Ans.Net10.Web
{

    /// <summary>
    /// Параметры конфигурации для библиотеки <c>Ans.Net10.Web</c>.
    /// </summary>
    public class LibWebOptions
        : _AppSettings_Base
    {

        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="LibWebOptions"/> 
        /// с системным именем секции по умолчанию.
        /// </summary>
        public LibWebOptions()
            : base("Ans.Net10.Web")
        {
        }


        /// <inheritdoc />
        public override void Test()
        {
            if (string.IsNullOrEmpty(DefaultCulture))
                throw GetExceptionParamRequired("DefaultCulture");

            if (!UseDeveloperMode
                && !string.IsNullOrWhiteSpace(SystemHelpers.AllowedSubnet)
                && Proxy is not { UseForwardedHeaders: true })
                throw new InvalidOperationException(
                    "SystemHelpers.AllowedSubnet requires Proxy.UseForwardedHeaders to be enabled when UseDeveloperMode is false.");

            if (SystemHelpers.CookieLifetimeHours < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(SystemHelpers.CookieLifetimeHours),
                    "SystemHelpers.CookieLifetimeHours must be greater than or equal to 1.");

            if (SystemHelpers.KeyGenMaxPerWindow < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(SystemHelpers.KeyGenMaxPerWindow),
                    "SystemHelpers.KeyGenMaxPerWindow must be greater than or equal to 1.");

            if (SystemHelpers.KeyGenWindowMinutes < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(SystemHelpers.KeyGenWindowMinutes),
                    "SystemHelpers.KeyGenWindowMinutes must be greater than or equal to 1.");

            if (SystemHelpers.LoginMaxFailedAttemptsPerIp < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(SystemHelpers.LoginMaxFailedAttemptsPerIp),
                    "SystemHelpers.LoginMaxFailedAttemptsPerIp must be greater than or equal to 1.");

            if (SystemHelpers.LoginMaxFailedAttemptsPerUser < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(SystemHelpers.LoginMaxFailedAttemptsPerUser),
                    "SystemHelpers.LoginMaxFailedAttemptsPerUser must be greater than or equal to 1.");

            if (SystemHelpers.LoginBlockDurationMinutes < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(SystemHelpers.LoginBlockDurationMinutes),
                    "SystemHelpers.LoginBlockDurationMinutes must be greater than or equal to 1.");

            if (Serilog.Enabled
                && !Enum.TryParse<Serilog.Events.LogEventLevel>(Serilog.MinimumLevel, true, out _))
                throw new ArgumentException(
                    $"Invalid Serilog.MinimumLevel value: '{Serilog.MinimumLevel}'.",
                    nameof(Serilog.MinimumLevel));

            if (Proxy is not null && Proxy.ForwardLimit < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(Proxy.ForwardLimit),
                    "Proxy.ForwardLimit must be greater than or equal to 1.");

            if (ApiKey is not null)
            {
                if (ApiKey.Clients is not { Count: > 0 })
                    throw GetExceptionParamRequired("ApiKey.Clients");

                if (!UseDeveloperMode
                    && !string.IsNullOrWhiteSpace(ApiKey.AllowedSubnet)
                    && Proxy is not { UseForwardedHeaders: true })
                    throw new InvalidOperationException(
                        "ApiKey.AllowedSubnet requires Proxy.UseForwardedHeaders to be enabled when UseDeveloperMode is false.");

                if (ApiKey.MaxFailedAttemptsPerIp < 1)
                    throw new ArgumentOutOfRangeException(
                        nameof(ApiKey.MaxFailedAttemptsPerIp),
                        "ApiKey.MaxFailedAttemptsPerIp must be greater than or equal to 1.");

                if (ApiKey.BlockDurationMinutes < 1)
                    throw new ArgumentOutOfRangeException(
                        nameof(ApiKey.BlockDurationMinutes),
                        "ApiKey.BlockDurationMinutes must be greater than or equal to 1.");

                if (ApiKey.CacheDurationMinutes < 1)
                    throw new ArgumentOutOfRangeException(
                        nameof(ApiKey.CacheDurationMinutes),
                        "ApiKey.CacheDurationMinutes must be greater than or equal to 1.");
            }

            if (Cors is not null && !string.IsNullOrWhiteSpace(Cors.Profile))
            {
                var profile1 = Cors.Profile.Trim();
                var requiresTrusted1 =
                    profile1.Equals(SuppCors.CORS_ALLOW_TRUSTED, StringComparison.OrdinalIgnoreCase)
                    || (!UseDeveloperMode && profile1.Equals(SuppCors.CORS_ALLOW_CREDENTIALS, StringComparison.OrdinalIgnoreCase));

                if (requiresTrusted1
                    && (Cors.TrustedOrigins is null || !Cors.TrustedOrigins.Any(x => !string.IsNullOrWhiteSpace(x))))
                    throw GetExceptionParamRequired("Cors.TrustedOrigins");
            }

            if (MailService is not null)
            {
                if (string.IsNullOrEmpty(MailService.SmtpServer))
                    throw GetExceptionParamRequired("MailService.SmtpServer");
                if (string.IsNullOrEmpty(MailService.SmtpUsername))
                    throw GetExceptionParamRequired("MailService.SmtpUsername");
                if (string.IsNullOrEmpty(MailService.SmtpPassword))
                    throw GetExceptionParamRequired("MailService.SmtpPassword");
                if (string.IsNullOrEmpty(MailService.DefaultFromAddress))
                    throw GetExceptionParamRequired("MailService.DefaultFromAddress");
            }

            if (PuppeteerSharpService is not null)
            {
                if (string.IsNullOrEmpty(PuppeteerSharpService.AppPath))
                    throw GetExceptionParamRequired("PuppeteerSharpService.AppPath");
            }
        }


        /// <summary>
        /// Получает или задает имя веб-приложения. 
        /// Если равен <see langword="null"/>, имя определяется автоматически на основе вызывающей сборки.
        /// </summary>
        public string? AppName { get; set; } = null;


        /// <summary>
        /// Получает или задает заголовок веб-приложения. 
        /// Если равен <see langword="null"/>, имя определяется автоматически на основе вызывающей сборки.
        /// </summary>
        public string? AppTitle { get; set; } = null;


        /// <summary>
        /// Получает или задает настраиваемый адрес главной страницы сайта.
        /// Если равен <see langword="null"/>, адрес определяется на основе базового пути запроса.
        /// </summary>
        public string? CustomHomeUrl { get; set; } = null;


        /// <summary>
        /// Получает или задает культуру по умолчанию (например, "ru", "en").
        /// </summary>
        public string DefaultCulture { get; set; } = string.Empty;


        /// <summary>
        /// Получает или задает имя основного файла мастер-шаблона разметки (Layout) по умолчанию.
        /// </summary>
        /// <value>
        /// Строковое имя или относительный путь к файлу представления (например, <c>"_Layout"</c>).
        /// Значение по умолчанию: <c>"/Areas/Ans/Layouts/_Layout.cshtml"</c>.
        /// </value>
        public string DefaultLayout { get; set; } = "/Areas/Ans/Layouts/Default.cshtml";


        /// <summary>
        /// Получает или задает базовый набор CSS-классов для главного оборачивающего HTML-контейнера страниц.
        /// </summary>
        /// <value>
        /// Строка с перечислением CSS-классов (например, в стиле фреймворка Bootstrap 5: <c>"container"</c> или <c>"container-fluid"</c>).
        /// Значение по умолчанию: <c>"container"</c>.
        /// </value>
        public string DefaultContainerClasses { get; set; } = "container";


        /// <summary>
        /// Получает или задает телефонный код региона по умолчанию.
        /// </summary>
        /// <value>
        /// Строковый телефонный код региона без начального '+' (например, <c>"7812"</c>).
        /// Значение по умолчанию: <c>"7812"</c>.
        /// </value>
        /// <returns>Строка телефонного кода региона.</returns>
        public string DefaultRegionPhoneCode { get; set; } = "7812";


        /// <summary>
        /// Получает или задает имя глобального альтернативного или системного шаблона разметки.
        /// </summary>
        /// <value>
        /// Строковое имя файла шаблона или <see langword="null"/>, если системный шаблон разметки не используется.
        /// </value>
        public string? SystemLayout { get; set; } = "/Areas/Ans/Layouts/System.cshtml";


        /// <summary>
        /// Получает или задает флаг режима разработки.
        /// </summary>
        public bool UseDeveloperMode { get; set; } = false;


        /// <summary>
        /// Получает или задает флаг использования серверных пользовательских сессий.
        /// </summary>
        public bool UseSession { get; set; } = false;


        /// <summary>
        /// Получает или задает список переопределений MIME-типов.
        /// </summary>
        public string[]? Mimetypes { get; set; } = null;


        /// <summary>
        /// Получает или задает список кастомных маршрутов роутинга.
        /// </summary>
        public string[]? Routes { get; set; } = null;


        /// <summary>
        /// Получает или задает параметры маршрутизации и защиты системных диагностических хелперов и API-обработчиков библиотеки.
        /// </summary>
        public SystemHelpersOptions SystemHelpers { get; set; } = new();


        /// <summary>
        /// Получает или задает настройки отображения и обработки ошибок.
        /// </summary>
        public ErrorsOptions Errors { get; set; } = new();


        /// <summary>
        /// Получает или задает параметры конфигурации встроенной системы логирования Serilog.
        /// </summary>
        /// <returns>Объект конфигурации логера <see cref="SerilogOptions"/>.</returns>
        public SerilogOptions Serilog { get; set; } = new();


        /// <summary>
        /// Получает или задает параметры конфигурации встроенной документации OpenAPI и UI Scalar.
        /// </summary>
        public ScalarOptions? Scalar { get; set; } = null;


        /// <summary>
        /// Получает или задает параметры конфигурации подсистемы защиты данных (Data Protection).
        /// </summary>
        /// <returns>Объект конфигурации защиты данных <see cref="DataProtectionOptions"/>.</returns>
        public DataProtectionOptions DataProtection { get; set; } = new();


        /// <summary>
        /// Получает или задает параметры обработки заголовков обратного прокси-сервера (Nginx/IIS).
        /// </summary>
        public ProxyOptions? Proxy { get; set; } = null;


        /// <summary>
        /// Получает или задает параметры аутентификации Web API на основе персональных API-ключей.
        /// </summary>
        public ApiKeyOptions? ApiKey { get; set; } = null;


        /// <summary>
        /// Получает или задает параметры конфигурации для мета-тегов секции HEAD.
        /// </summary>
        /// <returns>Объект конфигурации для мета-тегов секции HEAD <see cref="MetaOptions"/>.</returns>
        public MetaOptions Meta { get; set; } = new();


        /// <summary>
        /// Получает или задает параметры конфигурации собственного рантайм-компилятора Razor-представлений 
        /// и загрузчика динамических сборок моделей вместо стандартного <c>RazorRuntimeCompilation</c>.
        /// </summary>
        public DynamicCompilationOptions? DynamicCompilation { get; set; } = null;


        /// <summary>
        /// Получает или задает параметры конфигурации политик CORS (Cross-Origin Resource Sharing).
        /// </summary>
        /// <remarks>
        /// Настройки используются сервисом <see cref="SuppCors"/> для регистрации и последующей 
        /// активации именованных профилей междоменной безопасности в конвейере обработки запросов.
        /// </remarks>
        public CorsOptions? Cors { get; set; } = null;


        /// <summary>
        /// Получает или задает списки подсетей для ограничения доступа.
        /// </summary>
        public SubnetsOptions? Subnets { get; set; } = null;


        /// <summary>
        /// Получает или задает параметры службы отправки писем.
        /// </summary>
        public MailServiceOptions? MailService { get; set; } = null;


        /// <summary>
        /// Получает или задает параметры сервиса работы с браузером <c>PuppeteerSharp</c>.
        /// </summary>
        public PuppeteerSharpServiceOptions? PuppeteerSharpService { get; set; } = null;

    }



    /* 
     * ========================================================================
     * Options Classes
     * ========================================================================
     */



    /// <summary>
    /// Параметры конфигурации базовых маршрутов и правил защиты системных диагностических хелперов и API-обработчиков библиотеки.
    /// </summary>
    public class SystemHelpersOptions
    {
        /// <summary>
        /// Получает или задает базовый маршрут API системной веб-консоли
        /// (по умолчанию <see cref="Api.Exts_AnsApi.DEFAULT_CONSOLE_ENDPOINT_PATTERN"/> — <c>"/api-ans/console"</c>).
        /// </summary>
        /// <remarks>
        /// Чтобы полностью отключить регистрацию конечных точек API консоли, укажите в конфигурации пустую строку (<c>""</c>).
        /// </remarks>
        public string? ConsoleApiUrl { get; set; } = Api.Exts_AnsApi.DEFAULT_CONSOLE_ENDPOINT_PATTERN;

        /// <summary>
        /// Получает или задает базовый маршрут API динамической компиляции Razor-представлений
        /// (по умолчанию <see cref="Api.Exts_AnsApi.DEFAULT_COMPILE_ENDPOINT_PATTERN"/> — <c>"/api-ans/compile"</c>).
        /// </summary>
        /// <remarks>
        /// Чтобы полностью отключить регистрацию конечных точек API компиляции, укажите в конфигурации пустую строку (<c>""</c>).
        /// </remarks>
        public string? CompileApiUrl { get; set; } = Api.Exts_AnsApi.DEFAULT_COMPILE_ENDPOINT_PATTERN;

        /// <summary>
        /// Получает или задает базовый маршрут API управления системным доступом
        /// (по умолчанию <see cref="Api.Exts_AnsApi.DEFAULT_ACCESS_ENDPOINT_PATTERN"/> — <c>"/api-ans/access"</c>).
        /// </summary>
        /// <remarks>
        /// Чтобы полностью отключить регистрацию конечных точек API управления доступом (<c>/login</c>, <c>/logout</c>, <c>/restart</c>, <c>/keygen</c>),
        /// укажите в конфигурации пустую строку (<c>""</c>).
        /// </remarks>
        public string? SystemAccessApiUrl { get; set; } = Api.Exts_AnsApi.DEFAULT_ACCESS_ENDPOINT_PATTERN;

        /// <summary>
        /// Получает или задает имя разрешенной группы подсетей из <see cref="SubnetsOptions"/>
        /// (<c>"Admin"</c>, <c>"Safe"</c> или <c>"Allow"</c>), достаточной для доступа к системным ресурсам.
        /// </summary>
        public string? AllowedSubnet { get; set; } = null;

        /// <summary>
        /// Получает или задает имя политики авторизации ASP.NET Core (например, <see cref="SuppClaims.AUTH_POLICY_ADMINS"/>),
        /// достаточной для доступа к системным ресурсам.
        /// </summary>
        public string? RequiredPolicy { get; set; } = null;

        /// <summary>
        /// Получает или задает словарь доверенных пользователей и PBKDF2-хэшей их персональных ключей доступа.
        /// </summary>
        public Dictionary<string, string>? AccessList { get; set; } = null;

        /// <summary>
        /// Получает или задает время жизни сессионной куки системного доступа в часах (по умолчанию <c>8</c>).
        /// </summary>
        public int CookieLifetimeHours { get; set; } = 8;

        /// <summary>
        /// Получает или задает флаг автоматического разрешения доступа в режиме разработки (<see cref="LibWebOptions.UseDeveloperMode"/>).
        /// </summary>
        public bool AllowInDeveloperMode { get; set; } = true;

        /// <summary>
        /// Получает или задает максимальное количество запросов генерации ключа доступа с одного IP-адреса
        /// в пределах временного окна <see cref="KeyGenWindowMinutes"/> (по умолчанию <c>3</c>).
        /// </summary>
        public int KeyGenMaxPerWindow { get; set; } = 3;

        /// <summary>
        /// Получает или задает длительность временного окна ограничения частоты генерации ключей доступа в минутах (по умолчанию <c>10</c>).
        /// </summary>
        public int KeyGenWindowMinutes { get; set; } = 10;

        /// <summary>
        /// Получает или задает максимальное количество неудачных попыток входа с одного IP-адреса
        /// до временной блокировки (по умолчанию <c>5</c>).
        /// </summary>
        public int LoginMaxFailedAttemptsPerIp { get; set; } = 5;

        /// <summary>
        /// Получает или задает максимальное количество неудачных попыток входа для одного имени пользователя
        /// до временной блокировки (по умолчанию <c>10</c>).
        /// </summary>
        public int LoginMaxFailedAttemptsPerUser { get; set; } = 10;

        /// <summary>
        /// Получает или задает длительность временной блокировки при превышении лимита неудачных попыток входа в минутах (по умолчанию <c>10</c>).
        /// </summary>
        public int LoginBlockDurationMinutes { get; set; } = 10;
    }



    /// <summary>
    /// Параметры конфигурации страниц отображения ошибок и статусных кодов HTTP.
    /// </summary>
    public class ErrorsOptions
    {
        /// <summary>
        /// Получает или задает относительный путь к единой универсальной Razor-странице фреймворка 
        /// для отображения как фатальных серверных исключений (500), так и HTTP статус-кодов (404, 403, 400).
        /// </summary>
        /// <value>
        /// Строковый виртуальный путь к эндпоинту (например, <c>"/Ans/Errors"</c>).
        /// </value>
        public string RazorPageErrorsPath { get; set; } = "/Ans/Errors";

        /// <summary>
        /// Получает или задает кастомный Layout для страниц ошибок.
        /// </summary>
        public string? Layout { get; set; } = null;

        /// <summary>
        /// Получает или задает URL/путь к изображению для ошибки 400 Bad Request.
        /// </summary>
        public string? Picture400 { get; set; } = null;

        /// <summary>
        /// Получает или задает URL/путь к изображению для ошибки 403 Forbidden.
        /// </summary>
        public string? Picture403 { get; set; } = null;

        /// <summary>
        /// Получает или задает URL/путь к изображению для ошибки 404 Not Found.
        /// </summary>
        public string? Picture404 { get; set; } = null;

        /// <summary>
        /// Получает или задает URL/путь к изображению для ошибки 500 Internal Server Error.
        /// </summary>
        public string? Picture500 { get; set; } = null;
    }



    /// <summary>
    /// Настройки встроенной интеграции логера Serilog.
    /// </summary>
    public sealed class SerilogOptions
    {
        /// <summary>
        /// Получает или задает флаг автоматической активации Serilog при старте приложения.
        /// </summary>
        /// <returns><see langword="true"/>, если встроенный логер должен быть автоматически настроен; иначе — <see langword="false"/>.</returns>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// Получает или задает базовый путь для сохранения файлов логов. 
        /// Поддерживает относительные пути (например, "logs"),
        /// маркеры выхода из каталога (например, "../logs")
        /// и абсолютные пути (например, "/var/log/my_apps" или "C:/Logs/MyProject").
        /// </summary>
        /// <returns>Строка базового пути к каталогу логов (по умолчанию — "../_LOGS").</returns>
        public string Path { get; set; } = "../_LOGS";

        /// <summary>
        /// Получает или задает минимальный уровень логирования для всего приложения.
        /// Поддерживает стандартные текстовые значения: "Debug", "Information", "Warning", "Error", "Fatal".
        /// </summary>
        /// <returns>Строковое представление минимального уровня логирования (по умолчанию — "Warning").</returns>
        public string MinimumLevel { get; set; } = "Warning";

        /// <summary>
        /// Получает или задает максимальное количество последних записей лога, 
        /// удерживаемых в кольцевом буфере памяти для просмотра в веб-консоли.
        /// Если значение меньше или равно <c>0</c>, буферизация в памяти отключается.
        /// </summary>
        /// <returns>Максимальная емкость буфера (по умолчанию — <c>1000</c>).</returns>
        public int MemoryBufferCapacity { get; set; } = 1000;

        /// <summary>
        /// Получает или задает список префиксов путей HTTP-запросов, 
        /// информационные логи которых исключаются из кольцевого буфера памяти 
        /// (например, эндпоинт живого обновления веб-консоли).
        /// </summary>
        public string[] ExcludePaths { get; set; } = ["/Ans/System/Console"];

        /// <summary>
        /// Получает или задает срок хранения файлов журналов в днях (по умолчанию <c>30</c>; <c>0</c> — хранить бессрочно).
        /// </summary>
        public int RetainedDays { get; set; } = 30;
    }



    /// <summary>
    /// Параметры конфигурации генерации спецификации OpenAPI и интерактивной документации Scalar.
    /// </summary>
    public class ScalarOptions
    {
        /// <summary>
        /// Получает или задает флаг активации OpenAPI и интерфейса Scalar (по умолчанию <see langword="true"/>).
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Получает или задает заголовок страницы документации API.
        /// Если равен <see langword="null"/>, используется <see cref="LibWebOptions.AppTitle"/> или <see cref="LibWebOptions.AppName"/>.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Получает или задает базовый путь маршрута интерфейса Scalar (по умолчанию <c>"/scalar"</c>).
        /// </summary>
        public string RoutePrefix { get; set; } = "/scalar";

        /// <summary>
        /// Получает или задает флаг ограничения работы OpenAPI и Scalar только средой разработки 
        /// (<see cref="LibWebOptions.UseDeveloperMode"/>). По умолчанию <see langword="false"/>.
        /// </summary>
        public bool OnlyInDeveloperMode { get; set; } = false;

        /// <summary>
        /// Получает или задает флаг отображения уникальных идентификаторов операций (<c>operationId</c>).
        /// </summary>
        public bool ShowOperationId { get; set; } = true;
    }



    /// <summary>
    /// Настройки встроенной интеграции службы ASP.NET Core Data Protection.
    /// </summary>
    public sealed class DataProtectionOptions
    {
        /*
			"DataProtection": {
				"Path": "../secure-keys",
				"CertificatePath": "../secure-keys/dataprotection-encrypt.pfx",
				"CertificatePassword": "ВашНадежныйПарольОтСертификата"
			}
		 */

        /// <summary>
        /// Получает или задает базовый путь для персистентного хранения ключей шифрования.
        /// Поддерживает относительные пути (например, "data-protection"), маркеры выхода (например, "../data-protection") и абсолютные пути.
        /// </summary>
        /// <returns>Строка базового пути к каталогу ключей (по умолчанию — "../_DP").</returns>
        public string Path { get; set; } = "../_DP";

        /// <summary>
        /// Получает или задает путь к файлу сертификата X.509 (.pfx) для шифрования ключей Data Protection на диске.
        /// Если путь не указан, ключи будут сохраняться в незашифрованном виде (вызовет предупреждение WRN).
        /// </summary>
        /// <returns>Путь к файлу сертификата на диске либо <see langword="null"/>.</returns>
        public string? CertificatePath { get; set; } = null;

        /// <summary>
        /// Получает или задает пароль для открытия файла сертификата X.509.
        /// </summary>
        /// <returns>Строка пароля к сертификату либо <see langword="null"/>.</returns>
        public string? CertificatePassword { get; set; } = null;
    }



    /// <summary>
    /// Параметры конфигурации обработки прокси-заголовков.
    /// </summary>
    public class ProxyOptions
    {
        /// <summary>
        /// Получает или задает флаг принудительного включения поддержки прокси-заголовков Forwarded Headers.
        /// </summary>
        /// <returns><see langword="true"/>, если обработка заголовков обратного прокси включена; иначе — <see langword="false"/>.</returns>
        public bool UseForwardedHeaders { get; set; } = false;

        /// <summary>
        /// Получает или задает список доверенных IP-адресов и CIDR-подсетей прокси-серверов (например, "127.0.0.1;10.0.0.0/24").
        /// Если пустой — по умолчанию доверяется локальной петле (Loopback).
        /// </summary>
        /// <returns>Строка с перечислением IP-адресов или подсетей доверенных прокси-серверов через точку с запятой либо <see langword="null"/>.</returns>
        public string? KnownProxies { get; set; } = null;

        /// <summary>
        /// Получает или задает максимальное количество промежуточных прокси-серверов в цепочке заголовков X-Forwarded-* (по умолчанию 1).
        /// Увеличьте до 2, если запрос проходит последовательно через два балансировщика (например, IIS/Nginx -> YARP -> приложение).
        /// </summary>
        public int ForwardLimit { get; set; } = 1;
    }



    /// <summary>
    /// Параметры конфигурации аутентификации Web API по персональным API-ключам.
    /// </summary>
    public class ApiKeyOptions
    {
        /// <summary>
        /// Получает или задает имя HTTP-заголовка для передачи API-ключа (по умолчанию <c>"X-Api-Key"</c>).
        /// </summary>
        public string HeaderName { get; set; } = Auth.ApiKeyDefaults.DefaultHeaderName;

        /// <summary>
        /// Получает или задает словарь доверенных получателей (приложений или пользователей) 
        /// и PBKDF2-хэшей их персональных API-ключей.
        /// </summary>
        public Dictionary<string, string>? Clients { get; set; } = null;

        /// <summary>
        /// Получает или задает опциональное имя разрешенной группы подсетей из <see cref="SubnetsOptions"/>
        /// (<c>"Admin"</c>, <c>"Safe"</c> или <c>"Allow"</c>), из которой разрешены запросы по API-ключу.
        /// </summary>
        public string? AllowedSubnet { get; set; } = null;

        /// <summary>
        /// Получает или задает флаг отключения проверки подсети <see cref="AllowedSubnet"/> 
        /// в режиме разработки (<see cref="LibWebOptions.UseDeveloperMode"/>). По умолчанию <see langword="false"/>.
        /// </summary>
        public bool AllowInDeveloperMode { get; set; } = false;

        /// <summary>
        /// Получает или задает максимальное количество неудачных попыток проверки ключа с одного IP-адреса
        /// до временной блокировки (по умолчанию <c>10</c>).
        /// </summary>
        public int MaxFailedAttemptsPerIp { get; set; } = 10;

        /// <summary>
        /// Получает или задает длительность временной блокировки IP-адреса при превышении лимита неудачных попыток в минутах (по умолчанию <c>10</c>).
        /// </summary>
        public int BlockDurationMinutes { get; set; } = 10;

        /// <summary>
        /// Получает или задает скользящее время жизни кэша успешных проверок API-ключей в минутах (по умолчанию <c>10</c>).
        /// </summary>
        public int CacheDurationMinutes { get; set; } = 10;
    }



    /// <summary>
    /// Описывает параметры конфигурации для мета-тегов секции HEAD.
    /// </summary>
    public class MetaOptions
    {
        /// <summary>
        /// Получает или задает путь к изображению по умолчанию для протокола Open Graph (<c>og:image</c>).
        /// Поддерживает семантические префиксы ресурсов (например, <c>"site:images/og-default.jpg"</c>).
        /// </summary>
        public string? DefaultOgImage { get; set; }

        /// <summary>
        /// Получает или задает ширину изображения Open Graph по умолчанию в пикселях (<c>og:image:width</c>).
        /// Применяется только при использовании <see cref="DefaultOgImage"/>. Значение по умолчанию: <c>1200</c>.
        /// </summary>
        public int? DefaultOgImageWidth { get; set; } = 1200;

        /// <summary>
        /// Получает или задает высоту изображения Open Graph по умолчанию в пикселях (<c>og:image:height</c>).
        /// Применяется только при использовании <see cref="DefaultOgImage"/>. Значение по умолчанию: <c>630</c>.
        /// </summary>
        public int? DefaultOgImageHeight { get; set; } = 630;

        /// <summary>
        /// Получает или задает путь к специализированному изображению по умолчанию для превью ВКонтакте (<c>vk:image</c>).
        /// Поддерживает семантические префиксы ресурсов (например, <c>"site:images/vk-default.jpg"</c>).
        /// </summary>
        public string? DefaultVkImage { get; set; }
    }



    /// <summary>
    /// Параметры конфигурации собственного рантайм-компилятора Razor-представлений.
    /// </summary>
    public class DynamicCompilationOptions
    {
        /// <summary>
        /// Получает или задает флаг активации рантайм-компилятора представлений (по умолчанию <see langword="false"/>).
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Получает или задает список дополнительных пространств имен (C# namespaces),
        /// автоматически подключаемых ко всем динамически компилируемым Razor-представлениям.
        /// </summary>
        public string[]? AdditionalUsings { get; set; }

        /// <summary>
        /// Получает или задает порог количества точечных перекомпиляций представлений,
        /// после достижения которого автоматически выполняется сброс кэша и выгрузка сборок (по умолчанию <c>100</c>; <c>0</c> — отключено).
        /// </summary>
        public int AutoResetThreshold { get; set; } = 100;

        /// <summary>
        /// Получает или задает флаг автоматического фонового прогрева и пакетной компиляции
        /// всех Razor-представлений при запуске приложения (по умолчанию <see langword="true"/>).
        /// </summary>
        public bool WarmupOnStartup { get; set; } = true;

        /// <summary>
        /// Получает или задает интервал тишины (в минутах) после последней точечной компиляции представления,
        /// по истечении которого фрагментированные сборки переупаковываются в единую пакетную сборку
        /// (по умолчанию <c>5</c>; <c>0</c> — фоновая дефрагментация отключена).
        /// </summary>
        public int IdleDefragmentMinutes { get; set; } = 5;
    }



    /// <summary>
    /// Описывает параметры конфигурации совместного использования ресурсов между разными источниками (CORS) 
    /// для разграничения прав доступа к веб-приложению со стороны браузеров.
    /// </summary>
    public class CorsOptions
    {
        /// <summary>
        /// Получает или задает имя активного профиля CORS, применяемого ко всему приложению по умолчанию.
        /// </summary>
        /// <value>
        /// Строковое имя профиля (например, <c>"ALLOW ALL"</c>, <c>"ALLOW LOCAL"</c> или <c>"ALLOW CREDENTIALS"</c>).
        /// </value>
        /// <remarks>
        /// Допустимые стандартные константы профилей определены в классе <see cref="SuppCors"/>. 
        /// Если профиль не указан или равен <see langword="null"/>, глобальная CORS-политика не активируется
        /// и действует стандартная браузерная защита Same-Origin Policy (запрет междоменных запросов).
        /// </remarks>
        public string? Profile { get; set; } = null;


        /// <summary>
        /// Получает или задает коллекцию локальных адресов источников (Origins) разработчиков, 
        /// используемых для междоменной отладки клиентских интерфейсов.
        /// </summary>
        /// <value>
        /// Массив строковых URL-адресов локальных хостов (например, <c>["http://localhost:3000", "http://localhost:5173"]</c>).
        /// </value>
        public string[]? LocalOrigins { get; set; } = null;

        /// <summary>
        /// Получает или задает коллекцию доверенных корпоративных или внешних адресов источников (Origins), 
        /// которым разрешено выполнять междоменные запросы к ресурсам приложения в режиме Production.
        /// </summary>
        /// <value>
        /// Массив официальных строковых URL-адресов доверенных доменов (например, <c>["https://my-company.ru"]</c>).
        /// </value>
        /// <remarks>
        /// Данный список является обязательным для корректной работы политик безопасности 
        /// <see cref="SuppCors.CORS_ALLOW_TRUSTED"/> и <see cref="SuppCors.CORS_ALLOW_CREDENTIALS"/>.
        /// </remarks>
        public string[]? TrustedOrigins { get; set; } = null;
    }



    /// <summary>
    /// Конфигурация списков IP-подсетей с ленивой инициализацией типизированных CIDR-структур.
    /// </summary>
    public class SubnetsOptions
    {

        /* options */


        /// <summary>
        /// Получает или задает сырую CIDR-строку подсетей администраторов.
        /// </summary>
        public string? Admin { get; set; } = null;


        /// <summary>
        /// Получает или задает сырую CIDR-строку безопасных подсетей.
        /// </summary>
        public string? Safe { get; set; } = null;


        /// <summary>
        /// Получает или задает сырую CIDR-строку небезопасных подсетей.
        /// </summary>
        public string? Unsafe { get; set; } = null;


        /// <summary>
        /// Получает или задает сырую CIDR-строку разрешенных подсетей.
        /// </summary>
        public string? Allow { get; set; } = null;


        /// <summary>
        /// Получает или задает сырую CIDR-строку запрещенных подсетей.
        /// </summary>
        public string? Deny { get; set; } = null;


        /* readonly properties */


        /// <summary>
        /// Возвращает типизированный список подсетей администраторов с ленивой инициализацией.
        /// </summary>
        /// <returns>Объект списка подсетей <see cref="IPSubnetsList"/> или <see langword="null"/>, если CIDR-строка администраторов не задана.</returns>
        public IPSubnetsList? AdminSubnets
            => _getSubnets(Admin, ref field);


        /// <summary>
        /// Возвращает типизированный список безопасных подсетей с ленивой инициализацией.
        /// </summary>
        /// <returns>Объект списка подсетей <see cref="IPSubnetsList"/> или <see langword="null"/>, если CIDR-строка безопасной зоны не задана.</returns>
        public IPSubnetsList? SafeSubnets
            => _getSubnets(Safe, ref field);


        /// <summary>
        /// Возвращает типизированный список небезопасных подсетей с ленивой инициализацией.
        /// </summary>
        /// <returns>Объект списка подсетей <see cref="IPSubnetsList"/> или <see langword="null"/>, если CIDR-строка публичной зоны не задана.</returns>
        public IPSubnetsList? UnsafeSubnets
            => _getSubnets(Unsafe, ref field);


        /// <summary>
        /// Возвращает типизированный список разрешенных подсетей с ленивой инициализацией.
        /// </summary>
        /// <returns>Объект списка подсетей <see cref="IPSubnetsList"/> или <see langword="null"/>, если белый список CIDR не задан.</returns>
        public IPSubnetsList? AllowSubnets
            => _getSubnets(Allow, ref field);


        /// <summary>
        /// Возвращает типизированный список запрещенных подсетей с ленивой инициализацией.
        /// </summary>
        /// <returns>Объект списка подсетей <see cref="IPSubnetsList"/> или <see langword="null"/>, если черный список CIDR не задан.</returns>
        public IPSubnetsList? DenySubnets
            => _getSubnets(Deny, ref field);


        /* privates */


        private static IPSubnetsList? _getSubnets(
            string? value,
            ref IPSubnetsList? cache)
        {
            return string.IsNullOrEmpty(value)
                ? null
                : cache ??= new IPSubnetsList(value);
        }

    }



    /// <summary>
    /// Параметры конфигурации почтовой службы, реализующие интерфейс <see cref="IMailerServiceOptions"/> 
    /// из инфраструктуры библиотеки <c>Ans.Net10.Common</c>.
    /// </summary>
    public class MailServiceOptions
        : IMailerServiceOptions
    {
        /// <inheritdoc />
        public string SmtpServer { get; set; } = string.Empty;

        /// <inheritdoc />
        public int SmtpPort { get; set; } = 0;

        /// <inheritdoc />
        public bool SmtpUseSsl { get; set; } = false;

        /// <inheritdoc />
        public string SmtpUsername { get; set; } = string.Empty;

        /// <inheritdoc />
        public string SmtpPassword { get; set; } = string.Empty;

        /// <inheritdoc />
        public string DefaultFromAddress { get; set; } = string.Empty;

        /// <inheritdoc />
        public string? DefaultFromTitle { get; set; } = null;

        /// <inheritdoc />
        public string? DebugCc { get; set; } = null;
    }



    /// <summary>
    /// Параметры конфигурации сервиса работы с браузером <c>PuppeteerSharp</c>.
    /// </summary>
    public class PuppeteerSharpServiceOptions
    {
        /// <summary>
        /// Путь к каталогу для загрузки и хранения исполняемых файлов браузера.
        /// </summary>
        public string AppPath { get; set; } = string.Empty;

        /// <summary>
        /// Необязательный прямой путь к предустановленному исполняемому файлу Chromium/Chrome (если указан, автоскачивание не выполняется).
        /// </summary>
        public string? ExecutablePath { get; set; } = null;

        /// <summary>
        /// Включает аргументы <c>--no-sandbox</c> и <c>--disable-setuid-sandbox</c> (требуется в Docker/Linux-контейнерах без user namespaces; по умолчанию <see langword="false"/>).
        /// </summary>
        public bool NoSandbox { get; set; } = false;

        /// <summary>
        /// Максимальное количество одновременно открытых вкладок браузера при генерации документов (по умолчанию 4).
        /// </summary>
        public int MaxConcurrentPages { get; set; } = 4;
    }

}
