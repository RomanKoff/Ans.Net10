// rev 2026-11-28

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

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
        /// и, в случае совпадения с <see cref="AnsHttpException"/>, устанавливает ассоциированный HTTP статус-код.
        /// </summary>
        /// <param name="httpContext">Контекст текущего обрабатываемого HTTP-запроса <see cref="HttpContext"/>.</param>
        /// <param name="exception">Экземпляр возникшего необработанного исключения <see cref="Exception"/>.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции <see cref="CancellationToken"/>.</param>
        /// <returns>
        /// <see langword="true"/> для <see cref="AnsHttpException"/> (дальнейшая обработка через <c>UseStatusCodePagesWithReExecute</c>);
        /// <see langword="false"/> для остальных исключений (передача в <c>UseExceptionHandler</c>).
        /// </returns>
        public ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            ArgumentNullException.ThrowIfNull(exception);

            var requestId1 = Activity.Current?.Id ?? httpContext.TraceIdentifier;
            var path1 = httpContext.Request.Path.Value ?? "/";
            var referer1 = httpContext.Request.Headers.Referer.ToString();

            if (exception is AnsHttpException ansException1)
            {
                var targetStatusCode1 = (int)ansException1.StatusCode;
                httpContext.Response.StatusCode = targetStatusCode1;

                if (targetStatusCode1 >= 500)
                    _log.UnhandledServerException(
                        _logger, targetStatusCode1, requestId1, path1, referer1, ansException1);
                else
                    _log.HandledHttpException(
                        _logger, targetStatusCode1, requestId1, path1, referer1, ansException1.Message);

                return ValueTask.FromResult(true);
            }

            _log.UnhandledServerException(
                _logger, StatusCodes.Status500InternalServerError, requestId1, path1, referer1, exception);
            return ValueTask.FromResult(false);
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Critical,
                Message = "Server{StatusCode} [{RequestId}] {OriginalPath} {RefererUri}")]
            public static partial void UnhandledServerException(
                ILogger logger, int statusCode, string requestId, string originalPath, string refererUri, Exception exception);

            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "Http{StatusCode} [{RequestId}] {OriginalPath} {RefererUri} {Message}")]
            public static partial void HandledHttpException(
                ILogger logger, int statusCode, string requestId, string originalPath, string refererUri, string message);
        }

    }

}
