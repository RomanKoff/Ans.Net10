// rev 2026-11-30

using Ans.Net10.Common;
using Ans.Net10.Common.Services;
using Ans.Net10.Web.Api;
using Ans.Net10.Web.Areas.Ans;
using Ans.Net10.Web.Compilation;
using Ans.Net10.Web.Middlewares;
using Ans.Net10.Web.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor.Compilation;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.WebEncoders;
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
        /// <returns>Строитель <see cref="WebApplicationBuilder"/> для последующей кастомизации конвейера MVC фреймворка.</returns>
        /// <exception cref="ArgumentNullException">
        /// Вызывается, если переданный параметр <paramref name="builder"/> равен <see langword="null"/>.
        /// </exception>
        public static WebApplicationBuilder Add_AnsNet10Web(
            this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            //--- host lifetime (Windows Service / Linux systemd)
            if (OperatingSystem.IsWindows())
                builder.Services.AddWindowsService();
            else if (OperatingSystem.IsLinux())
                builder.Services.AddSystemd();

            var options1 = AppSettingsFactory.GetOptions<LibWebOptions>(builder.Configuration);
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

                static DateTime funcLogHourKey1(LogEvent x) =>
                    new(x.Timestamp.Year, x.Timestamp.Month, x.Timestamp.Day, x.Timestamp.Hour, 0, 0, DateTimeKind.Utc);

                var basePath1 = string.IsNullOrWhiteSpace(options1.Serilog.Path)
                    ? "logs" : options1.Serilog.Path.TrimEnd('/');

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
                                )))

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
                                )))

                        // Warning
                        .WriteTo.Logger(lc => lc
                            .Filter.ByIncludingOnly(x => x.Level == LogEventLevel.Warning)
                            .WriteTo.Map(
                                keySelector: funcLogHourKey1,
                                configure: (dateTime1, writer1) => writer1.File(
                                    path: $"{basePath1}/{appName1}/{dateTime1:yyyy-MM}/warn_{dateTime1:dd-HH}.txt",
                                    rollingInterval: RollingInterval.Infinite,
                                    retainedFileCountLimit: null,
                                    outputTemplate: logTemplate1
                                )))

                        // Error
                        .WriteTo.Logger(lc => lc
                            .Filter.ByIncludingOnly(x => x.Level == LogEventLevel.Error)
                            .WriteTo.Map(
                                keySelector: funcLogHourKey1,
                                configure: (dateTime1, writer1) => writer1.File(
                                    path: $"{basePath1}/{appName1}/{dateTime1:yyyy-MM}/err_{dateTime1:dd-HH}.txt",
                                    rollingInterval: RollingInterval.Infinite,
                                    retainedFileCountLimit: null,
                                    outputTemplate: logTemplate1
                                )))

                        // Fatal
                        .WriteTo.Logger(lc => lc
                            .MinimumLevel.Fatal()
                            .WriteTo.Map(
                                keySelector: funcLogHourKey1,
                                configure: (dateTime1, writer1) => writer1.File(
                                    path: $"{basePath1}/{appName1}/{dateTime1:yyyy-MM}/fatal_{dateTime1:dd-HH}.txt",
                                    rollingInterval: RollingInterval.Infinite,
                                    retainedFileCountLimit: null,
                                    outputTemplate: logTemplate1
                                )));
                });
            }

            //--- data protection
            var dpBasePath1 = string.IsNullOrWhiteSpace(options1.DataProtection.Path)
                ? "data-protection"
                : options1.DataProtection.Path.TrimEnd('/');
            var finalDpPath1 = Path.Combine(dpBasePath1, appName1);
            var dpBuilder1 = builder.Services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo(finalDpPath1))
                .SetApplicationName(appName1);
            if (!string.IsNullOrWhiteSpace(options1.DataProtection.CertificatePath))
            {
                var certPath1 = Path.Combine(builder.Environment.ContentRootPath, options1.DataProtection.CertificatePath);
                if (File.Exists(certPath1))
                {
                    using var certificate1 = X509CertificateLoader.LoadPkcs12FromFile(
                        certPath1,
                        options1.DataProtection.CertificatePassword,
                        X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.EphemeralKeySet);
                    dpBuilder1.ProtectKeysWithCertificate(certificate1);
                }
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


        /* methods */


        /// <summary>
        /// Асинхронно конфигурирует конвейер обработки входящих HTTP-запросов (Middleware Pipeline).
        /// </summary>
        /// <param name="app">Экземпляр выполняемого веб-приложения <see cref="WebApplication"/>.</param>
        /// <param name="sitemapBuilder">Опциональный делегат для программного дополнения карты сайта при инициализации.</param>
        /// <returns>Задача, представляющая асинхронную операцию настройки конвейера.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если параметр <paramref name="app"/> равен <see langword="null"/>.</exception>
        public static async Task Use_AnsNet10WebAsync(
            this WebApplication app,
            Action<SitemapBuilder>? sitemapBuilder = null)
        {
            ArgumentNullException.ThrowIfNull(app);

            var options1 = app.Services.GetRequiredService<LibWebOptions>();

            //--- proxy
            app.UseAnsForwardedHeaders(options1);

            //--- localization
            app.UseRequestLocalization();

            //--- errors
            if (options1.UseDeveloperMode)
            {
                app.UseDeveloperExceptionPage();
                app.UseStatusCodePages();
            }
            else
            {
                var path1 = options1.Errors.RazorPageErrorsPath;
                app.UseExceptionHandler(path1);
                app.UseStatusCodePagesWithReExecute(path1, "?code={0}");
            }

            //--- Https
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

            var corsProfile1 = options1.Cors?.Profile;
            if (!string.IsNullOrWhiteSpace(corsProfile1))
            {
                var corsService1 = app.Services.GetRequiredService<ICorsService>();
                var corsPolicyProvider1 = app.Services.GetRequiredService<ICorsPolicyProvider>();
                staticFileOptions1.OnPrepareResponse = ctx =>
                {
                    var policy1 = corsPolicyProvider1
                        .GetPolicyAsync(ctx.Context, corsProfile1)
                        .GetAwaiter()
                        .GetResult();
                    if (policy1 is not null)
                    {
                        var corsResult1 = corsService1.EvaluatePolicy(ctx.Context, policy1);
                        corsService1.ApplyResult(corsResult1, ctx.Context.Response);
                    }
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

            //--- static assets
            app.MapStaticAssets();

            //--- sitemap profiler
            app.UseMiddleware<AnsSitemapProfilerMiddleware>();

            //--- mvc
            if (options1.Routes is not null)
                app.AddRoutes(options1.Routes);
            app.MapControllers();
            app.MapRazorPages();

            //--- system apis
            if (options1.Serilog.Enabled && options1.Serilog.MemoryBufferCapacity > 0
                && string.IsNullOrWhiteSpace(options1.SystemHelpers.ConsoleApiUrl))
                app.AnsApi_Console();

            if (options1.DynamicCompilation is { Enabled: true }
                && string.IsNullOrWhiteSpace(options1.SystemHelpers.CompileApiUrl))
                app.AnsApi_Compile();

            if (string.IsNullOrWhiteSpace(options1.SystemHelpers.SystemAccessApiUrl))
                app.AnsApi_SystemAccess();

            //--- sitemap initialization
            var sitemapBuilder1 = app.Services.GetRequiredService<SitemapBuilder>();
            sitemapBuilder1.CustomBuilder = sitemapBuilder;
            await sitemapBuilder1
                .InitializeAsync(app.Lifetime.ApplicationStarted)
                .ConfigureAwait(false);

            //--- nodes views initialization
            var nodesMapper1 = app.Services.GetRequiredService<NodesMapper>();
            await nodesMapper1
                .InitializeAsync(app.Lifetime.ApplicationStarted)
                .ConfigureAwait(false);

            SuppConsole.WriteColor(ConsoleColor.Yellow, "\nUse_AnsNet10WebAppAsync() — OK");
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

    }

}
