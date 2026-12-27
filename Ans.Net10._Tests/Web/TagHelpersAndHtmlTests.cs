using Ans.Net10.Common;
using Ans.Net10.Web;
using Ans.Net10.Web.TagHelpers;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using System.Net;
using System.Text.Encodings.Web;

namespace Ans.Net10._Tests.Web
{

    public class TagHelpersAndHtmlTests
    {

        [Fact]
        public void TagBuilderExt_And_TagHelperOutputExtensions_BuildCleanAttributes()
        {
            var tag1 = new TagBuilderExt("div", TagRenderMode.Normal);
            tag1.Apply("card", "color:red", "data-id=10");
            tag1.ExpandClassAttribute("shadow-sm");
            tag1.ExpandStyleAttribute("margin:0");

            var html1 = tag1.ToHtml().Value!;
            Assert.Contains("""class="card shadow-sm" """, html1);
            Assert.Contains("""data-id="10" """, html1);
            Assert.Contains("color:red", html1);
            Assert.Contains("margin:0", html1);

            var output1 = new TagHelperOutput(
                "span",
                new TagHelperAttributeList(),
                (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

            output1.AddAttributeIfPresent("class", null, "  ", "badge", "text-bg-primary", "");
            output1.AddAttributeIfPresent("title", null, "   ");

            Assert.Equal("badge text-bg-primary", output1.Attributes["class"].Value);
            Assert.False(output1.Attributes.ContainsName("title"));
        }


        [Fact]
        public async Task AnsPaginationTagHelper_SuppressesOutput_WhenTotalPagesIsOneOrLess()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(path: "/news");
            var helper1 = new AnsPaginationTagHelper(current1)
            {
                Model = _makePagination(10, 5, 1)
            };

            var html1 = await _renderTagHelperAsync(helper1, "ans-pagination");

            Assert.Equal(string.Empty, html1);
        }


        [Fact]
        public async Task AnsPaginationTagHelper_RendersNavWithPagesEllipsisAndUrlTemplate()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(path: "/catalog");
            var helper1 = new AnsPaginationTagHelper(current1)
            {
                Model = _makePagination(10, 120, 5),
                UrlTemplate = "/catalog/page-{0}"
            };

            var html1 = await _renderTagHelperAsync(helper1, "ans-pagination");

            Assert.StartsWith("""<nav aria-label="Page navigation">""", html1);
            Assert.Contains("""href="/catalog/page-4" """, html1.Replace(">«", " >«"));
            Assert.Contains("""href="/catalog/page-1" """, html1.Replace(">1", " >1"));
            Assert.Contains("""<span class="page-link">...</span>""", html1);
            Assert.Contains("""<li class="page-item active"><a class="page-link" href="/catalog/page-5">5</a></li>""", html1);
            Assert.Contains("""href="/catalog/page-12" """, html1.Replace(">12", " >12"));
        }


        [Fact]
        public async Task AnsPaginationTagHelper_BuildsQueryStringUrls_WhenTemplateIsOmitted()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(path: "/search", queryString: "?q=test");
            var helper1 = new AnsPaginationTagHelper(current1)
            {
                Model = _makePagination(10, 30, 2)
            };

            var html1 = await _renderTagHelperAsync(helper1, "ans-pagination");

            // Первая страница не добавляет ?page=1, сохраняя ?q=test
            Assert.Contains("""href="/search?q=test">""", html1);
            // Третья страница добавляет page=3 (параметры сортируются по алфавиту: page, q)
            Assert.Contains("""href="/search?q=test&amp;page=3">""", html1);
        }


        [Fact]
        public async Task ExtsATagHelper_RendersMailtoLink_AndHandlesInvalidEmail()
        {
            var current1 = TestWebHelpers.CreateCurrentContext();
            var generator1 = new TestHtmlGenerator();

            var validHelper1 = new Exts_ATagHelper(generator1, current1)
            {
                HrefEmailData = "  info@example.org  "
            };
            var validHtml1 = await _renderTagHelperAsync(validHelper1, "a", innerHtml: "");

            Assert.Contains("""href="mailto:info@example.org" """, validHtml1.Replace(">info@example.org", " >info@example.org"));
            Assert.Contains("""itemprop="email" """, validHtml1.Replace(">info@example.org", " >info@example.org"));
            Assert.Contains("link-email", validHtml1);
            Assert.Contains(">info@example.org</a>", validHtml1);

            var invalidHelper1 = new Exts_ATagHelper(generator1, current1)
            {
                HrefEmailData = "not-an-email"
            };
            var invalidHtml1 = await _renderTagHelperAsync(invalidHelper1, "a");

            Assert.Contains("<em>{ERROR EMAIL FORMAT}</em>", invalidHtml1);
        }


