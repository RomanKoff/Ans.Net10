using Ans.Net10.Web;
using Ans.Net10.Web.Middlewares;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ans.Net10._Tests.Web
{

    public class MiddlewareAndRoutingTests
    {

        [Fact]
        public async Task SitemapProfilerMiddleware_ResolvesNodeAndPage_ForMatchingRequest()
        {
            var sitemap1 = TestWebHelpers.CreateSitemapBuilder();
            sitemap1.CustomBuilder = sb =>
            {
                sb.AddTopNodeDef(new NodemapDef(
                    "news",
                    "Новости",
                    topPages:
                    [
                        new PagemapDef("archive", "Архив новостей")
                    ]));
            };

            await sitemap1.InitializeAsync(TestContext.Current.CancellationToken);

            var current1 = TestWebHelpers.CreateCurrentContext(path: "/news/archive", sitemap: sitemap1);
            var nextCalled1 = false;

            var middleware1 = new AnsSitemapProfilerMiddleware(
                next: _ =>
                {
                    nextCalled1 = true;
                    return Task.CompletedTask;
                },
                logger: NullLogger<AnsSitemapProfilerMiddleware>.Instance);

            await middleware1.InvokeAsync(current1.HttpContext, current1);

            Assert.True(nextCalled1);
            Assert.NotNull(current1.Node.MapItem);
            Assert.Equal("news", current1.Node.MapItem.Name);
            Assert.NotNull(current1.Page.MapItem);
            Assert.Equal("archive", current1.Page.MapItem.Name);
        }


        [Fact]
        public async Task SitemapProfilerMiddleware_FallbacksToParentNode_WhenPageIsMissing()
        {
            var sitemap1 = TestWebHelpers.CreateSitemapBuilder();
            sitemap1.CustomBuilder = sb =>
            {
                sb.AddTopNodeDef(new NodemapDef("news", "Новости"));
            };

            await sitemap1.InitializeAsync(TestContext.Current.CancellationToken);

            var current1 = TestWebHelpers.CreateCurrentContext(path: "/news/unknown-article", sitemap: sitemap1);

            var middleware1 = new AnsSitemapProfilerMiddleware(
                next: _ => Task.CompletedTask,
                logger: NullLogger<AnsSitemapProfilerMiddleware>.Instance);

            await middleware1.InvokeAsync(current1.HttpContext, current1);

            Assert.NotNull(current1.Node.MapItem);
            Assert.Equal("news", current1.Node.MapItem.Name);
            Assert.Null(current1.Page.MapItem);
        }


        [Fact]
        public async Task SitemapProfilerMiddleware_ResolvesRootIndexNode_ForSlashRequest()
        {
            var sitemap1 = TestWebHelpers.CreateSitemapBuilder();
            sitemap1.CustomBuilder = sb =>
            {
                sb.AddTopNodeDef(new NodemapDef(SuppNodes.INDEX_NODE_NAME, "Главная"));
            };

            await sitemap1.InitializeAsync(TestContext.Current.CancellationToken);

            var current1 = TestWebHelpers.CreateCurrentContext(path: "/", sitemap: sitemap1);

            var middleware1 = new AnsSitemapProfilerMiddleware(
                next: _ => Task.CompletedTask,
                logger: NullLogger<AnsSitemapProfilerMiddleware>.Instance);

            await middleware1.InvokeAsync(current1.HttpContext, current1);

            Assert.NotNull(current1.Node.MapItem);
            Assert.Equal(SuppNodes.INDEX_NODE_NAME, current1.Node.MapItem.Name);
        }

    }

}
