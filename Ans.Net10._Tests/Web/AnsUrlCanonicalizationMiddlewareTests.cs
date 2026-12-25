using Ans.Net10.Web;
using Ans.Net10.Web.Middlewares;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ans.Net10._Tests.Web
{

    public class AnsUrlCanonicalizationMiddlewareTests
    {

        [Theory]
        [InlineData("/about/", "/about")]
        [InlineData("/news//archive///", "/news/archive")]
        [InlineData("/news/start", "/news")]
        [InlineData("/_main/about", "/about")]
        [InlineData("/_main/start/", "/")]
        public async Task InvokeAsync_NonCanonicalPaths_Returns301Redirect(
            string inputPath,
            string expectedLocation)
        {
            var options1 = new LibWebOptions { DefaultCulture = "ru" };
            var nextCalled1 = false;
            var middleware1 = new AnsUrlCanonicalizationMiddleware(
                _ => { nextCalled1 = true; return Task.CompletedTask; },
                options1,
                NullLogger<AnsUrlCanonicalizationMiddleware>.Instance);

            var ctx1 = new DefaultHttpContext();
            ctx1.Request.Method = HttpMethods.Get;
            ctx1.Request.Path = inputPath;

            await middleware1.InvokeAsync(ctx1);

            Assert.False(nextCalled1);
            Assert.Equal(StatusCodes.Status301MovedPermanently, ctx1.Response.StatusCode);
            Assert.Equal(expectedLocation, ctx1.Response.Headers.Location.ToString());
        }


        [Theory]
        [InlineData("/")]
        [InlineData("/about")]
        [InlineData("/docs/report.pdf")]
        [InlineData("/docs/archive.v1.zip/")]
        [InlineData("/api/v1/items/")]
        [InlineData("/custom-ops/console/updates/")]
        public async Task InvokeAsync_CanonicalOrExcludedPaths_PassesThrough(
            string inputPath)
        {
            var options1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                SystemHelpers = new SystemHelpersOptions
                {
                    ConsoleApiUrl = "/custom-ops/console"
                }
            };
            var nextCalled1 = false;
            var middleware1 = new AnsUrlCanonicalizationMiddleware(
                _ => { nextCalled1 = true; return Task.CompletedTask; },
                options1,
                NullLogger<AnsUrlCanonicalizationMiddleware>.Instance);

            var ctx1 = new DefaultHttpContext();
            ctx1.Request.Method = HttpMethods.Get;
            ctx1.Request.Path = inputPath;

            await middleware1.InvokeAsync(ctx1);

            Assert.True(nextCalled1);
            Assert.Equal(StatusCodes.Status200OK, ctx1.Response.StatusCode);
        }

    }

}
