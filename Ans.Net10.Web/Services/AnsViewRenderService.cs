// rev 2026-12-24

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;

namespace Ans.Net10.Web.Services
{

    /// <summary>
    /// Интерфейс сервиса для изолированного рендеринга представлений (Views) 
    /// и частичных представлений (Partials) движка Razor напрямую в строковые буферы.
    /// </summary>
    public interface IViewRenderService
    {
        /// <summary>
        /// Создает и возвращает контекст действия MVC на базе активного HTTP-запроса
        /// или автономного контекста при вызове из фоновой службы.
        /// </summary>
        ActionContext GetActionContext();

        /// <summary>
        /// Ищет полное представление Razor в указанном контексте действия.
        /// </summary>
        ViewEngineResult GetViewEngineResult(ActionContext actionContext, string viewName);

        /// <summary>
        /// Ищет полное представление Razor, используя контекст действия по умолчанию.
        /// </summary>
        ViewEngineResult GetViewEngineResult(string viewName);

        /// <summary>
        /// Ищет частичное представление Razor (Partial View) по его имени.
        /// </summary>
        ViewEngineResult GetPartialEngineResult(string viewName);

        /// <summary>
        /// Асинхронно компилирует и рендерит полное представление Razor в строку с передачей модели данных.
        /// </summary>
        ValueTask<string> RenderViewToStringAsync(
            string viewName,
            object? model,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Асинхронно компилирует и рендерит частичное представление Razor в строку с передачей модели данных.
        /// </summary>
        ValueTask<string> RenderPartialToStringAsync(
            string viewName,
            object? model,
            CancellationToken cancellationToken = default);
    }



    /// <summary>
    /// Реализация сервиса компиляции и рендеринга Razor-шаблонов в текстовые строки.
    /// </summary>
    /// <remarks>
    /// При вызове внутри HTTP-запроса автоматически использует активный <see cref="HttpContext"/> и его данные маршрутизации <see cref="RouteData"/>,
    /// обеспечивая корректную работу генерации URL, тег-хелперов и <see cref="CurrentContext"/>.
    /// При вызове вне HTTP-запроса (например, из фоновой службы) создает изолированный <see cref="DefaultHttpContext"/>.
    /// </remarks>
    public class AnsViewRenderService(
        IRazorViewEngine razorViewEngine,
        ITempDataProvider tempDataProvider,
        IServiceProvider serviceProvider,
        IHttpContextAccessor? httpContextAccessor = null)
        : IViewRenderService
    {

        /* functions */


        /// <inheritdoc />
        public ActionContext GetActionContext()
        {
            var activeHttpContext1 = httpContextAccessor?.HttpContext;
            if (activeHttpContext1 is not null)
            {
                var routeData1 = activeHttpContext1.GetRouteData() ?? new RouteData();
                return new ActionContext(
                    activeHttpContext1,
                    routeData1,
                    new ActionDescriptor());
            }

            return new ActionContext(
                new DefaultHttpContext { RequestServices = serviceProvider },
                new RouteData(),
                new ActionDescriptor());
        }


        /// <inheritdoc />
        public ViewEngineResult GetViewEngineResult(
            ActionContext actionContext,
            string viewName)
        {
            ArgumentNullException.ThrowIfNull(actionContext);
            ArgumentException.ThrowIfNullOrEmpty(viewName);
            return razorViewEngine.FindView(actionContext, viewName, isMainPage: false);
        }


        /// <inheritdoc />
        public ViewEngineResult GetViewEngineResult(
            string viewName)
        {
            return GetViewEngineResult(GetActionContext(), viewName);
        }


        /// <inheritdoc />
        public ViewEngineResult GetPartialEngineResult(
            string viewName)
        {
            ArgumentException.ThrowIfNullOrEmpty(viewName);
            return razorViewEngine.GetView(executingFilePath: viewName, viewPath: viewName, isMainPage: false);
        }


        /// <inheritdoc />
        public async ValueTask<string> RenderViewToStringAsync(
            string viewName,
            object? model,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(viewName);
            cancellationToken.ThrowIfCancellationRequested();

            var actionContext1 = GetActionContext();
            var result1 = GetViewEngineResult(actionContext1, viewName);
            if (result1.View is null)
                throw new InvalidOperationException(
                    $"[Ans.Net10.Web] \"{viewName}\" does not match any available Razor view.");

            return await _executeRenderAsync(actionContext1, result1.View, model, cancellationToken)
                .ConfigureAwait(false);
        }


        /// <inheritdoc />
        public async ValueTask<string> RenderPartialToStringAsync(
            string viewName,
            object? model,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(viewName);
            cancellationToken.ThrowIfCancellationRequested();

            var actionContext1 = GetActionContext();
            var result1 = GetPartialEngineResult(viewName);
            if (result1.View is null)
                throw new InvalidOperationException(
                    $"[Ans.Net10.Web] \"{viewName}\" does not match any available Razor partial view.");

            return await _executeRenderAsync(actionContext1, result1.View, model, cancellationToken)
                .ConfigureAwait(false);
        }


        /* privates */


        private async ValueTask<string> _executeRenderAsync(
            ActionContext actionContext,
            IView view,
            object? model,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var viewData1 = new ViewDataDictionary(
                new EmptyModelMetadataProvider(),
                new ModelStateDictionary())
            {
                Model = model
            };
            await using var writer1 = new StringWriter();
            var viewContext1 = new ViewContext(
                actionContext,
                view,
                viewData1,
                new TempDataDictionary(actionContext.HttpContext, tempDataProvider),
                writer1,
                new HtmlHelperOptions());
            await view.RenderAsync(viewContext1).ConfigureAwait(false);
            return writer1.ToString();
        }

    }

}