        [Fact]
        public async Task ExtsATagHelper_ResolvesSmartAndResourceUrls_AndBlocksUnsafeSchemes()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(path: "/science/labs");
            var generator1 = new TestHtmlGenerator();

            var siteHelper1 = new Exts_ATagHelper(generator1, current1)
            {
                HrefSiteData = "about/contacts"
            };
            var siteHtml1 = await _renderTagHelperAsync(siteHelper1, "a");
            Assert.Contains("""href="/about/contacts">""", siteHtml1);

            var resHelper1 = new Exts_ATagHelper(generator1, current1)
            {
                HrefSiteResData = "docs/report.pdf"
            };
            var resHtml1 = await _renderTagHelperAsync(resHelper1, "a");
            Assert.Contains("""href="/content/docs/report.pdf">""", resHtml1);

            var xssHelper1 = new Exts_ATagHelper(generator1, current1)
            {
                HrefSiteData = "javascript:alert(1)"
            };
            var xssHtml1 = await _renderTagHelperAsync(xssHelper1, "a");
            Assert.Contains("""href="/javascript:alert(1)">""", xssHtml1);
        }


        [Fact]
        public async Task ImgTagHelper_ResolvesResourceSrc_AtSiteNodeAndPageLevels()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(path: "/science/labs");

            var siteImg1 = new ImgTagHelper(current1)
            {
                SrcSiteResData = "images/logo.svg",
                Class = "img-fluid"
            };
            var siteHtml1 = await _renderTagHelperAsync(siteImg1, "img", TagMode.SelfClosing);
            Assert.Contains("""src="/content/images/logo.svg" """, siteHtml1.Replace("/>", " />"));
            Assert.Contains("""class="img-fluid" """, siteHtml1.Replace("/>", " />"));

            var nodeImg1 = new ImgTagHelper(current1)
            {
                SrcNodeResData = "banner.png"
            };
            var nodeHtml1 = await _renderTagHelperAsync(nodeImg1, "img", TagMode.SelfClosing);
            Assert.Contains("""src="/content/banner.png" """, nodeHtml1.Replace("/>", " />"));
        }


        [Fact]
        public async Task StylerTagHelper_MergesStylerClassesAndStyles_WithExistingAttributes()
        {
            var styler1 = new TagStyler();
            styler1.Classes.Append("card shadow-sm");
            styler1.Styles.Append("color: red");

            var helper1 = new _StylerTagHelper
            {
                StylerData = styler1,
                Class = "p-3",
                Style = "margin: 0"
            };

            var html1 = await _renderTagHelperAsync(helper1, "div", innerHtml: "Контент");

            Assert.Contains("card", html1);
            Assert.Contains("shadow-sm", html1);
            Assert.Contains("p-3", html1);
            Assert.Contains("color:red", html1);
            Assert.Contains("margin:0", html1);
            Assert.Contains(">Контент</div>", html1);
        }


        [Fact]
        public async Task ContainersTagHelpers_ApplyProfileClasses_AndEnforceAdminNetworkCheck()
        {
            var current1 = TestWebHelpers.CreateCurrentContext();
            current1.Site.ContainerClasses = "container-xl";
            current1.Node.ContainerClasses = "node-wrapper";
            current1.Page.ContainerClasses = "page-wrapper";

            var siteContainer1 = new SiteContainerTagHelper(current1);
            var siteHtml1 = await _renderTagHelperAsync(siteContainer1, "site-container", innerHtml: "Site");
            Assert.Equal("""<div class="container-xl">Site</div>""", siteHtml1);

            var nodeContainer1 = new NodeContainerTagHelper(current1);
            var nodeHtml1 = await _renderTagHelperAsync(nodeContainer1, "node-container", innerHtml: "Node");
            Assert.Equal("""<div class="node-wrapper">Node</div>""", nodeHtml1);

            var pageContainer1 = new PageContainerTagHelper(current1);
            var pageHtml1 = await _renderTagHelperAsync(pageContainer1, "page-container", innerHtml: "Page");
            Assert.Equal("""<div class="page-wrapper">Page</div>""", pageHtml1);

            // Обычный клиент (не админ): NetAdminContainerTagHelper подавляет вывод
            current1.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("8.8.8.8");
            var adminDenied1 = new NetAdminContainerTagHelper(current1);
            var deniedHtml1 = await _renderTagHelperAsync(adminDenied1, "net-admin-container", innerHtml: "Secret");
            Assert.Equal(string.Empty, deniedHtml1);

            // Админская подсеть: вывод с обёрткой bg-warning-subtle
            var adminContext1 = TestWebHelpers.CreateCurrentContext();
            adminContext1.Options.Subnets = new SubnetsOptions { Admin = "10.0.0.0/8" };
            adminContext1.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("10.1.2.3");

            var adminAllowed1 = new NetAdminContainerTagHelper(adminContext1);
            var allowedHtml1 = await _renderTagHelperAsync(adminAllowed1, "net-admin-container", innerHtml: "Secret");
            Assert.Equal("""<div class="bg-warning-subtle">Secret</div>""", allowedHtml1);

            // Админская подсеть с free="true": вывод без обёртки div
            var adminFree1 = new NetAdminContainerTagHelper(adminContext1) { IsFree = true };
            var freeHtml1 = await _renderTagHelperAsync(adminFree1, "net-admin-container", innerHtml: "Secret");
            Assert.Equal("Secret", freeHtml1);
        }


        [Fact]
        public async Task InfoAndSampleTagHelpers_RenderExpectedMarkup()
        {
            var current1 = TestWebHelpers.CreateCurrentContext();

            var displayHelper1 = new InfoDisplayTagHelper();
            var displayHtml1 = await _renderTagHelperAsync(displayHelper1, "info-display", TagMode.SelfClosing);
            Assert.Contains("""<div class="debug-display small">""", displayHtml1);
            Assert.Contains("XXL", displayHtml1);

            var versionHelper1 = new InfoVersionTagHelper(current1);
            var versionHtml1 = await _renderTagHelperAsync(versionHelper1, "info-version", TagMode.SelfClosing);
            Assert.StartsWith("<span>", versionHtml1);
            Assert.Contains(LibWebInfo.Name, versionHtml1);

            var sample1 = await _renderTagHelperAsync(new SampleRuTagHelper(), "sample-ru", TagMode.SelfClosing);
            var sampleSmall1 = await _renderTagHelperAsync(new SampleRuSmallTagHelper(), "sample-ru-small", TagMode.SelfClosing);
            var sampleSmaller1 = await _renderTagHelperAsync(new SampleRuSmallerTagHelper(), "sample-ru-smaller", TagMode.SelfClosing);

            Assert.False(string.IsNullOrWhiteSpace(sample1));
            Assert.False(string.IsNullOrWhiteSpace(sampleSmall1));
            Assert.False(string.IsNullOrWhiteSpace(sampleSmaller1));
            Assert.NotEqual(sample1, sampleSmaller1);
            Assert.NotEqual(sampleSmall1, sampleSmaller1);
        }


        [Fact]
        public async Task InputHiddenTagHelper_RendersHiddenInput_AndThrowsWhenForIsMissing()
        {
            var helperWithoutFor1 = new InputHiddenTagHelper();
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _renderTagHelperAsync(helperWithoutFor1, "input-hidden", TagMode.SelfClosing));

            var provider1 = new EmptyModelMetadataProvider();
            var metadata1 = provider1.GetMetadataForProperty(typeof(SampleDto), nameof(SampleDto.RecordId));
            var explorer1 = new ModelExplorer(provider1, metadata1, 42);

            var helper1 = new InputHiddenTagHelper
            {
                For = new ModelExpression("Filter.RecordId", explorer1)
            };

            var html1 = await _renderTagHelperAsync(helper1, "input-hidden", TagMode.SelfClosing);

            Assert.Contains("""type="hidden" """, html1.Replace("/>", " />"));
            Assert.Contains("""id="Filter_RecordId" """, html1.Replace("/>", " />"));
            Assert.Contains("""name="Filter.RecordId" """, html1.Replace("/>", " />"));
            Assert.Contains("""value="42" """, html1.Replace("/>", " />"));
        }


        /* privates */


        private static PaginationModel _makePagination(
            int itemsOnPage,
            int totalItems,
            int currentPage)
            => new(new PaginationHelper(itemsOnPage, totalItems, currentPage));


        private static async Task<string> _renderTagHelperAsync(
            ITagHelper helper,
            string tagName,
            TagMode tagMode = TagMode.StartTagAndEndTag,
            string innerHtml = "")
        {
            var context1 = new TagHelperContext(
                tagName: tagName,
                allAttributes: new TagHelperAttributeList(),
                items: new Dictionary<object, object>(),
                uniqueId: Guid.NewGuid().ToString("N"));

            var output1 = new TagHelperOutput(
                tagName: tagName,
                attributes: new TagHelperAttributeList(),
                getChildContentAsync: (_, _) =>
                {
                    var content1 = new DefaultTagHelperContent();
                    content1.SetHtmlContent(innerHtml);
                    return Task.FromResult<TagHelperContent>(content1);
                })
            {
                TagMode = tagMode
            };

            helper.Init(context1);
            await helper.ProcessAsync(context1, output1);
            if (output1.TagMode == TagMode.StartTagAndEndTag
                && !output1.IsContentModified
                && !string.IsNullOrEmpty(innerHtml))
                output1.Content.SetHtmlContent(innerHtml);

            using var writer1 = new StringWriter();
            output1.WriteTo(writer1, HtmlEncoder.Default);
            return writer1.ToString();
        }


        /* private classes */


        private sealed class SampleDto
        {
            public int RecordId { get; set; }
        }


        private sealed class TestHtmlGenerator
            : IHtmlGenerator
        {
            public string IdAttributeDotReplacement => "_";

            public string Encode(string value) => HtmlEncoder.Default.Encode(value);
            public string Encode(object value) => HtmlEncoder.Default.Encode(value?.ToString() ?? string.Empty);

            public TagBuilder GenerateActionLink(
                ViewContext viewContext, string linkText, string actionName, string controllerName,
                string? protocol, string? hostname, string? fragment, object? routeValues, object? htmlAttributes)
                => new("a");

            public IHtmlContent GenerateAntiforgery(ViewContext viewContext) => HtmlString.Empty;

            public TagBuilder GenerateCheckBox(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, bool? isChecked, object htmlAttributes)
                => new("input");

            public TagBuilder GenerateForm(
                ViewContext viewContext, string actionName, string controllerName, object routeValues,
                string method, object htmlAttributes)
                => new("form");

            public TagBuilder GenerateHidden(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, object value,
                bool useViewData, object htmlAttributes)
                => new("input");

            public TagBuilder GenerateHiddenForCheckbox(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression)
                => new("input");

            public TagBuilder GenerateLabel(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, string labelText, object htmlAttributes)
                => new("label");

            public TagBuilder GeneratePageForm(
                ViewContext viewContext, string pageName, string pageHandler, object routeValues,
                string fragment, string method, object htmlAttributes)
                => new("form");

            public TagBuilder GeneratePageLink(
                ViewContext viewContext, string linkText, string pageName, string pageHandler,
                string? protocol, string? hostname, string? fragment, object? routeValues, object? htmlAttributes)
                => new("a");

            public TagBuilder GeneratePassword(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, object value, object htmlAttributes)
                => new("input");

            public TagBuilder GenerateRadioButton(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, object value,
                bool? isChecked, object htmlAttributes)
                => new("input");

            public TagBuilder GenerateRouteForm(
                ViewContext viewContext, string routeName, object routeValues, string method, object htmlAttributes)
                => new("form");

            public TagBuilder GenerateRouteLink(
                ViewContext viewContext, string linkText, string routeName, string? protocol,
                string? hostname, string? fragment, object? routeValues, object? htmlAttributes)
                => new("a");

            public TagBuilder GenerateSelect(
                ViewContext viewContext, ModelExplorer modelExplorer, string optionLabel, string expression,
                IEnumerable<SelectListItem> selectList, bool allowMultiple, object htmlAttributes)
                => new("select");

            public TagBuilder GenerateSelect(
                ViewContext viewContext, ModelExplorer modelExplorer, string optionLabel, string expression,
                IEnumerable<SelectListItem> selectList, ICollection<string> currentValues, bool allowMultiple, object htmlAttributes)
                => new("select");

            public TagBuilder GenerateTextArea(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, int rows, int columns, object htmlAttributes)
                => new("textarea");

            public TagBuilder GenerateTextBox(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, object value,
                string format, object htmlAttributes)
                => new("input");

            public TagBuilder GenerateValidationMessage(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, string message,
                string tag, object htmlAttributes)
                => new("span");

            public TagBuilder GenerateValidationSummary(
                ViewContext viewContext, bool excludePropertyErrors, string message, string headerTag, object htmlAttributes)
                => new("div");

            public string FormatValue(object value, string format) => value?.ToString() ?? string.Empty;

            public IHtmlContent GenerateGroupsAndOptions(string optionLabel, IEnumerable<SelectListItem> selectList)
                => HtmlString.Empty;

            public ICollection<string> GetCurrentValues(
                ViewContext viewContext, ModelExplorer modelExplorer, string expression, bool allowMultiple)
                => [];
        }

    }

}
