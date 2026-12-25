using Ans.Net10.Web;

namespace Ans.Net10._Tests.Web
{

    public class SitemapAndNavigationTests
    {

        [Fact]
        public async Task SitemapBuilder_BuildsHierarchy_ResolvesIndexes_AndSupportsInjections()
        {
            var sitemap1 = TestWebHelpers.CreateSitemapBuilder();

            sitemap1.CustomBuilder = sb =>
            {
                sb.AddTopNodeDef(new NodemapDef(
                    "science",
                    "Наука|Научная деятельность",
                    childNodes:
                    [
                        new NodemapDef("grants", "Гранты и конкурсы")
                    ],
                    topPages:
                    [
                        new PagemapDef("labs", "Лаборатории", childPages:
                        [
                            new PagemapDef("ai", "Лаборатория ИИ")
                        ])
                    ]));

                var injectedNode1 = sb.InjectChildNode("science", new NodemapItem("conferences", "Конференции"));
                var scienceNode1 = sb.GetNode("science");
                var injectedPage1 = sb.InjectPageToNode("science", new PagemapItem(
                    new NodemapItem("science", "Наука"), "publications", "Публикации"));

                Assert.True(injectedNode1);
                Assert.True(injectedPage1);
            };

            var ok1 = await sitemap1.InitializeAsync(TestContext.Current.CancellationToken);

            Assert.True(ok1);

            var science1 = sitemap1.GetNode("science");
            Assert.NotNull(science1);
            Assert.Equal("Научная деятельность", science1.Title);
            Assert.Equal("Наука", science1.ShortTitle);
            Assert.True(science1.IsShortTitleUnique);
            Assert.Equal("/science", science1.Path);

            var grants1 = sitemap1.GetNode("grants");
            Assert.NotNull(grants1);
            Assert.Same(science1, grants1.ParentNode);
            Assert.Equal("/grants", grants1.Path);

            var aiPage1 = sitemap1.GetPage("/science/labs/ai");
            Assert.NotNull(aiPage1);
            Assert.Equal("/science/labs/ai", aiPage1.Path);
            Assert.Equal(PagemapTypesEnum.Catalog, aiPage1.ParentPage?.Type);

            Assert.NotNull(sitemap1.GetNode("conferences"));
            Assert.NotNull(sitemap1.GetPage("/science/publications"));
        }


        [Fact]
        public void SetFace_FormatsShortAndTemplateTitlesCorrectly()
        {
            var node1 = new NodemapItem("council", "Ученый совет|{0} университета");
            Assert.Equal("Ученый совет университета", node1.Title);
            Assert.Equal("Ученый совет", node1.ShortTitle);
            Assert.True(node1.IsShortTitleUnique);

            var node2 = new NodemapItem("about", "О проекте");
            Assert.Equal("О проекте", node2.Title);
            Assert.Equal("О проекте", node2.ShortTitle);
            Assert.False(node2.IsShortTitleUnique);
        }


        [Fact]
        public async Task CurrentContext_GetNodesNav_And_GetBreadcrumbs_RespectDisplayAndPassthroughs()
        {
            var sitemap1 = TestWebHelpers.CreateSitemapBuilder();
            sitemap1.CustomBuilder = sb =>
            {
                sb.AddTopNodeDef(new NodemapDef(
                    target: null,
                    face: "Сквозная группа",
                    passthroughs: "menu",
                    childNodes:
                    [
                        new NodemapDef("about", "О нас", display: "menu"),
                        new NodemapDef("secret", "Скрытый раздел", display: "|menu")
                    ]));

                sb.AddTopNodeDef(new NodemapDef(
                    "portal",
                    "Портал",
                    topPages:
                    [
                        new PagemapDef("catalog", "Каталог", hasNoIndex: true, childPages:
                        [
                            new PagemapDef("item", "Карточка элемента")
                        ])
                    ]));
            };

            await sitemap1.InitializeAsync(TestContext.Current.CancellationToken);

            var current1 = TestWebHelpers.CreateCurrentContext(path: "/portal/catalog/item", sitemap: sitemap1);
            current1.Site.Title = "Главная";
            var portalNode1 = sitemap1.GetNode("portal")!;
            var itemPage1 = sitemap1.GetPage("/portal/catalog/item")!;
            current1.Node.MapItem = portalNode1;
            current1.Page.MapItem = itemPage1;

            var menuNodes1 = current1.GetNodesNav(tags: ["menu"]);
            Assert.Contains(menuNodes1, n => n.Title == "О нас");
            Assert.DoesNotContain(menuNodes1, n => n.Title == "Скрытый раздел");
            Assert.DoesNotContain(menuNodes1, n => n.Title == "Сквозная группа");

            var crumbs1 = current1.Breadcrumbs;
            Assert.Equal(4, crumbs1.Count);
            Assert.Equal("Портал", crumbs1[1].Title);
            Assert.Equal("Каталог", crumbs1[2].Title);
            Assert.True(crumbs1[2].IsDisabled);
            Assert.Equal("Карточка элемента", crumbs1[3].Title);
            Assert.True(crumbs1[3].IsActive);
        }


        [Fact]
        public void NavRenderOptions_Resolve_HandlesOptionsStringAndNull()
        {
            var explicit1 = new NavRenderOptions("header,main", maxDepth: 2, useShortTitle: true, cssClass: "nav-pills");
            Assert.Same(explicit1, NavRenderOptions.Resolve(explicit1));

            var fromString1 = NavRenderOptions.Resolve("footer, sitemap");
            Assert.NotNull(fromString1.Tags);
            Assert.Equal(["footer", "sitemap"], fromString1.Tags);
            Assert.Null(fromString1.MaxDepth);
            Assert.True(fromString1.UseShortTitle);

            var fromNull1 = NavRenderOptions.Resolve(null);
            Assert.Null(fromNull1.Tags);
        }

    }

}
