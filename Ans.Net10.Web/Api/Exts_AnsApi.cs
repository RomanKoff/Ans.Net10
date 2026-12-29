// rev 2026-12-29

using Ans.Net10.Common;
using Ans.Net10.Web.Compilation;
using Ans.Net10.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog.Events;
using System.Diagnostics;

namespace Ans.Net10.Web.Api
{

    /// <summary>
    /// Методы расширения для подключения диагностических и административных API-обработчиков библиотеки в конечном приложении.
    /// </summary>
    public static partial class Exts_AnsApi
    {

        private static readonly SemaphoreSlim _keyGenSemaphore = new(2, 2);


        /* consts */


        /// <summary>
        /// Базовый префикс маршрутов по умолчанию для внутренних системных API библиотеки (<c>"/api-ans"</c>).
        /// </summary>
        public const string DEFAULT_ENDPOINT_PATTERN = "/api-ans";


        /// <summary>
        /// Префикс маршрута по умолчанию для API системной веб-консоли (<c>"/api-ans/console"</c>).
        /// </summary>
        public const string DEFAULT_CONSOLE_ENDPOINT_PATTERN = $"{DEFAULT_ENDPOINT_PATTERN}/console";


        /// <summary>
        /// Префикс маршрута по умолчанию для API динамической компиляции Razor-представлений (<c>"/api-ans/compile"</c>).
        /// </summary>
        public const string DEFAULT_COMPILE_ENDPOINT_PATTERN = $"{DEFAULT_ENDPOINT_PATTERN}/compile";


        /// <summary>
        /// Префикс маршрута по умолчанию для API управления системным доступом (<c>"/api-ans/access"</c>).
        /// </summary>
        public const string DEFAULT_ACCESS_ENDPOINT_PATTERN = $"{DEFAULT_ENDPOINT_PATTERN}/access";


        /* methods */


        /// <summary>
        /// Регистрирует конечные точки получения новых записей журнала (<c>/updates</c>) и очистки буфера (<c>/clear</c>),
        /// защищенные фильтром <see cref="AnsSystemAccessEndpointFilter"/>.
        /// </summary>
        /// <param name="endpoints">Построитель маршрутов приложения.</param>
        /// <param name="pattern">Базовый префикс маршрута API консоли (по умолчанию <see cref="DEFAULT_CONSOLE_ENDPOINT_PATTERN"/>).</param>
        /// <returns>Группа маршрутов <see cref="RouteGroupBuilder"/> для дополнительной настройки.</returns>
        public static RouteGroupBuilder AnsApi_Console(
            this IEndpointRouteBuilder endpoints,
            string pattern = DEFAULT_CONSOLE_ENDPOINT_PATTERN)
        {
            var normalized1 = _normalizePattern(pattern, DEFAULT_CONSOLE_ENDPOINT_PATTERN);
            var options1 = endpoints.ServiceProvider.GetService<LibWebOptions>();
            if (options1 is not null)
            {
                options1.SystemHelpers.ConsoleApiUrl = normalized1;
                if (!options1.Serilog.ExcludePaths.Contains(normalized1, StringComparer.OrdinalIgnoreCase))
                    options1.Serilog.ExcludePaths = [.. options1.Serilog.ExcludePaths, normalized1];
            }

            var group1 = endpoints
                .MapGroup(normalized1)
                .WithOrder(-100)
                .ExcludeFromDescription()
                .AddEndpointFilter<AnsSystemAccessEndpointFilter>();

            group1.MapGet("/updates", (
                AnsMemoryLogStore? logStore,
                long afterId = 0,
                LogEventLevel? minLevel = null) =>
            {
                if (logStore is null)
                    return Results.Ok(Array.Empty<AnsLogEntry>());
                return Results.Ok(logStore.GetEntries(afterId, minLevel));
            });

            group1.MapPost("/clear", async (
                HttpContext ctx,
                IAntiforgery antiforgery,
                AnsMemoryLogStore? logStore) =>
            {
                if (await _validateAntiforgeryAsync(ctx, antiforgery).ConfigureAwait(false) is { } errorResult1)
                    return errorResult1;

                logStore?.Clear();
                return Results.Ok(new { ok = true });
            });

            return group1;
        }


