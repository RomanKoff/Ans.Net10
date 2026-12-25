using Ans.Net10.Common;
using Ans.Net10.Web;
using Ans.Net10.Web.Auth;
using Ans.Net10.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Encodings.Web;

namespace Ans.Net10._Tests.Web
{

    public class SecurityAndRenderServicesTests
    {

        [Fact]
        public async Task SuppRateLimit_ConcurrentIncrements_AreAtomicAndRespectLimit()
        {
            using var cache1 = new MemoryCache(new MemoryCacheOptions());
            const string key1 = "test_rate_limit_key";

            var tasks1 = Enumerable.Range(0, 20)
                .Select(_ => Task.Run(
                    () => SuppRateLimit.IsExceededAndIncrement(cache1, key1, 5, TimeSpan.FromMinutes(5)),
                    TestContext.Current.CancellationToken))
                .ToArray();

            var results1 = await Task.WhenAll(tasks1);

            Assert.Equal(5, results1.Count(blocked => !blocked));
            Assert.Equal(15, results1.Count(blocked => blocked));
            Assert.Equal(5, SuppRateLimit.GetCount(cache1, key1));

            SuppRateLimit.Reset(cache1, key1);
            Assert.Equal(0, SuppRateLimit.GetCount(cache1, key1));
        }


        [Fact]
        public async Task ApiKeyAuthenticationHandler_KeyRotation_InvalidatesCachedKeyImmediately()
        {
            using var cache1 = new MemoryCache(new MemoryCacheOptions());

            var oldKey1 = "secret-key-v1-1234567890";
            var newKey1 = "secret-key-v2-0987654321";

            var libOptions1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                UseDeveloperMode = true,
                ApiKey = new ApiKeyOptions
                {
                    Clients = new Dictionary<string, string>
                    {
                        ["service-a"] = SuppSystemAccess.HashKey(oldKey1)
                    }
                }
            };

            // 1. Вход со старым ключом — успешно, результат попадает в кэш
            var resOld1 = await _authenticateWithKeyAsync(libOptions1, cache1, oldKey1);
            Assert.True(resOld1.Succeeded);
            Assert.Equal("service-a", resOld1.Principal?.Identity?.Name);

            // 2. Ротация ключа в конфигурации
            libOptions1.ApiKey.Clients["service-a"] = SuppSystemAccess.HashKey(newKey1);

            // 3. Старый ключ из кэша больше не принимается
            var resOldAfterRotation1 = await _authenticateWithKeyAsync(libOptions1, cache1, oldKey1);
            Assert.False(resOldAfterRotation1.Succeeded);

            // 4. Новый ключ проходит успешно
            var resNew1 = await _authenticateWithKeyAsync(libOptions1, cache1, newKey1);
            Assert.True(resNew1.Succeeded);
            Assert.Equal("service-a", resNew1.Principal?.Identity?.Name);
        }


        [Fact]
        public async Task ApiKeyAuthenticationHandler_ExceedingMaxFailedAttempts_BlocksIp()
        {
            using var cache1 = new MemoryCache(new MemoryCacheOptions());
            var libOptions1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                UseDeveloperMode = true,
                ApiKey = new ApiKeyOptions
                {
                    MaxFailedAttemptsPerIp = 2,
                    BlockDurationMinutes = 10,
                    Clients = new Dictionary<string, string>
                    {
                        ["service-a"] = SuppSystemAccess.HashKey("valid-key-1234567890")
                    }
                }
            };

            var res1 = await _authenticateWithKeyAsync(libOptions1, cache1, "wrong-1");
            Assert.False(res1.Succeeded);
            Assert.Equal("Invalid API key.", res1.Failure?.Message);

            var res2 = await _authenticateWithKeyAsync(libOptions1, cache1, "wrong-2");
            Assert.False(res2.Succeeded);
            Assert.Equal("Invalid API key.", res2.Failure?.Message);

