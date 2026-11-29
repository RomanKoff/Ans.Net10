// rev 2026-11-29

namespace Ans.Net10.Web.Areas.Ans
{

    public sealed class Ans_SitemapContributor
        : ISitemapContributor
    {

        /// <inheritdoc />
        public void ConfigureSitemap(
            SitemapBuilder sitemap)
        {
            ArgumentNullException.ThrowIfNull(sitemap);

            sitemap.AddTopNodeDef(
                new NodemapDef("ans", "Ans.Net10.Web", display: "none", passthroughs: "|all", topPages:
                [
                    new PagemapDef("system", "Система", childPages:
                    [
                        new PagemapDef("info", "Информация о системе"),
                        new PagemapDef("testpages", "Тестирование состояния страниц узлов сайта в структуре Views/Nodes"),
                        new PagemapDef("console", "Output приложения"),
                        new PagemapDef("compilation", "Агрегатор Dynamic Compilation"),
                        new PagemapDef("keygen", "Генератор персональных ключей и PBKDF2-хэшей доступа")
                    ])
                ])
            );
        }

    }

}