        /// <summary>
        /// Регистрирует конечные точки диагностики и пакетной компиляции Razor-представлений (<c>/batch</c>, <c>/reset</c>),
        /// защищенные фильтром <see cref="AnsSystemAccessEndpointFilter"/>.
        /// </summary>
        /// <param name="endpoints">Построитель маршрутов приложения.</param>
        /// <param name="pattern">Базовый префикс маршрута API компиляции (по умолчанию <see cref="DEFAULT_COMPILE_ENDPOINT_PATTERN"/>).</param>
        /// <returns>Группа маршрутов <see cref="RouteGroupBuilder"/> для дополнительной настройки.</returns>
        public static RouteGroupBuilder AnsApi_Compile(
            this IEndpointRouteBuilder endpoints,
            string pattern = DEFAULT_COMPILE_ENDPOINT_PATTERN)
        {
            var normalized1 = _normalizePattern(pattern, DEFAULT_COMPILE_ENDPOINT_PATTERN);
            var options1 = endpoints.ServiceProvider.GetService<LibWebOptions>();
            options1?.SystemHelpers.CompileApiUrl = normalized1;

            var group1 = endpoints
                .MapGroup(normalized1)
                .WithOrder(-100)
                .ExcludeFromDescription()
                .AddEndpointFilter<AnsSystemAccessEndpointFilter>();

            group1.MapPost("/reset", async (
                HttpContext ctx,
                IAntiforgery antiforgery,
                AnsRazorViewCompiler? viewCompiler) =>
            {
                if (await _validateAntiforgeryAsync(ctx, antiforgery).ConfigureAwait(false) is { } errorResult1)
                    return errorResult1;

                if (viewCompiler is null)
                    return Results.BadRequest(new { message = Resources.SystemHelpers.Error_DynamicCompilationDisabled });

                viewCompiler.ResetCache();
                return Results.Ok(new { ok = true });
            });

            group1.MapPost("/batch", async (
                HttpContext ctx,
                IAntiforgery antiforgery,
                AnsRazorViewCompiler? viewCompiler,
                CancellationToken ct) =>
            {
                if (await _validateAntiforgeryAsync(ctx, antiforgery).ConfigureAwait(false) is { } errorResult1)
                    return errorResult1;

                if (viewCompiler is null)
                    return Results.BadRequest(new { message = Resources.SystemHelpers.Error_DynamicCompilationDisabled });

                var sw1 = Stopwatch.StartNew();
                var paths1 = viewCompiler.CollectApplicationViewPaths();
                var (succeeded1, failed1, errors1) = await viewCompiler
                    .CompileBatchAsync(paths1, ct)
                    .ConfigureAwait(false);

                sw1.Stop();
                return Results.Ok(new AnsBatchViewsCompileResult(
                    paths1.Count,
                    succeeded1,
                    failed1,
                    sw1.ElapsedMilliseconds,
                    viewCompiler.DeltaCompiledCount,
                    errors1));
            });

            return group1;
        }


        /// <summary>
        /// Регистрирует конечные точки входа (<c>/login</c>) и выхода (<c>/logout</c>) 
        /// по персональному ключу системного доступа.
        /// </summary>
        /// <param name="endpoints">Построитель маршрутов приложения.</param>
        /// <param name="pattern">Базовый префикс маршрута API доступа (по умолчанию <see cref="DEFAULT_ACCESS_ENDPOINT_PATTERN"/>).</param>
        /// <returns>Группа маршрутов <see cref="RouteGroupBuilder"/> для дополнительной настройки.</returns>
        public static RouteGroupBuilder AnsApi_SystemAccess(
            this IEndpointRouteBuilder endpoints,
            string pattern = DEFAULT_ACCESS_ENDPOINT_PATTERN)
        {
            var normalized1 = _normalizePattern(pattern, DEFAULT_ACCESS_ENDPOINT_PATTERN);
            var options1 = endpoints.ServiceProvider.GetService<LibWebOptions>();
            options1?.SystemHelpers.SystemAccessApiUrl = normalized1;

            var group1 = endpoints
                .MapGroup(normalized1)
                .ExcludeFromDescription()
                .WithOrder(-100);

            group1.MapPost("/login", async (
                HttpContext ctx,
                IAntiforgery antiforgery,
                AnsSystemAccessService accessService,
                [FromBody] AnsSystemAccessLoginRequest request,
                CancellationToken ct) =>
            {
                if (!accessService.HasAccessList)
                    return Results.NotFound();

                if (await _validateAntiforgeryAsync(ctx, antiforgery).ConfigureAwait(false) is { } errorResult1)
                    return errorResult1;

                var result1 = await accessService
                    .TryLoginAsync(request.Username, request.Key, ct)
                    .ConfigureAwait(false);

                return result1 switch
                {
                    SystemAccessLoginResult.Success => Results.Ok(new { ok = true }),
                    SystemAccessLoginResult.TooManyAttempts => Results.StatusCode(StatusCodes.Status429TooManyRequests),
                    _ => Results.Unauthorized()
                };
            });

            group1.MapPost("/logout", async (
                HttpContext ctx,
                IAntiforgery antiforgery,
                AnsSystemAccessService accessService) =>
            {
                if (await _validateAntiforgeryAsync(ctx, antiforgery).ConfigureAwait(false) is { } errorResult1)
                    return errorResult1;

                accessService.Logout();
                return Results.Ok(new { ok = true });
            });

            group1.MapPost("/restart", async (
                HttpContext ctx,
                IAntiforgery antiforgery,
                IHostApplicationLifetime lifetime) =>
            {
                if (await _validateAntiforgeryAsync(ctx, antiforgery).ConfigureAwait(false) is { } errorResult1)
                    return errorResult1;

                _ = Task.Run(async () =>
                {
                    await Task.Delay(300).ConfigureAwait(false);
                    lifetime.StopApplication();
                });

                return Results.Ok(new { ok = true });
            })
                .AddEndpointFilter<AnsSystemAccessEndpointFilter>();

            group1.MapPost("/keygen", async (
                HttpContext ctx,
                IAntiforgery antiforgery,
                IMemoryCache cache,
                [FromBody] AnsSystemKeyGenRequest request,
                CancellationToken ct) =>
            {
                if (await _validateAntiforgeryAsync(ctx, antiforgery).ConfigureAwait(false) is { } errorResult1)
                    return errorResult1;

                var maxPerWindow1 = options1?.SystemHelpers.KeyGenMaxPerWindow ?? 3;
                var windowMinutes1 = options1?.SystemHelpers.KeyGenWindowMinutes ?? 10;

                var ip1 = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                var cacheKey1 = $"ans_sys_keygen:{ip1}";
                if (SuppRateLimit.GetCount(cache, cacheKey1) >= maxPerWindow1)
                    return Results.StatusCode(StatusCodes.Status429TooManyRequests);

                if (!await _keyGenSemaphore.WaitAsync(300, ct).ConfigureAwait(false))
                    return Results.StatusCode(StatusCodes.Status429TooManyRequests);

                try
                {
                    if (SuppRateLimit.IsExceededAndIncrement(
                        cache,
                        cacheKey1,
                        maxPerWindow1,
                        TimeSpan.FromMinutes(windowMinutes1)))
                        return Results.StatusCode(StatusCodes.Status429TooManyRequests);

                    await Task.Delay(250, ct).ConfigureAwait(false);

                    var username1 = string.IsNullOrWhiteSpace(request.Username)
                        ? "admin"
                        : request.Username.Trim();
                    var plainKey1 = string.IsNullOrWhiteSpace(request.CustomKey)
                        ? SuppSystemAccess.GenerateKey(24)
                        : request.CustomKey.Trim();

                    var hash1 = SuppSystemAccess.HashKey(plainKey1);
                    var jsonSnippet1 = $"{System.Text.Json.JsonSerializer.Serialize(username1)}: {System.Text.Json.JsonSerializer.Serialize(hash1)}";

                    return Results.Ok(new
                    {
                        plainKey = plainKey1,
                        jsonSnippet = jsonSnippet1
                    });
                }
                finally
                {
                    _keyGenSemaphore.Release();
                }
            });

            return group1;
        }