            var res3 = await _authenticateWithKeyAsync(libOptions1, cache1, "valid-key-1234567890");
            Assert.False(res3.Succeeded);
            Assert.Equal("Too many failed API key attempts.", res3.Failure?.Message);
        }


        [Fact]
        public void AnsViewRenderService_UsesActiveHttpContextAndRouteData_WhenAvailable()
        {
            var services1 = new ServiceCollection().BuildServiceProvider();
            var httpContext1 = new DefaultHttpContext { RequestServices = services1 };
            var routeData1 = new RouteData();
            routeData1.Values["controller"] = "Reports";
            httpContext1.Features.Set<IRoutingFeature>(new RoutingFeature { RouteData = routeData1 });

            var accessor1 = new HttpContextAccessor { HttpContext = httpContext1 };
            var service1 = new AnsViewRenderService(
                new StubRazorViewEngine(),
                new StubTempDataProvider(),
                services1,
                accessor1);

            var actionContext1 = service1.GetActionContext();

            Assert.Same(httpContext1, actionContext1.HttpContext);
            Assert.Equal("Reports", actionContext1.RouteData.Values["controller"]);
        }


        [Fact]
        public void AnsViewRenderService_FallsBackToDefaultHttpContext_OutsideRequest()
        {
            var services1 = new ServiceCollection().BuildServiceProvider();
            var accessor1 = new HttpContextAccessor { HttpContext = null };
            var service1 = new AnsViewRenderService(
                new StubRazorViewEngine(),
                new StubTempDataProvider(),
                services1,
                accessor1);

            var actionContext1 = service1.GetActionContext();

            Assert.NotNull(actionContext1.HttpContext);
            Assert.Same(services1, actionContext1.HttpContext.RequestServices);
        }


        /* privates */


        private static async Task<AuthenticateResult> _authenticateWithKeyAsync(
            LibWebOptions libOptions,
            IMemoryCache cache,
            string apiKey)
        {
            var handler1 = new ApiKeyAuthenticationHandler(
                new StaticOptionsMonitor<ApiKeyAuthenticationOptions>(new ApiKeyAuthenticationOptions()),
                NullLoggerFactory.Instance,
                UrlEncoder.Default,
                libOptions,
                cache);

            var ctx1 = new DefaultHttpContext();
            ctx1.Connection.RemoteIpAddress = IPAddress.Parse("10.10.10.55");
            ctx1.Request.Headers[ApiKeyDefaults.DefaultHeaderName] = apiKey;

            var scheme1 = new AuthenticationScheme(
                ApiKeyDefaults.AuthenticationScheme,
                ApiKeyDefaults.AuthenticationScheme,
                typeof(ApiKeyAuthenticationHandler));

            await handler1.InitializeAsync(scheme1, ctx1);
            return await handler1.AuthenticateAsync();
        }


        /* private classes */


        private sealed class StaticOptionsMonitor<T>(
            T currentValue)
            : IOptionsMonitor<T>
        {
            public T CurrentValue => currentValue;
            public T Get(string? name) => currentValue;
            public IDisposable? OnChange(Action<T, string?> listener) => null;
        }


        private sealed class StubRazorViewEngine
            : IRazorViewEngine
        {
            public ViewEngineResult FindView(Microsoft.AspNetCore.Mvc.ActionContext context, string viewName, bool isMainPage)
                => ViewEngineResult.NotFound(viewName, []);

            public ViewEngineResult GetView(string? executingFilePath, string viewPath, bool isMainPage)
                => ViewEngineResult.NotFound(viewPath, []);

            public RazorPageResult FindPage(Microsoft.AspNetCore.Mvc.ActionContext context, string pageName)
                => new(pageName, []);

            public RazorPageResult GetPage(string executingFilePath, string pagePath)
                => new(pagePath, []);

            public string? GetAbsolutePath(string? executingFilePath, string? pagePath)
                => pagePath;
        }


        private sealed class StubTempDataProvider
            : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
            public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
        }

    }

}
