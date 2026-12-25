// rev 2026-12-02

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Ans.Net10.Web.Middlewares
{

    /// <summary>
    /// Инфраструктурный компонент конвейера (Middleware), обеспечивающий автоматический 
    /// перманентный редирект (HTTP 301) для приведения URL к каноническому виду:
    /// схлапывает дублирующиеся слэши, исключает закрывающие слэши, суффиксы /start и скрывает технический префикс /_main.
    /// </summary>
    public sealed partial class AnsUrlCanonicalizationMiddleware
    {

        private readonly RequestDelegate _next;
        private readonly LibWebOptions _options;
        private readonly ILogger<AnsUrlCanonicalizationMiddleware> _logger;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="AnsUrlCanonicalizationMiddleware"/>.
        /// </summary>
        /// <param name="next">Делегат, представляющий следующую функцию обработки в конвейере HTTP.</param>
        /// <param name="options">Параметры конфигурации библиотеки <c>Ans.Net10.Web</c>.</param>
        /// <param name="logger">Служба ведения системных логов.</param>
        public AnsUrlCanonicalizationMiddleware(
            RequestDelegate next,
            LibWebOptions options,
            ILogger<AnsUrlCanonicalizationMiddleware> logger)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }


        /* methods */


        /// <summary>
        /// Перехватывает контекст HTTP-запроса и выполняет валидацию каноничности структуры URL.
        /// </summary>
        /// <param name="context">Контекст текущего обрабатываемого HTTP-запроса.</param>
        /// <returns>Поток-задача асинхронного выполнения операции конвейера.</returns>
        public async Task InvokeAsync(
            HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var method1 = context.Request.Method;
            if (!HttpMethods.IsGet(method1) && !HttpMethods.IsHead(method1))
            {
                await _next(context).ConfigureAwait(false);
                return;
            }

            var originalPath1 = context.Request.Path.Value ?? string.Empty;
            if (string.IsNullOrEmpty(originalPath1)
                || _isExcludedPath(originalPath1)
                || _hasFileExtensionInLastSegment(originalPath1))
            {
                await _next(context).ConfigureAwait(false);
                return;
            }

            var normalizedPath1 = _collapseSlashes(originalPath1);
            var pathBase1 = _collapseSlashes(context.Request.PathBase.Value ?? string.Empty);
            if (pathBase1.Length > 1 && pathBase1[^1] == '/')
                pathBase1 = pathBase1[..^1];
            else if (pathBase1 == "/")
                pathBase1 = string.Empty;

            var span1 = normalizedPath1.AsSpan();
            bool changed1;

            do
            {
                changed1 = false;

                // 1. Удаление закрывающего слэша (кроме истинного корня сайта)
                bool isTrueRoot1 = pathBase1.Length == 0 && span1.Length == 1 && span1[0] == '/';
                if (!isTrueRoot1 && span1.Length > 0 && span1[^1] == '/')
                {
                    span1 = span1[..^1];
                    changed1 = true;
                }

                // 2. Удаление технического суффикса "/start"
                if (span1.EndsWith("/start", StringComparison.OrdinalIgnoreCase))
                {
                    span1 = span1[..^6];
                    changed1 = true;
                }

                // 3. Удаление технического префикса "/_main"
                if (span1.StartsWith("/_main", StringComparison.OrdinalIgnoreCase))
                {
                    if (span1.Length == 6)
                    {
                        span1 = pathBase1.Length == 0 ? "/".AsSpan() : [];
                        changed1 = true;
                    }
                    else if (span1[6] == '/')
                    {
                        span1 = span1[6..];
                        changed1 = true;
                    }
                }

                if (span1.IsEmpty && pathBase1.Length == 0)
                {
                    span1 = "/".AsSpan();
                    changed1 = true;
                }

            } while (changed1);

            var finalPath1 = span1.ToString();
            if (pathBase1.Length > 0 && finalPath1.Length == 0)
                finalPath1 = "/";

            var query1 = context.Request.QueryString;
            var currentDisplayUrl1 = $"{context.Request.PathBase.Value}{originalPath1}{query1.Value}";
            var targetDisplayUrl1 = $"{pathBase1}{finalPath1}{query1.Value}";

            if (targetDisplayUrl1.Equals(currentDisplayUrl1, StringComparison.OrdinalIgnoreCase)
                || !_isSafeLocalRedirect(targetDisplayUrl1))
            {
                await _next(context).ConfigureAwait(false);
                return;
            }

            var encodedPathBase1 = pathBase1.Length > 0
                ? new PathString(pathBase1).ToUriComponent()
                : string.Empty;
            var encodedFinalPath1 = finalPath1.Length > 0
                ? new PathString(finalPath1).ToUriComponent()
                : string.Empty;
            var locationHeader1 = $"{encodedPathBase1}{encodedFinalPath1}{query1.ToUriComponent()}";

            _log.RedirectToCanonicalUrl(_logger, currentDisplayUrl1, targetDisplayUrl1);
            context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
            context.Response.Headers.Location = locationHeader1;
        }


        /* privates */


        private bool _isExcludedPath(
            string path)
        {
            if (_startsWithSegment(path, "/api"))
                return true;

            var sys1 = _options.SystemHelpers;
            return _startsWithSegment(path, sys1.ConsoleApiUrl)
                || _startsWithSegment(path, sys1.CompileApiUrl)
                || _startsWithSegment(path, sys1.SystemAccessApiUrl);
        }


        private static bool _startsWithSegment(
            string path,
            string? prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix))
                return false;

            var clean1 = prefix.TrimEnd('/');
            if (clean1.Length == 0)
                return false;

            return path.StartsWith(clean1, StringComparison.OrdinalIgnoreCase)
                && (path.Length == clean1.Length || path[clean1.Length] == '/' || path[clean1.Length] == '\\');
        }


        private static bool _hasFileExtensionInLastSegment(
            string path)
        {
            var trimmed1 = path.AsSpan().TrimEnd(['/', '\\']);
            if (trimmed1.IsEmpty)
                return false;

            var lastSlash1 = trimmed1.LastIndexOfAny(['/', '\\']);
            var lastSegment1 = lastSlash1 >= 0 ? trimmed1[(lastSlash1 + 1)..] : trimmed1;
            return Path.HasExtension(lastSegment1);
        }


        private static string _collapseSlashes(
            string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            bool needsNormalization1 = false;
            for (int i = 0; i < input.Length; i++)
            {
                char c1 = input[i];
                if (c1 == '\\' || (c1 == '/' && i + 1 < input.Length && (input[i + 1] == '/' || input[i + 1] == '\\')))
                {
                    needsNormalization1 = true;
                    break;
                }
            }

            if (!needsNormalization1)
                return input;

            return string.Create(input.Length, input, static (dest, src) =>
            {
                int writeIdx1 = 0;
                bool prevSlash1 = false;
                for (int i = 0; i < src.Length; i++)
                {
                    char c1 = src[i] == '\\' ? '/' : src[i];
                    if (c1 == '/')
                    {
                        if (prevSlash1)
                            continue;
                        prevSlash1 = true;
                    }
                    else
                    {
                        prevSlash1 = false;
                    }
                    dest[writeIdx1++] = c1;
                }
                if (writeIdx1 < dest.Length)
                    dest[writeIdx1..].Clear();
            }).TrimEnd('\0');
        }


        private static bool _isSafeLocalRedirect(
            string targetUrl)
        {
            if (string.IsNullOrEmpty(targetUrl) || targetUrl[0] != '/')
                return false;

            if (targetUrl.Length > 1 && (targetUrl[1] == '/' || targetUrl[1] == '\\'))
                return false;

            var queryIdx1 = targetUrl.IndexOf('?');
            var pathPart1 = queryIdx1 >= 0 ? targetUrl.AsSpan(0, queryIdx1) : targetUrl.AsSpan();
            return !pathPart1.ContainsAny(['\r', '\n', '\\']);
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Information,
                Message = "[AnsUrlCanonicalizationMiddleware] Redirecting non-canonical URL (HTTP 301): {OldPath} -> {NewPath}")]
            public static partial void RedirectToCanonicalUrl(
                ILogger logger, string oldPath, string newPath);
        }

    }

}