        /* privates */


        private static string _normalizePattern(
            string? pattern,
            string defaultPattern)
        {
            return string.IsNullOrWhiteSpace(pattern)
                ? defaultPattern
                : $"/{pattern.Trim().Trim('/')}";
        }


        private static async ValueTask<IResult?> _validateAntiforgeryAsync(
            HttpContext ctx,
            IAntiforgery antiforgery)
        {
            try
            {
                await antiforgery.ValidateRequestAsync(ctx).ConfigureAwait(false);
                return null;
            }
            catch (AntiforgeryValidationException)
            {
                return Results.BadRequest(new { message = Resources.SystemHelpers.Access_ErrorInvalidToken });
            }
        }

    }



    /// <summary>
    /// Представляет сводный результат пакетной проверки и прогрева компиляции всех Razor-представлений сайта.
    /// </summary>
    /// <param name="TotalViewsCount">Общее количество проверенных <c>.cshtml</c>-файлов.</param>
    /// <param name="SucceededCount">Количество успешно скомпилированных представлений.</param>
    /// <param name="FailedCount">Количество представлений, в которых обнаружены ошибки компиляции.</param>
    /// <param name="ElapsedMilliseconds">Общее время выполнения пакетной компиляции в миллисекундах.</param>
    /// <param name="DeltaCompiledCount">Актуальное количество точечных компиляций, накопленных с момента последней пакетной сборки.</param>
    /// <param name="Errors">Сводный список всех ошибок компиляции по всем проблемным файлам.</param>
    public sealed record AnsBatchViewsCompileResult(
        int TotalViewsCount,
        int SucceededCount,
        int FailedCount,
        long ElapsedMilliseconds,
        int DeltaCompiledCount,
        IReadOnlyList<AnsCompilationError> Errors);



    /// <summary>
    /// Представляет данные запроса на аутентификацию по персональному ключу системного доступа.
    /// </summary>
    /// <param name="Username">Имя пользователя из списка доступа.</param>
    /// <param name="Key">Персональный ключ доступа.</param>
    public sealed record AnsSystemAccessLoginRequest(
        string? Username,
        string? Key);



    /// <summary>
    /// Представляет данные запроса на генерацию персонального ключа доступа и его PBKDF2-хэша.
    /// </summary>
    /// <param name="Username">Имя пользователя для формирования JSON-фрагмента.</param>
    /// <param name="CustomKey">Опциональный пользовательский ключ доступа (если не задан, генерируется автоматически).</param>
    public sealed record AnsSystemKeyGenRequest(
        string? Username,
        string? CustomKey);

}
