using Ans.Net10.Common;
using Ans.Net10.Common.Services;
using Ans.Net10.Web;
using Ans.Net10.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ans.Net10._Tests.Web
{

    internal static class TestWebHelpers
    {

        public static SitemapBuilder CreateSitemapBuilder(
            string? contentRootPath = null)
        {
            var env1 = new StubWebHostEnvironment(contentRootPath);
            var options1 = new LibWebOptions { DefaultCulture = "ru" };
            return new SitemapBuilder(env1, options1, NullLogger<SitemapBuilder>.Instance);
        }


        public static CurrentContext CreateCurrentContext(
            string pathBase = "",
            string path = "/",
            string queryString = "",
            SitemapBuilder? sitemap = null,
            string? contentRootPath = null,
            IFileProvider? contentRootFileProvider = null,
            Dictionary<string, string?>? extraConfig = null)
        {
            var httpContext1 = new DefaultHttpContext
            {
                RequestServices = new ServiceCollection().BuildServiceProvider()
            };
            httpContext1.Request.Scheme = "https";
            httpContext1.Request.Host = new HostString("example.org");
            httpContext1.Request.PathBase = new PathString(pathBase);
            httpContext1.Request.Path = new PathString(path);
            if (!string.IsNullOrEmpty(queryString))
                httpContext1.Request.QueryString = new QueryString(queryString);
            httpContext1.Response.StatusCode = 200;

            var accessor1 = new HttpContextAccessor { HttpContext = httpContext1 };

            var services1 = new ServiceCollection();
            services1.AddHybridCache();
            services1.AddHttpClient();
            services1.AddRouting();
            var sp1 = services1.BuildServiceProvider();

            var configDict1 = new Dictionary<string, string?>
            {
                ["Ans.Net10.Web:DefaultCulture"] = "ru"
            };
            if (extraConfig is not null)
            {
                foreach (var kv1 in extraConfig)
                    configDict1[kv1.Key] = kv1.Value;
            }

            var config1 = new ConfigurationBuilder()
                .AddInMemoryCollection(configDict1)
                .Build();

            var env1 = new StubWebHostEnvironment(contentRootPath, contentRootFileProvider);
            var sitemap1 = sitemap ?? new SitemapBuilder(
                env1,
                new LibWebOptions { DefaultCulture = "ru" },
                NullLogger<SitemapBuilder>.Instance);

            return new CurrentContext(
                NullLoggerFactory.Instance,
                env1,
                config1,
                accessor1,
                sp1.GetRequiredService<IHttpClientFactory>(),
                sp1.GetRequiredService<HybridCache>(),
                new StubViewRenderService(),
                new StubMailerService(),
                sp1.GetRequiredService<LinkGenerator>(),
                sitemap1);
        }

    }



    internal sealed class StubWebHostEnvironment(
        string? contentRootPath = null,
        IFileProvider? contentRootFileProvider = null)
        : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "TestApp";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = contentRootPath ?? Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Production";
        public string ContentRootPath { get; set; } = contentRootPath ?? Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = contentRootFileProvider ?? new NullFileProvider();
    }



    internal sealed class StubViewRenderService
        : IViewRenderService
    {
        public ActionContext GetActionContext()
            => new();

        public ViewEngineResult GetViewEngineResult(
            ActionContext actionContext,
            string viewName)
            => throw new NotImplementedException();

        public ViewEngineResult GetViewEngineResult(
            string viewName)
            => throw new NotImplementedException();

        public ViewEngineResult GetPartialEngineResult(
            string partialName)
            => throw new NotImplementedException();

        public ValueTask<string> RenderViewToStringAsync(
            string viewName,
            object? model,
            CancellationToken cancellationToken = default)
            => ValueTask.FromResult(string.Empty);

        public ValueTask<string> RenderPartialToStringAsync(
            string partialName,
            object? model,
            CancellationToken cancellationToken = default)
            => ValueTask.FromResult(string.Empty);
    }



    public sealed class StubMailerService
        : IMailerService
    {
        public Task SendAsync(
            MailMessageModel message,
            CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

}
