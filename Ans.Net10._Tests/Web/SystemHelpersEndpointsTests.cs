using Ans.Net10.Web;
using Ans.Net10.Web.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Serilog;

namespace Ans.Net10._Tests.Web
{

    public class SystemHelpersEndpointsTests
        : IAsyncDisposable
    {

        private readonly string _tempRoot;


        public SystemHelpersEndpointsTests()
        {
            _tempRoot = Path.Combine(Path.GetTempPath(), $"ans_sysapi_test_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempRoot);
        }


        public async ValueTask DisposeAsync()
        {
            await Log.CloseAndFlushAsync();
            if (Directory.Exists(_tempRoot))
                Directory.Delete(_tempRoot, recursive: true);
            GC.SuppressFinalize(this);
        }


        [Fact]
        public void SystemHelpersOptions_DefaultUrls_MatchApiConstants()
        {
            var options1 = new SystemHelpersOptions();

            Assert.Equal(Exts_AnsApi.DEFAULT_CONSOLE_ENDPOINT_PATTERN, options1.ConsoleApiUrl);
            Assert.Equal(Exts_AnsApi.DEFAULT_COMPILE_ENDPOINT_PATTERN, options1.CompileApiUrl);
            Assert.Equal(Exts_AnsApi.DEFAULT_ACCESS_ENDPOINT_PATTERN, options1.SystemAccessApiUrl);
        }


        [Fact]
        public async Task UseAnsNet10WebAsync_CustomSystemApiUrls_MapsOverriddenRoutes()
        {
            var options1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                Serilog = new SerilogOptions
                {
                    Enabled = true,
                    Path = Path.Combine(_tempRoot, "logs")
                },
                DataProtection = new DataProtectionOptions
                {
                    Path = Path.Combine(_tempRoot, "dp")
                },
                DynamicCompilation = new DynamicCompilationOptions
                {
                    Enabled = true
                },
                SystemHelpers = new SystemHelpersOptions
                {
                    ConsoleApiUrl = "/custom-ops/console",
                    CompileApiUrl = "/custom-ops/compile",
                    SystemAccessApiUrl = "/custom-ops/access"
                }
            };

            var builder1 = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = _tempRoot
            });
            builder1.Add_AnsNet10Web(options1);

            await using var app1 = builder1.Build();
            await app1.Use_AnsNet10WebAsync();

            var patterns1 = _getRoutePatterns(app1);

            Assert.Contains("/custom-ops/console/updates", patterns1);
            Assert.Contains("/custom-ops/compile/reset", patterns1);
            Assert.Contains("/custom-ops/access/login", patterns1);
            Assert.Contains("/custom-ops/access/keygen", patterns1);

            Assert.DoesNotContain("/api-ans/console/updates", patterns1);
            Assert.DoesNotContain("/api-ans/compile/reset", patterns1);
            Assert.DoesNotContain("/api-ans/access/login", patterns1);
        }


        [Fact]
        public async Task UseAnsNet10WebAsync_EmptySystemApiUrls_DisablesSelectedEndpoints()
        {
            var options1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                Serilog = new SerilogOptions
                {
                    Enabled = true,
                    Path = Path.Combine(_tempRoot, "logs")
                },
                DataProtection = new DataProtectionOptions
                {
                    Path = Path.Combine(_tempRoot, "dp")
                },
                DynamicCompilation = new DynamicCompilationOptions
                {
                    Enabled = true
                },
                SystemHelpers = new SystemHelpersOptions
                {
                    ConsoleApiUrl = "",
                    CompileApiUrl = "",
                    SystemAccessApiUrl = ""
                }
            };

            var builder1 = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = _tempRoot
            });
            builder1.Add_AnsNet10Web(options1);

            await using var app1 = builder1.Build();
            await app1.Use_AnsNet10WebAsync();

            var patterns1 = _getRoutePatterns(app1);

            Assert.DoesNotContain(patterns1, p => p.Contains("console/updates", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(patterns1, p => p.Contains("compile/reset", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(patterns1, p => p.Contains("access/login", StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(patterns1, p => p.Contains("access/keygen", StringComparison.OrdinalIgnoreCase));
        }


        /* privates */


        private static HashSet<string> _getRoutePatterns(
            WebApplication app)
        {
            return ((IEndpointRouteBuilder)app).DataSources
                .SelectMany(ds => ds.Endpoints)
                .OfType<RouteEndpoint>()
                .Select(e => e.RoutePattern.RawText ?? string.Empty)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

    }

}
