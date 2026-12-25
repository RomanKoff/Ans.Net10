// rev 2026-12-24

using Ans.Net10.Common;
using Ans.Net10.Common.Services;
using Ans.Net10.Web.Api;
using Ans.Net10.Web.Areas.Ans;
using Ans.Net10.Web.Auth;
using Ans.Net10.Web.Compilation;
using Ans.Net10.Web.Middlewares;
using Ans.Net10.Web.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor.Compilation;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.WebEncoders;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace Ans.Net10.Web
{

    /// <summary>
    /// Предоставляет статические методы расширения для автоматической "zero-configuration" 
    /// инициализации и настройки инфраструктуры веб-библиотеки Ans в конвейере приложения.
    /// </summary>
    public static partial class LibWebStartup
    {

        /* functions */


        /// <summary>
        /// Выполняет централизованную регистрацию сервисов библиотеки.
        /// </summary>
        /// <param name="builder">Архитектурный строитель веб-приложения <see cref="WebApplicationBuilder"/>.</param>
        /// <param name="options">
        /// Опциональный экземпляр конфигурации <see cref="LibWebOptions"/>.
        /// Если равен <see langword="null"/>, параметры автоматически считываются и валидируются из секции <c>Ans.Net10.Web</c> конфигурации приложения.
        /// Если передан явно, выполняется его валидация методом <see cref="LibWebOptions.Test"/>.
        /// </param>
        /// <returns>Строитель <see cref="WebApplicationBuilder"/> для последующей кастомизации конвейера MVC фреймворка.</returns>
        /// <exception cref="ArgumentNullException">
        /// Вызывается, если переданный параметр <paramref name="builder"/> равен <see langword="null"/>.
        /// </exception>
        public static WebApplicationBuilder Add_AnsNet10Web(
            this WebApplicationBuilder builder,
            LibWebOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(builder);

            //--- host lifetime (Windows Service / Linux systemd)
            if (OperatingSystem.IsWindows())
                builder.Services.AddWindowsService();
            else if (OperatingSystem.IsLinux())
                builder.Services.AddSystemd();

            var options1 = options ?? AppSettingsFactory.GetOptions<LibWebOptions>(builder.Configuration);
            builder.Services.AddSingleton(options1);

            var env1 = builder.Environment;
            var appName1 = options1.AppName ?? env1.ApplicationName;

            //--- culture
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            builder.Services.Configure<RequestLocalizationOptions>(o =>
            {
                var defaultCulture1 = new CultureInfo(options1.DefaultCulture);
                o.DefaultRequestCulture = new(defaultCulture1);
                o.SupportedCultures = [defaultCulture1];
                o.SupportedUICultures = [defaultCulture1];
            });
            builder.Services.Configure<WebEncoderOptions>(o =>
                o.TextEncoderSettings = new TextEncoderSettings(
                    UnicodeRanges.BasicLatin,
                    UnicodeRanges.Cyrillic));

            //--- lib Serilog
            if (options1.Serilog is not null && options1.Serilog.Enabled)
            {
                const string logTemplate1 = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{Exception}\n";
                const string errorLogTemplate1 = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{TraceId}] {Message:lj}{Exception}\n";

                static DateTime funcLogHourKey1(LogEvent x) =>
                    new(x.Timestamp.Year, x.Timestamp.Month, x.Timestamp.Day, x.Timestamp.Hour, 0, 0, DateTimeKind.Utc);

                var basePath1 = _resolvePath(options1.Serilog.Path, "logs", env1.ContentRootPath);

                if (!Enum.TryParse<LogEventLevel>(options1.Serilog.MinimumLevel, true, out var rootLevel1))
                    rootLevel1 = LogEventLevel.Information;

                AnsMemoryLogStore? memoryLogStore1 = null;
                if (options1.Serilog.MemoryBufferCapacity > 0)
                {
                    memoryLogStore1 = new AnsMemoryLogStore(options1.Serilog.MemoryBufferCapacity);
                    builder.Services.AddSingleton(memoryLogStore1);
                }

                builder.Host.UseSerilog((context, services, loggerConfiguration) =>
                {
                    loggerConfiguration
                        .MinimumLevel.Is(rootLevel1)
                        .Enrich.FromLogContext()
                        .Enrich.With<_LogSanitizerEnricher>()
                        .Filter.ByExcluding(x =>
                        {
                            if (x.Level > LogEventLevel.Information)
                                return false;

                            if (x.Properties.TryGetValue("RequestPath", out var pathProp1)
                                && pathProp1 is ScalarValue { Value: string reqPath1 })
                            {
                                foreach (var exclude1 in options1.Serilog.ExcludePaths)
                                    if (!string.IsNullOrEmpty(exclude1)
                                        && reqPath1.StartsWith(exclude1, StringComparison.OrdinalIgnoreCase))
                                        return true;
                                var consoleApi1 = options1.SystemHelpers.ConsoleApiUrl;
                                if (!string.IsNullOrEmpty(consoleApi1)
                                    && reqPath1.StartsWith(consoleApi1, StringComparison.OrdinalIgnoreCase))
                                    return true;
                            }
                            return false;
                        })
                        .WriteTo.Console();

                    if (memoryLogStore1 is not null)
                        loggerConfiguration.WriteTo.Sink(
                            new AnsMemoryLogSink(memoryLogStore1, options1.Serilog.ExcludePaths));

                    loggerConfiguration
                        // Debug
                        .WriteTo.Logger(lc => lc
                            .Filter.ByIncludingOnly(x => x.Level == LogEventLevel.Debug)
                            .WriteTo.Map(
                                keySelector: funcLogHourKey1,
                                configure: (dateTime1, writer1) => writer1.File(
                                    path: $"{basePath1}/{appName1}/{dateTime1:yyyy-MM}/debug_{dateTime1:dd-HH}.txt",
                                    rollingInterval: RollingInterval.Infinite,
                                    retainedFileCountLimit: null,
                                    outputTemplate: logTemplate1
                                ),
                                sinkMapCountLimit: 2))

                        // Information
                        .WriteTo.Logger(lc => lc
                            .Filter.ByIncludingOnly(x => x.Level == LogEventLevel.Information)
                            .WriteTo.Map(
                                keySelector: funcLogHourKey1,
                                configure: (dateTime1, writer1) => writer1.File(
                                    path: $"{basePath1}/{appName1}/{dateTime1:yyyy-MM}/info_{dateTime1:dd-HH}.txt",
                                    rollingInterval: RollingInterval.Infinite,
                                    retainedFileCountLimit: null,
                                    outputTemplate: logTemplate1
                                ),
                                sinkMapCountLimit: 2))

                        // Warning
                        .WriteTo.Logger(lc => lc
                            .Filter.ByIncludingOnly(x => x.Level == LogEventLevel.Warning)
                            .WriteTo.Map(
                                keySelector: funcLogHourKey1,
                                configure: (dateTime1, writer1) => writer1.File(
                                    path: $"{basePath1}/{appName1}/{dateTime1:yyyy-MM}/warn_{dateTime1:dd-HH}.txt",
                                    rollingInterval: RollingInterval.Infinite,
                                    retainedFileCountLimit: null,
                                    outputTemplate: errorLogTemplate1
                                ),
                                sinkMapCountLimit: 2))

                        // Error
                        .WriteTo.Logger(lc => lc
                            .Filter.ByIncludingOnly(x => x.Level == LogEventLevel.Error)
                            .WriteTo.Map(
                                keySelector: funcLogHourKey1,
                                configure: (dateTime1, writer1) => writer1.File(
                                    path: $"{basePath1}/{appName1}/{dateTime1:yyyy-MM}/err_{dateTime1:dd-HH}.txt",
                                    rollingInterval: RollingInterval.Infinite,
                                    retainedFileCountLimit: null,
                                    outputTemplate: errorLogTemplate1
                                ),
                                sinkMapCountLimit: 2))

                        // Fatal
                        .WriteTo.Logger(lc => lc
                            .MinimumLevel.Fatal()
                            .WriteTo.Map(
                                keySelector: funcLogHourKey1,
                                configure: (dateTime1, writer1) => writer1.File(
                                    path: $"{basePath1}/{appName1}/{dateTime1:yyyy-MM}/fatal_{dateTime1:dd-HH}.txt",
                                    rollingInterval: RollingInterval.Infinite,
                                    retainedFileCountLimit: null,
                                    outputTemplate: errorLogTemplate1
                                ),
                                sinkMapCountLimit: 2));
                });
            }

            //--- data protection
            var dpBasePath1 = _resolvePath(options1.DataProtection.Path, "data-protection", env1.ContentRootPath);
            var finalDpPath1 = Path.Combine(dpBasePath1, appName1);
            var dpBuilder1 = builder.Services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(finalDpPath1))
                .SetApplicationName(appName1);
            if (!string.IsNullOrWhiteSpace(options1.DataProtection.CertificatePath))
            {
                var certPath1 = _resolvePath(options1.DataProtection.CertificatePath, string.Empty, env1.ContentRootPath);
                if (!File.Exists(certPath1))
                    throw new FileNotFoundException(
                        $"DataProtection certificate file not found: '{certPath1}'.",
                        certPath1);
                var certificate1 = X509CertificateLoader.LoadPkcs12FromFile(
                    certPath1,
                    options1.DataProtection.CertificatePassword,
                    X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet);
                builder.Services.AddSingleton(certificate1);
                dpBuilder1.ProtectKeysWithCertificate(certificate1);
            }

            //---
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddHybridCache(o =>
            {
                o.DefaultEntryOptions = SuppCache.HYBRID_CACHE_5MIN;
            });
            builder.Services.AddHttpClient();
            builder.Services.AddResponseCaching();
            builder.Services.AddExceptionHandler<AnsExceptionHandler>();

            //--- sessions
            if (options1.UseSession)
            {
                builder.Services.AddDistributedMemoryCache();
                builder.Services.AddSession();
            }

            //--- cors
            builder.Services.AddCors(o => SuppCors.RegisterPolicies(o, options1));

            //--- nodes & sitemap
            builder.Services.AddSitemapContributor<Ans_SitemapContributor>();
            builder.Services.AddSingleton<SitemapBuilder>();
            builder.Services.AddSingleton<NodesMapper>();
            builder.Services.AddHostedService<ViewsWatcherService>();

            //--- mail service
            if (options1.MailService is not null)
                builder.Services.AddSingleton<IMailerService, Ans_MailerService>(
                    _ => new Ans_MailerService(options1.MailService));
            else
                builder.Services.AddSingleton<IMailerService, Fake_MailerService>();

            //--- lib PuppeteerSharp
            if (options1.PuppeteerSharpService is not null)
            {
                builder.Services.AddSingleton<IBrowserFactory, PuppeteerBrowserFactory>(
                    _ => new PuppeteerBrowserFactory(options1.PuppeteerSharpService));
                builder.Services.AddScoped<IPdfService, AnsPdfService>();
            }

            //---
            builder.Services.AddMemoryCache();
            builder.Services.AddScoped<IViewRenderService, AnsViewRenderService>();
            builder.Services.AddScoped<CurrentContext>();
            builder.Services.AddScoped<AnsSystemAccessService>();
            builder.Services.AddRazorPages();

            //--- mvc
            var mvcBuilder1 = builder.Services
                .AddControllersWithViews(o =>
                {
                    o.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(
                        _ => Common.Resources.Form.Text_ValueIsRequired);

                    foreach (var profile1 in SuppWebCache.HTTP_CACHE_PROFILES)
                        o.CacheProfiles.Add(profile1.Key, profile1.Value);

                    if (options1.UseSession)
                        o.Filters.Add(new ResponseCacheAttribute
                        {
                            CacheProfileName = SuppWebCache.HTTP_CACHE_NONE_NAME
                        });
                });

            //--- json
            mvcBuilder1.AddJsonOptions(o =>
            {
                var baseOptions1 = SuppJson.DEFAULT_JSON_SERIALIZER_OPTIONS;
                o.JsonSerializerOptions.DefaultIgnoreCondition = baseOptions1.DefaultIgnoreCondition;
                o.JsonSerializerOptions.PropertyNameCaseInsensitive = baseOptions1.PropertyNameCaseInsensitive;
                o.JsonSerializerOptions.WriteIndented = baseOptions1.WriteIndented;
                o.JsonSerializerOptions.Encoder = baseOptions1.Encoder;
            });

            //--- dynamic compilation
            if (options1.DynamicCompilation is { Enabled: true })
            {
                builder.Services.AddSingleton<AnsMetadataReferenceProvider>();
                builder.Services.AddSingleton<AnsRazorViewCompiler>();
                builder.Services.Replace(
                    ServiceDescriptor.Singleton<IViewCompilerProvider, AnsRazorViewCompilerProvider>());
                if (options1.DynamicCompilation.WarmupOnStartup
                    || options1.DynamicCompilation.IdleDefragmentMinutes > 0)
                    builder.Services.AddHostedService<AnsRazorWarmupService>();
            }

            SuppConsole.WriteColor(ConsoleColor.Yellow, "\nAdd_AnsNet10WebApp() — OK");
            SuppConsole.WriteColor(ConsoleColor.Yellow, "\n======================================\n\n");

            return builder;
        }


        /// <summary>
        /// Выполняет централизованную регистрацию сервисов библиотеки для динамических веб-приложений АРМ и Web API,
        /// включая подсистемы аутентификации (API-ключи, OIDC), политики авторизации и документацию OpenAPI/Scalar.
        /// </summary>
        /// <param name="builder">Архитектурный строитель веб-приложения <see cref="WebApplicationBuilder"/>.</param>
        /// <param name="options">
        /// Опциональный экземпляр конфигурации <see cref="LibWebOptions"/>.
        /// Если равен <see langword="null"/>, параметры автоматически считываются из конфигурации приложения.
        /// </param>
        /// <returns>Строитель <see cref="WebApplicationBuilder"/> для последующей кастомизации конвейера.</returns>
        /// <exception cref="ArgumentNullException">
        /// Вызывается, если переданный параметр <paramref name="builder"/> равен <see langword="null"/>.
        /// </exception>
        public static WebApplicationBuilder Add_AnsNet10WebArm(
            this WebApplicationBuilder builder,
            LibWebOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Add_AnsNet10Web(options);

            var options1 = builder.Services
                .FirstOrDefault(d => d.ServiceType == typeof(LibWebOptions))
                ?.ImplementationInstance as LibWebOptions
                ?? AppSettingsFactory.GetOptions<LibWebOptions>(builder.Configuration);

            if (options1.ApiKey is not null)
            {
                builder.Services
                    .AddAuthentication(o =>
                    {
                        o.DefaultAuthenticateScheme = ApiKeyDefaults.AuthenticationScheme;
                        o.DefaultChallengeScheme = ApiKeyDefaults.AuthenticationScheme;
                    })
                    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
                        ApiKeyDefaults.AuthenticationScheme,
                        null);
            }

            builder.Services.AddAuthorization(o => o.AddAnsPolicies());

            if (_isScalarActive(options1))
            {
                builder.Services.AddOpenApi(o =>
                {
                    if (options1.ApiKey is not null)
                    {
                        var headerName1 = string.IsNullOrWhiteSpace(options1.ApiKey.HeaderName)
                            ? ApiKeyDefaults.DefaultHeaderName
                            : options1.ApiKey.HeaderName.Trim();

                        o.AddDocumentTransformer((document, context, cancellationToken) =>
                        {
                            var scheme1 = new OpenApiSecurityScheme
                            {
                                Type = SecuritySchemeType.ApiKey,
                                Name = headerName1,
                                In = ParameterLocation.Header,
                                Description = $"API key authentication via '{headerName1}' header."
                            };

                            document.Components ??= new OpenApiComponents();
                            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                            document.Components.SecuritySchemes[ApiKeyDefaults.AuthenticationScheme] = scheme1;

                            document.Security ??= [];
                            document.Security.Add(new OpenApiSecurityRequirement
                            {
                                [new OpenApiSecuritySchemeReference(ApiKeyDefaults.AuthenticationScheme, document)] = []
                            });

                            return Task.CompletedTask;
                        });
                    }
                });
            }

            SuppConsole.WriteColor(ConsoleColor.Yellow, "\nAdd_AnsNet10WebArm() — OK");
            SuppConsole.WriteColor(ConsoleColor.Yellow, "\n======================================\n\n");

            return builder;
        }


        /* methods */


        /// <summary>
        /// Асинхронно конфигурирует конвейер обработки входящих HTTP-запросов (Middleware Pipeline).
        /// </summary>
        /// <param name="app">Экземляр выполняемого веб-приложения <see cref="WebApplication"/>.</param>
        /// <param name="sitemapBuilder">Опциональный делегат для программного дополнения карты сайта при инициализации.</param>
        /// <param name="configurePipeline">
        /// Опциональный делегат для встраивания прикладных middleware (например, <c>UseAuthentication</c>, <c>UseAuthorization</c>, <c>UseRateLimiter</c>)
        /// после маршрутизации и CORS, но до маппинга конечных точек MVC и Razor Pages.
        /// </param>
        /// <returns>Задача, представляющая асинхронную операцию настройки конвейера.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если параметр <paramref name="app"/> равен <see langword="null"/>.</exception>
        public static async Task Use_AnsNet10WebAsync(
            this WebApplication app,
            Action<SitemapBuilder>? sitemapBuilder = null,
            Action<WebApplication>? configurePipeline = null)
        {
            ArgumentNullException.ThrowIfNull(app);

            var options1 = app.Services.GetRequiredService<LibWebOptions>();

            //--- proxy
            app.UseAnsForwardedHeaders(options1);

            //--- localization
            app.UseRequestLocalization();

            //--- ignore dev/browser probe requests
            app.Use(async (ctx, next) =>
            {
                if (ctx.Request.Path.StartsWithSegments("/_framework", StringComparison.OrdinalIgnoreCase))
                {
                    ctx.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
                await next(ctx).ConfigureAwait(false);
            });

            //--- errors
            if (options1.UseDeveloperMode)
            {
                app.UseDeveloperExceptionPage();
                app.UseStatusCodePages();
            }
            else
            {
                var path1 = options1.Errors.RazorPageErrorsPath;
                app.UseExceptionHandler(new ExceptionHandlerOptions
                {
                    ExceptionHandlingPath = path1,
                    StatusCodeSelector = ex => ex is AnsHttpException httpEx
                        ? (int)httpEx.StatusCode
                        : StatusCodes.Status500InternalServerError
                });
                app.UseStatusCodePagesWithReExecute(path1, "?code={0}");
            }

            //--- https
            if (!options1.UseDeveloperMode)
                app.UseHsts();
            app.UseHttpsRedirection();

            //--- static files
            var staticFileOptions1 = new StaticFileOptions();
            if (options1.Mimetypes is not null && options1.Mimetypes.Length > 0)
            {
                var mimeProvider1 = new FileExtensionContentTypeProvider();
                foreach (var mime1 in options1.Mimetypes)
                {
                    if (string.IsNullOrEmpty(mime1))
                        continue;
                    var parts1 = mime1.Split('|');
                    if (parts1.Length == 2
                        && !string.IsNullOrWhiteSpace(parts1[0])
                        && !string.IsNullOrWhiteSpace(parts1[1]))
                        mimeProvider1.Mappings[parts1[0]] = parts1[1];
                }
                staticFileOptions1.ContentTypeProvider = mimeProvider1;
            }

            //-- cors
            var corsProfile1 = options1.Cors?.Profile;
            if (!string.IsNullOrWhiteSpace(corsProfile1))
            {
                var corsService1 = app.Services.GetRequiredService<ICorsService>();
                if (!SuppCors.BuildPolicies(options1).TryGetValue(corsProfile1, out var corsPolicy1))
                {
                    var corsPolicyProvider1 = app.Services.GetRequiredService<ICorsPolicyProvider>();
                    corsPolicy1 = await corsPolicyProvider1
                        .GetPolicyAsync(new DefaultHttpContext { RequestServices = app.Services }, corsProfile1)
                        .ConfigureAwait(false);
                }

                if (corsPolicy1 is not null)
                    staticFileOptions1.OnPrepareResponse = x =>
                    {
                        var corsResult1 = corsService1.EvaluatePolicy(x.Context, corsPolicy1);
                        corsService1.ApplyResult(corsResult1, x.Context.Response);
                    };
            }

            app.UseStaticFiles(staticFileOptions1);

            //--- fix url
            app.UseMiddleware<AnsUrlCanonicalizationMiddleware>();

            //--- routing & cors
            app.UseRouting();
            if (!string.IsNullOrWhiteSpace(corsProfile1))
                app.UseCors(corsProfile1);

            //--- caching
            app.UseResponseCaching();

            //--- sessions
            if (options1.UseSession)
                app.UseSession();

            //--- authentication & authorization
            if (options1.ApiKey is not null)
            {
                app.UseAuthentication();
                app.UseAuthorization();
            }

            //--- custom application pipeline (rate limiting, extra middlewares, etc.)
            configurePipeline?.Invoke(app);

            //--- static assets
            var staticAssetsManifest1 = Path.Combine(
                AppContext.BaseDirectory,
                $"{app.Environment.ApplicationName}.staticwebassets.endpoints.json");
            if (File.Exists(staticAssetsManifest1))
                app.MapStaticAssets();

            //--- sitemap profiler
            app.UseMiddleware<AnsSitemapProfilerMiddleware>();

            //--- mvc
            if (options1.Routes is not null)
                app.AddRoutes(options1.Routes);
            app.MapControllers();
            app.MapRazorPages();

            //--- system apis (отключаются, если в конфигурации задана пустая строка "")
            if (options1.Serilog.Enabled && options1.Serilog.MemoryBufferCapacity > 0
                && !string.IsNullOrWhiteSpace(options1.SystemHelpers.ConsoleApiUrl))
                app.AnsApi_Console(options1.SystemHelpers.ConsoleApiUrl);

            if (options1.DynamicCompilation is { Enabled: true }
                && !string.IsNullOrWhiteSpace(options1.SystemHelpers.CompileApiUrl))
                app.AnsApi_Compile(options1.SystemHelpers.CompileApiUrl);

            if (!string.IsNullOrWhiteSpace(options1.SystemHelpers.SystemAccessApiUrl))
                app.AnsApi_SystemAccess(options1.SystemHelpers.SystemAccessApiUrl);

            //--- sitemap initialization
            var sitemapBuilder1 = app.Services.GetRequiredService<SitemapBuilder>();
            sitemapBuilder1.CustomBuilder = sitemapBuilder;
            await sitemapBuilder1
                .InitializeAsync(app.Lifetime.ApplicationStopping)
                .ConfigureAwait(false);

            //--- nodes views initialization
            var nodesMapper1 = app.Services.GetRequiredService<NodesMapper>();
            await nodesMapper1
                .InitializeAsync(app.Lifetime.ApplicationStopping)
                .ConfigureAwait(false);

            //--- cleanup old logs
            if (options1.Serilog is { Enabled: true, RetainedDays: > 0 })
            {
                var appName1 = options1.AppName ?? app.Environment.ApplicationName;
                var basePath1 = _resolvePath(options1.Serilog.Path, "logs", app.Environment.ContentRootPath);
                var appLogDir1 = Path.Combine(basePath1, appName1);
                var cutoffUtc1 = DateTime.UtcNow.AddDays(-options1.Serilog.RetainedDays);
                var stoppingToken1 = app.Lifetime.ApplicationStopping;
                _ = Task.Run(() => _cleanupOldLogs(appLogDir1, cutoffUtc1, stoppingToken1), stoppingToken1);
            }

            SuppConsole.WriteColor(ConsoleColor.Yellow, "\nUse_AnsNet10WebAppAsync() — OK");
            SuppConsole.WriteColor(ConsoleColor.Yellow, "\n======================================\n\n");
        }


        /// <summary>
        /// Асинхронно конфигурирует конвейер обработки входящих HTTP-запросов для веб-приложений АРМ и Web API.
        /// </summary>
        /// <param name="app">Экземпляр выполняемого веб-приложения <see cref="WebApplication"/>.</param>
        /// <param name="sitemapBuilder">Опциональный делегат для программного дополнения карты сайта при инициализации.</param>
        /// <param name="configurePipeline">
        /// Опциональный делегат для встраивания дополнительных прикладных middleware.
        /// </param>
        /// <param name="configureScalar">
        /// Опциональный делегат для дополнительной настройки интерфейса документации <see cref="Scalar.AspNetCore.ScalarOptions"/>.
        /// </param>
        /// <returns>Задача, представляющая асинхронную операцию настройки конвейера.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если параметр <paramref name="app"/> равен <see langword="null"/>.</exception>
        public static async Task Use_AnsNet10WebArmAsync(
            this WebApplication app,
            Action<SitemapBuilder>? sitemapBuilder = null,
            Action<WebApplication>? configurePipeline = null,
            Action<Scalar.AspNetCore.ScalarOptions>? configureScalar = null)
        {
            ArgumentNullException.ThrowIfNull(app);

            var options1 = app.Services.GetRequiredService<LibWebOptions>();

            await app
                .Use_AnsNet10WebAsync(sitemapBuilder, configurePipeline)
                .ConfigureAwait(false);

            if (_isScalarActive(options1))
            {
                var scalarOpts1 = options1.Scalar!;
                var title1 = scalarOpts1.Title
                    ?? options1.AppTitle
                    ?? options1.AppName
                    ?? app.Environment.ApplicationName;
                var prefix1 = string.IsNullOrWhiteSpace(scalarOpts1.RoutePrefix)
                    ? "/scalar"
                    : $"/{scalarOpts1.RoutePrefix.Trim().Trim('/')}";

                app.MapOpenApi();
                app.MapScalarApiReference(prefix1, o =>
                {
                    o.WithTitle(title1);
                    o.WithTheme(ScalarTheme.Default);
                    o.HiddenClients = true;
                    o.HideDeveloperTools();
                    o.HideDocumentDownload();
                    o.OpenApiRoutePattern = "/openapi/{documentName}.json";

                    if (scalarOpts1.ShowOperationId)
                        o.ShowOperationId();

                    if (options1.ApiKey is not null)
                        o.AddPreferredSecuritySchemes(ApiKeyDefaults.AuthenticationScheme);

                    configureScalar?.Invoke(o);
                });
            }

            SuppConsole.WriteColor(ConsoleColor.Yellow, "\nUse_AnsNet10WebArmAsync() — OK");
            SuppConsole.WriteColor(ConsoleColor.Yellow, "\n======================================\n\n");
        }


        /// <summary>
        /// Регистрирует модульный поставщик программных узлов карты сайта в контейнере зависимостей.
        /// </summary>
        /// <typeparam name="TContributor">Тип поставщика, реализующего <see cref="ISitemapContributor"/>.</typeparam>
        /// <param name="services">Коллекция дескрипторов сервисов.</param>
        /// <returns>Коллекция <see cref="IServiceCollection"/> для цепочки вызовов.</returns>
        public static IServiceCollection AddSitemapContributor<TContributor>(
            this IServiceCollection services)
            where TContributor
            : class,
            ISitemapContributor
        {
            ArgumentNullException.ThrowIfNull(services);
            services.TryAddEnumerable(ServiceDescriptor.Singleton<ISitemapContributor, TContributor>());
            return services;
        }


        /* privates */


        private static string _resolvePath(
            string? path,
            string defaultPath,
            string contentRootPath)
        {
            var raw1 = string.IsNullOrWhiteSpace(path)
                ? defaultPath
                : path.Trim().TrimEnd('/', '\\');

            return Path.IsPathRooted(raw1)
                ? Path.GetFullPath(raw1)
                : Path.GetFullPath(Path.Combine(contentRootPath, raw1));
        }


        private static void _cleanupOldLogs(
            string appLogDir,
            DateTime cutoffUtc,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!Directory.Exists(appLogDir))
                    return;

                foreach (var file1 in Directory.EnumerateFiles(appLogDir, "*.txt", SearchOption.AllDirectories))
                {
                    if (cancellationToken.IsCancellationRequested)
                        return;

                    if (File.GetLastWriteTimeUtc(file1) < cutoffUtc)
                        File.Delete(file1);
                }

                foreach (var dir1 in Directory.EnumerateDirectories(appLogDir))
                {
                    if (cancellationToken.IsCancellationRequested)
                        return;

                    if (!Directory.EnumerateFileSystemEntries(dir1).Any())
                        Directory.Delete(dir1, recursive: false);
                }
            }
            catch
            {
            }
        }


        private static bool _isScalarActive(
            LibWebOptions options)
        {
            return options.Scalar is { Enabled: true }
                && (!options.Scalar.OnlyInDeveloperMode || options.UseDeveloperMode);
        }


        /* internal classes */


        private sealed class _LogSanitizerEnricher
            : Serilog.Core.ILogEventEnricher
        {

            public void Enrich(
                LogEvent logEvent,
                Serilog.Core.ILogEventPropertyFactory propertyFactory)
            {
                if (logEvent.Properties.Count == 0)
                    return;

                List<LogEventProperty>? updates1 = null;

                foreach (var kv1 in logEvent.Properties)
                {
                    if (kv1.Value is ScalarValue { Value: string raw1 }
                        && _hasControlChars(raw1))
                    {
                        var clean1 = _sanitize(raw1);
                        updates1 ??= [];
                        updates1.Add(new LogEventProperty(kv1.Key, new ScalarValue(clean1)));
                    }
                }

                if (updates1 is not null)
                {
                    foreach (var prop1 in updates1)
                        logEvent.AddOrUpdateProperty(prop1);
                }
            }


            private static bool _hasControlChars(
                string value)
            {
                foreach (var ch1 in value)
                {
                    if (ch1 is '\r' or '\n' or '\t' || char.IsControl(ch1))
                        return true;
                }
                return false;
            }


            private static string _sanitize(
                string value)
            {
                var sb1 = new StringBuilder(value.Length);
                foreach (var ch1 in value)
                {
                    switch (ch1)
                    {
                        case '\r':
                            sb1.Append("\\r");
                            break;
                        case '\n':
                            sb1.Append("\\n");
                            break;
                        case '\t':
                            sb1.Append("\\t");
                            break;
                        default:
                            if (!char.IsControl(ch1))
                                sb1.Append(ch1);
                            break;
                    }
                }
                return sb1.ToString();
            }

        }

    }

}
