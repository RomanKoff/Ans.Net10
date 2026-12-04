// rev 2026-12-03

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Ans.Net10.Web.Services
{

    /// <summary>
    /// Компонент конвейера обработки ошибок (Exception Handler) экосистемы Ans, реализующий 
    /// стандартный интерфейс .NET 10 <see cref="IExceptionHandler"/> для перехвата специализированных 
    /// исключений <see cref="AnsHttpException"/> и структурированного логирования сбоев.
    /// </summary>
    public sealed partial class AnsExceptionHandler
        : IExceptionHandler
    {

        private readonly ILogger<AnsExceptionHandler> _logger;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="AnsExceptionHandler"/>.
        /// </summary>
        /// <param name="logger">Экземпляр логгера для фиксации сбоев приложения.</param>
        public AnsExceptionHandler(
            ILogger<AnsExceptionHandler> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }


        /* functions */


        /// <summary>
        /// Асинхронно перехватывает возникшее в конвейере исключение, фиксирует его в журнале
        /// и передает управление стандартному обработчику ошибок <c>UseExceptionHandler</c>.
        /// </summary>
        /// <param name="httpContext">Контекст текущего обрабатываемого HTTP-запроса <see cref="HttpContext"/>.</param>
        /// <param name="exception">Экземпляр возникшего необработанного исключения <see cref="Exception"/>.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции <see cref="CancellationToken"/>.</param>
        /// <returns>
        /// Всегда возвращает <see langword="false"/>, чтобы <c>UseExceptionHandler</c> выполнил рендеринг страницы ошибки
        /// со статус-кодом, определенным через <see cref="ExceptionHandlerOptions.StatusCodeSelector"/>.
        /// </returns>
        public ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            ArgumentNullException.ThrowIfNull(exception);

            var pathFeature1 = httpContext.Features.Get<IExceptionHandlerPathFeature>();
            var path1 = pathFeature1 is not null
                ? $"{pathFeature1.Path}{httpContext.Request.QueryString}"
                : $"{httpContext.Request.Path}{httpContext.Request.QueryString}";
            var referer1 = httpContext.Request.Headers.Referer.ToString();

            if (exception is AnsHttpException ansException1)
            {
                var targetStatusCode1 = (int)ansException1.StatusCode;
                httpContext.Response.StatusCode = targetStatusCode1;

                if (targetStatusCode1 >= 500)
                    _log.UnhandledServerException(
                        _logger, targetStatusCode1, path1, referer1, ansException1.Message);
                else
                    _log.HandledHttpException(
                        _logger, targetStatusCode1, path1, referer1, ansException1.Message);

                return ValueTask.FromResult(false);
            }

            _log.UnhandledServerException(
                _logger, StatusCodes.Status500InternalServerError, path1, referer1, exception.Message);
            return ValueTask.FromResult(false);
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Error,
                Message = "Server{StatusCode} {OriginalPath} {RefererUri} {Message}")]
            public static partial void UnhandledServerException(
                ILogger logger, int statusCode, string originalPath, string refererUri, string message);

            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "Http{StatusCode} {OriginalPath} {RefererUri} {Message}")]
            public static partial void HandledHttpException(
                ILogger logger, int statusCode, string originalPath, string refererUri, string message);
        }

    }

}
