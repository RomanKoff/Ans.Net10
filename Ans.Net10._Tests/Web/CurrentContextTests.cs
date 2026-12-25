using Ans.Net10.Web;

namespace Ans.Net10._Tests.Web
{

    public class CurrentContextTests
    {

        [Fact]
        public void NodeAndPageProfiles_WhenMapItemAssignedAfterRead_UpdatesUrlAndResUrl()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(pathBase: "/portal", path: "/news/item1");

            Assert.Null(current1.Node.Url);
            Assert.Equal("/portal/content", current1.Node.ResUrl);

            var nodeItem1 = new NodemapItem("news", "Новости");
            var pageItem1 = new PagemapItem(nodeItem1, "item1", "Новость 1");
            nodeItem1.AddTopPage(pageItem1);

            current1.Node.MapItem = nodeItem1;
            current1.Page.MapItem = pageItem1;

            Assert.Equal("/portal/news", current1.Node.Url);
            Assert.Equal("/portal/content/news", current1.Node.ResUrl);
            Assert.Equal("/portal/news/item1", current1.Page.Url);
            Assert.Equal("/portal/content/news/item1", current1.Page.ResUrl);
        }


        [Fact]
        public void GetSmartUrl_And_GetApiBaseUrl_RespectVirtualPathAndPrefixes()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(pathBase: "/univ", path: "/science/grants");
            var nodeItem1 = new NodemapItem("science", "Наука");
            var pageItem1 = new PagemapItem(nodeItem1, "grants", "Гранты");
            current1.Node.MapItem = nodeItem1;
            current1.Page.MapItem = pageItem1;

            Assert.Equal("/univ/about", current1.GetSmartUrl("/about"));
            Assert.Equal("/univ/about", current1.GetSmartUrl("site:about"));
            Assert.Equal("/univ/science/archive", current1.GetSmartUrl("node:archive"));
            Assert.Equal("/univ/science/grants/2026", current1.GetSmartUrl("page:2026"));
            Assert.Equal("/univ/_system/console", current1.GetApiBaseUrl("/_system/console", "/api-ans/console"));
            Assert.Equal("/univ/api-ans/console", current1.GetApiBaseUrl(null, "/api-ans/console"));
        }


        [Fact]
        public void QueryStringService_GetSortingButton_HtmlEncodesDangerousQueryCharacters()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(
                pathBase: "",
                path: "/items",
                queryString: "?q=%22%20onmouseover%3D%22alert(1)");

            var html1 = current1.QueryString.GetSortingButton("Title", "Название", useTypograf: false).Value!;

            Assert.DoesNotContain("\" onmouseover=\"", html1, StringComparison.Ordinal);
            Assert.Contains("&amp;order=Title", html1, StringComparison.Ordinal);
        }


        [Fact]
        public void MetaData_Render_EncodesTagsAndRespectsRobotsOff()
        {
            var current1 = TestWebHelpers.CreateCurrentContext(pathBase: "", path: "/article");
            current1.Meta.Description = "Описание \"в кавычках\" & <тег>";
            current1.Meta.RobotsOff();

            var rendered1 = current1.Meta.Render().Value!;

            Assert.Contains("""content="noindex, nofollow" """, rendered1, StringComparison.Ordinal);
            Assert.Contains("&quot;в кавычках&quot; &amp; &lt;тег&gt;", rendered1, StringComparison.Ordinal);
            Assert.DoesNotContain("""rel="canonical" """, rendered1, StringComparison.Ordinal);
        }

    }

}
