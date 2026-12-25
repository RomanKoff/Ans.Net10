using Ans.Net10.Web;
using Ans.Net10.Web.Middlewares;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using System.Net;

namespace Ans.Net10._Tests.Web
{

    public class LocalizationAndErrorsTests
    {

        [Fact]
        public async Task LocalizationMiddleware_ResolvesCulture_ByPriority_QueryOverCookieOverDefault()
        {
            var prevCulture1 = CultureInfo.CurrentCulture;
            var prevUiCulture1 = CultureInfo.CurrentUICulture;

            try
            {
                string? observedCulture1 = null;
                var options1 = new LibWebOptions { DefaultCulture = "ru" };
                var middleware1 = new AnsLocalizationMiddleware(
                    next: _ =>
                    {
                        observedCulture1 = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
                        return Task.CompletedTask;
                    },
                    options: options1,
                    supportedCultures: ["ru", "en", "de"]);

                // 1. Query (?lang=en) побеждает Cookie (de) и Default (ru)
                var ctxQuery1 = new DefaultHttpContext();
                ctxQuery1.Request.QueryString = new QueryString("?lang=en");
                ctxQuery1.Request.Headers.Cookie = $"{AnsLocalizationMiddleware.CULTURE_COOKIE_KEY}=de";

                await middleware1.InvokeAsync(ctxQuery1);
                Assert.Equal("en", observedCulture1);

                // 2. Cookie (de) побеждает Default (ru), если Query отсутствует
                var ctxCookie1 = new DefaultHttpContext();
                ctxCookie1.Request.Headers.Cookie = $"{AnsLocalizationMiddleware.CULTURE_COOKIE_KEY}=de";

                await middleware1.InvokeAsync(ctxCookie1);
                Assert.Equal("de", observedCulture1);

                // 3. Неразрешённый язык (?lang=fr) игнорируется и откатывается к Default (ru)
                var ctxFallback1 = new DefaultHttpContext();
                ctxFallback1.Request.QueryString = new QueryString("?lang=fr");

                await middleware1.InvokeAsync(ctxFallback1);
                Assert.Equal("ru", observedCulture1);
            }
            finally
            {
                CultureInfo.CurrentCulture = prevCulture1;
                CultureInfo.CurrentUICulture = prevUiCulture1;
            }
        }


        [Fact]
        public void StronglyTypedResources_ReturnNonEmptyStrings_AndValidTemplates()
        {
            Assert.False(string.IsNullOrWhiteSpace(Net10.Web.Resources.Common.Html_ViewTrue));
            Assert.False(string.IsNullOrWhiteSpace(Net10.Web.Resources.Common.Html_ViewFalse));

            Assert.False(string.IsNullOrWhiteSpace(Net10.Web.Resources.Errors.Text_PageNotFound));
            Assert.False(string.IsNullOrWhiteSpace(Net10.Web.Resources.Errors.Text_ServerError));
            Assert.Contains("418", string.Format(Net10.Web.Resources.Errors.Template_HttpError, 418));

            Assert.False(string.IsNullOrWhiteSpace(Net10.Web.Resources.SystemHelpers.Access_Title));
            Assert.False(string.IsNullOrWhiteSpace(Net10.Web.Resources.SystemHelpers.Console_Title));
        }


        [Fact]
        public async Task PageErrorModel_HandlesExceptionFeature_AndAnsHttpException()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(path: "/error");
            current1.HttpContext.RequestServices = new ServiceCollection().BuildServiceProvider();
            current1.HttpContext.Request.Headers.Referer = "https://example.org";
            current1.HttpContext.Features.Set<IExceptionHandlerPathFeature>(
                new TestExceptionHandlerPathFeature(
                    new AnsHttpException(HttpStatusCode.Forbidden, "Forbidden resource"),
                    "/secret/admin"));

            var model1 = new AnsPageErrorModel(current1)
            {
                PageContext = new PageContext { HttpContext = current1.HttpContext }
            };

            await model1.InitAsync();

            Assert.Equal(403, model1.HttpCode);
            Assert.Equal(403, current1.HttpContext.Response.StatusCode);
            Assert.Equal("/secret/admin", model1.OriginalPath);
            Assert.Equal("https://example.org", model1.RefererUri);
            Assert.Equal(Net10.Web.Resources.Errors.Text_AccessIsDenied, model1.ExceptionMessage);
            Assert.False(model1.ShowInfo);
        }


        [Fact]
        public async Task PageErrorModel_HandlesStatusCodeReExecuteFeature_WithCodeQueryOverride()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(path: "/error", queryString: "?code=400");
            current1.HttpContext.RequestServices = new ServiceCollection().BuildServiceProvider();
            current1.HttpContext.Features.Set<IStatusCodeReExecuteFeature>(
                new TestStatusCodeReExecuteFeature
                {
                    OriginalPath = "/api/submit",
                    OriginalQueryString = "?id=10"
                });

            var model1 = new AnsPageErrorModel(current1)
            {
                PageContext = new PageContext { HttpContext = current1.HttpContext }
            };

            await model1.InitAsync();

            Assert.Equal(400, model1.HttpCode);
            Assert.Equal("/api/submit?id=10", model1.OriginalPath);
            Assert.Equal(Net10.Web.Resources.Errors.Text_BadRequest, model1.ExceptionMessage);
            Assert.True(model1.HasOriginalPath);
            Assert.True(model1.HasExceptionMessage);
        }


        [Fact]
        public async Task PageErrorModel_DefaultsTo404_WhenInvokedDirectlyWithoutFeatures()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(path: "/error");
            current1.HttpContext.RequestServices = new ServiceCollection().BuildServiceProvider();

            var model1 = new AnsPageErrorModel(current1)
            {
                PageContext = new PageContext { HttpContext = current1.HttpContext }
            };

            await model1.InitAsync();

            Assert.Equal(404, model1.HttpCode);
            Assert.Equal(404, current1.HttpContext.Response.StatusCode);
            Assert.Equal(Net10.Web.Resources.Errors.Text_PageNotFound, model1.ExceptionMessage);
        }


        [Fact]
        public void ApiResultModel_InitializesProperties_AndValidatesNull()
        {
            Assert.Throws<ArgumentNullException>(() => new ApiResultModel(null!));

            var model1 = new ApiResultModel("success")
            {
                Title = "Операция выполнена",
                Params = "id=7"
            };

            Assert.Equal("success", model1.Result);
            Assert.Equal("Операция выполнена", model1.Title);
            Assert.Equal("id=7", model1.Params);
        }


        /* private classes */


        private sealed class TestExceptionHandlerPathFeature(
            Exception error,
            string path)
            : IExceptionHandlerPathFeature
        {
            public Exception Error { get; } = error;
            public string Path { get; } = path;
            public string? OriginalPathBase { get; }
            public Endpoint? Endpoint { get; }
            public RouteValueDictionary? RouteValues { get; }
        }


        private sealed class TestStatusCodeReExecuteFeature
            : IStatusCodeReExecuteFeature
        {
            public string OriginalPathBase { get; set; } = string.Empty;
            public string OriginalPath { get; set; } = string.Empty;
            public string? OriginalQueryString { get; set; }
            public Endpoint? Endpoint { get; set; }
            public RouteValueDictionary? RouteValues { get; set; }
        }

    }

}
