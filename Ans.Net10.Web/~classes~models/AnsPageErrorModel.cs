// rev 2026-12-03

using Ans.Net10.Common;
using Ans.Net10.Web.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Ans.Net10.Web
{

    /// <summary>
    /// Базовая модель страницы для отображения и анализа системных или HTTP ошибок приложения.
    /// </summary>
    /// <param name="current">Текущий оркестровый контекст обработки запроса.</param>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [IgnoreAntiforgeryToken]
    public partial class AnsPageErrorModel(
        CurrentContext current)
        : _AnsPageModel_Base(current)
    {

        /* properties */


        /// <summary>
        /// Получает или задает пойманное системное исключение.
        /// </summary>
        public Exception? Exception { get; set; }


        /// <summary>
        /// Получает или задает уникальный идентификатор текущего запроса для трассировки логов.
        /// </summary>
        public string RequestId { get; set; } = string.Empty;


        /// <summary>
        /// Получает или задает время возникновения ошибки (UTC).
        /// </summary>
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;


        /// <summary>
        /// Получает IP-адрес клиента, выполнившего запрос.
        /// </summary>
        public string ClientIp { get; private set; } = string.Empty;


        /// <summary>
        /// Получает перечень групп подсетей конфигурации, которым принадлежит IP-адрес клиента.
        /// </summary>
        public string? ClientSubnets { get; private set; }


        /// <summary>
        /// Получает или задает текстовое сообщение об ошибке для отображения пользователю.
        /// </summary>
        public string ExceptionMessage { get; set; } = string.Empty;


        /// <summary>
        /// Получает или задает оригинальный URL-путь, на котором произошел сбой до перенаправления.
        /// </summary>
        public string OriginalPath { get; set; } = string.Empty;


        /// <summary>
        /// Получает или задает адрес страницы (Referer), с которой пользователь перешел на текущий URL.
        /// </summary>
        public string RefererUri { get; set; } = string.Empty;


        /// <summary>
        /// Получает или задает результирующий HTTP статус-код ошибки.
        /// </summary>
        public int HttpCode { get; set; } = 500;


        /// <summary>
        /// Возвращает признак, разрешающий вывод детальной технической информации на экран
        /// (определяется исключительно правами системного доступа <see cref="AnsSystemAccessService"/>).
        /// </summary>
        public bool ShowInfo { get; private set; }


        /* readonly properties */


        /// <summary>
        /// Возвращает признак наличия идентификатора трассировки запроса.
        /// </summary>
        public bool HasRequestId
            => !string.IsNullOrEmpty(RequestId);


        /// <summary>
        /// Возвращает признак наличия текстового сообщения об ошибке.
        /// </summary>
        public bool HasExceptionMessage
            => !string.IsNullOrEmpty(ExceptionMessage);


        /// <summary>
        /// Возвращает признак наличия оригинального пути запроса.
        /// </summary>
        public bool HasOriginalPath
            => !string.IsNullOrEmpty(OriginalPath);


        /// <summary>
        /// Возвращает признак наличия информации о странице-источнике перехода (Referer).
        /// </summary>
        public bool HasRefererUri
            => !string.IsNullOrEmpty(RefererUri);


        /* virtuals */


        /// <summary>
        /// Асинхронно извлекает диагностические данные об ошибке из фич HTTP-контекста
        /// и определяет уровень детализации на основе прав системного доступа (<see cref="AnsSystemAccessService"/>).
        /// </summary>
        public virtual async Task InitAsync()
        {
            Current.Meta.RobotsOff();

            var accessService1 = HttpContext.RequestServices.GetService<AnsSystemAccessService>();
            ShowInfo = accessService1 is not null
                && await accessService1.HasAccessAsync().ConfigureAwait(false);

            ClientIp = accessService1?.ClientIp
                ?? HttpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown";
            ClientSubnets = accessService1?.ClientSubnets;

            TimestampUtc = DateTime.UtcNow;
            RequestId = Activity.Current?.TraceId.ToString() ?? HttpContext.TraceIdentifier;
            RefererUri = HttpContext.Request.Headers.Referer.ToString();

            // СЦЕНАРИЙ 1: Исключения (включая AnsHttpException), перехваченные app.UseExceptionHandler()
            var exceptionFeature1 = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            if (exceptionFeature1 is not null)
            {
                Exception = exceptionFeature1.Error;
                OriginalPath = exceptionFeature1.Path;

                if (exceptionFeature1.Error is AnsHttpException httpEx1)
                {
                    HttpCode = (int)httpEx1.StatusCode;
                    HttpContext.Response.StatusCode = HttpCode;
                    ExceptionMessage = _getStatusCodeMessage(HttpCode);
                }
                else
                {
                    HttpCode = StatusCodes.Status500InternalServerError;
                    HttpContext.Response.StatusCode = HttpCode;
                    ExceptionMessage = ShowInfo
                        ? exceptionFeature1.Error.GetExceptionMessage()
                        : Resources.Errors.Text_ServerError;
                }
                return;
            }

            // СЦЕНАРИЙ 2: Статус-коды (404, 403, 400), перехваченные app.UseStatusCodePagesWithReExecute()
            var statusCodeFeature1 = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
            if (statusCodeFeature1 is not null)
            {
                HttpCode = HttpContext.Response.StatusCode;
                OriginalPath = $"{statusCodeFeature1.OriginalPath}{statusCodeFeature1.OriginalQueryString}";

                if (HttpContext.Request.Query.TryGetValue("code", out var codeStr1)
                    && int.TryParse(codeStr1, out var parsedCode1))
                    HttpCode = parsedCode1;

                ExceptionMessage = _getStatusCodeMessage(HttpCode);

                if (HttpCode == StatusCodes.Status404NotFound)
                    _log.StatusCodeWarning(Current.Logger, HttpCode, OriginalPath, RefererUri, ExceptionMessage);
                else
                    _log.StatusCodeError(Current.Logger, HttpCode, OriginalPath, RefererUri, ExceptionMessage);

                return;
            }

            // СЦЕНАРИЙ 3: Прямой запрос на страницу ошибок без контекста сбоя
            HttpCode = StatusCodes.Status404NotFound;
            HttpContext.Response.StatusCode = HttpCode;
            ExceptionMessage = _getStatusCodeMessage(HttpCode);
        }


        /* privates */


        private static string _getStatusCodeMessage(
            int statusCode)
        {
            return statusCode switch
            {
                400 => Resources.Errors.Text_BadRequest,
                403 => Resources.Errors.Text_AccessIsDenied,
                404 => Resources.Errors.Text_PageNotFound,
                500 => Resources.Errors.Text_ServerError,
                _ => string.Format(Resources.Errors.Template_HttpError, statusCode)
            };
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Warning,
                Message = "Http{StatusCode} {OriginalPath} {RefererUri} {Message}")]
            public static partial void StatusCodeWarning(
                ILogger logger, int statusCode, string originalPath, string refererUri, string message);

            [LoggerMessage(
                Level = LogLevel.Error,
                Message = "Http{StatusCode} {OriginalPath} {RefererUri} {Message}")]
            public static partial void StatusCodeError(
                ILogger logger, int statusCode, string originalPath, string refererUri, string message);
        }

    }

}
