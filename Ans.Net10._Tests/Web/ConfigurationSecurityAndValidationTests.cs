using Ans.Net10.Web;
using Ans.Net10.Web.Filters;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;

namespace Ans.Net10._Tests.Web
{

    public class ConfigurationSecurityAndValidationTests
    {

        [Fact]
        public void LibWebOptions_Test_ValidatesAllCriticalConstraints()
        {
            // 1. Отсутствует DefaultCulture
            var optNoCulture1 = new LibWebOptions();
            Assert.Throws<Exception>(() => optNoCulture1.Test());

            // 2. AllowedSubnet в Production без UseForwardedHeaders
            var optSubnetNoProxy1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                UseDeveloperMode = false,
                SystemHelpers = new SystemHelpersOptions { AllowedSubnet = "Admin" }
            };
            Assert.Throws<InvalidOperationException>(() => optSubnetNoProxy1.Test());

            // 3. Невалидный уровень Serilog
            var optBadSerilog1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                Serilog = new SerilogOptions { Enabled = true, MinimumLevel = "VerboseDebugInvalid" }
            };
            Assert.Throws<ArgumentException>(() => optBadSerilog1.Test());

            // 4. CORS ALLOW TRUSTED без TrustedOrigins
            var optBadCors1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                Cors = new CorsOptions { Profile = SuppCors.CORS_ALLOW_TRUSTED }
            };
            Assert.Throws<Exception>(() => optBadCors1.Test());

            // 5. Корректная конфигурация проходит без исключений
            var optValid1 = new LibWebOptions
            {
                DefaultCulture = "ru",
                UseDeveloperMode = false,
                Proxy = new ProxyOptions { UseForwardedHeaders = true },
                SystemHelpers = new SystemHelpersOptions { AllowedSubnet = "Admin" },
                Cors = new CorsOptions
                {
                    Profile = SuppCors.CORS_ALLOW_TRUSTED,
                    TrustedOrigins = ["https://example.org"]
                }
            };
            optValid1.Test();
        }


        [Fact]
        public void MvcAccessHelper_And_ActionClaimsHelper_ParseDslAndCheckHierarchy()
        {
            var accessHelper1 = new MvcAccessHelper("Admin>Users=Create+Edit,Settings;Reports");
            var claimsValues1 = accessHelper1.GetResultClaimsValue();

            Assert.Contains("Admin.Users.Create", claimsValues1);
            Assert.Contains("Admin.Users.Edit", claimsValues1);
            Assert.Contains("Admin.Settings", claimsValues1);
            Assert.Contains("Reports", claimsValues1);

            var identity1 = new ClaimsIdentity(
                claimsValues1.Select(v => new Claim(SuppClaims.CLAIMS_ACTIONS_NAME, v)),
                "TestAuth");
            var principal1 = new ClaimsPrincipal(identity1);
            var checker1 = new ActionClaimsHelper(principal1);

            Assert.True(checker1.AllowCatalog("Reports"));
            Assert.True(principal1.AllowAccessAction("Reports.Monthly.Export"));
            Assert.True(checker1.AllowController("Admin", "Settings"));
            Assert.True(checker1.AllowAction("Admin", "Users", "Edit"));
            Assert.False(checker1.AllowAction("Admin", "Users", "Delete"));
            Assert.False(checker1.AllowCatalog("Billing"));
        }


        [Fact]
        public async Task AnsFormsValidationFilter_BlocksInvalidDtoProperties_AndAllowsValid()
        {
            var filter1 = new AnsFormsValidationFilter();

            // Невалидный email и varname
            var invalidDto1 = new SampleInputDto
            {
                Varname = "123_invalid_varname!",
                Email = "not-an-email"
            };
            var badContext1 = _createActionExecutingContext(invalidDto1);
            var nextCalled1 = false;

            await filter1.OnActionExecutionAsync(
                badContext1,
                () => { nextCalled1 = true; return Task.FromResult(_createActionExecutedContext(badContext1)); });

            Assert.False(nextCalled1);
            var badResult1 = Assert.IsType<BadRequestObjectResult>(badContext1.Result);
            Assert.IsType<ApiResultModel>(badResult1.Value);
            Assert.False(badContext1.ModelState.IsValid);

            // Валидные поля
            var validDto1 = new SampleInputDto
            {
                Varname = "valid_var_1",
                Email = "user@univ.example.org"
            };
            var okContext1 = _createActionExecutingContext(validDto1);
            var nextCalled2 = false;

            await filter1.OnActionExecutionAsync(
                okContext1,
                () => { nextCalled2 = true; return Task.FromResult(_createActionExecutedContext(okContext1)); });

            Assert.True(nextCalled2);
            Assert.Null(okContext1.Result);
        }


        [Fact]
        public void QueryStringHelper_And_ConfigExtensions_WorkCorrectly()
        {
            var helper1 = new QueryStringHelper("?page=3&order=-Title&flag=1&date=2026-12-24&secret=abc", ignoreParams: ["secret"]);

            Assert.False(helper1.TestKey("secret"));
            Assert.Equal(3, helper1.GetInt("page"));
            Assert.Equal("-Title", helper1.GetString("order"));
            Assert.True(helper1.GetBool("flag"));
            Assert.Equal(new DateOnly(2026, 12, 24), helper1.GetDateOnly("date"));

            helper1.AppendInt("page", 4);
            var url1 = helper1.MakeQueryString("/catalog", allowedParams: ["page", "order"]);
            Assert.Equal("/catalog?page=4&order=-Title", url1);

            var config1 = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:MainDb"] = "Host=localhost;Port=5432;Database=univ_portal;Username=app"
                })
                .Build();
            Assert.Equal("univ_portal", config1.GetDatabaseName("MainDb"));

            var app1 = WebApplication.CreateBuilder().Build();
            Assert.Throws<ArgumentOutOfRangeException>(() => app1.AddRoute("invalid|only|three"));
        }


        /* privates */


        private static ActionExecutingContext _createActionExecutingContext(
            object dto)
        {
            var actionContext1 = new ActionContext(
                new DefaultHttpContext(),
                new RouteData(),
                new ActionDescriptor());

            return new ActionExecutingContext(
                actionContext1,
                [],
                new Dictionary<string, object?> { ["model"] = dto },
                controller: new TestApiController());
        }


        private static ActionExecutedContext _createActionExecutedContext(
            ActionExecutingContext executingContext)
        {
            return new ActionExecutedContext(
                executingContext,
                [],
                executingContext.Controller);
        }


        private sealed class TestApiController
            : ControllerBase;


        private sealed class SampleInputDto
        {
            public string? Varname { get; set; }
            public string? Email { get; set; }
        }

    }

}
