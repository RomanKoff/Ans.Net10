# Карта сайта и навигация (`Sitemap`)

Подсистема **Sitemap** в `Ans.Net10.Web` обеспечивает декларативное и программное построение иерархии разделов (**узлов** `NodemapItem`) и **страниц** (`PagemapItem`), автоматическое сопоставление входящих HTTP-запросов с картой сайта, генерацию навигационных меню и хлебных крошек (`Breadcrumbs`).

---

## 1. Архитектура графа

Карта сайта состоит из двух связанных уровней:
* **Узлы (`NodemapItem`)** — крупные тематические разделы сайта (например, `science`, `news`, `about`), которые могут образовывать многоуровневое дерево (`ParentNode` / `ChildNodes`) и иметь собственный каталог статических ресурсов (`/content/{node}`).
* **Страницы (`PagemapItem`)** — конкретные страницы внутри узла (`ParentNode`), также поддерживающие иерархическую вложенность (`ParentPage` / `ChildPages`).

### Типы элементов

| Перечисление | Значения | Описание |
| :--- | :--- | :--- |
| **`NodemapTypesEnum`** | `Item`, `Group`, `External` | Обычный раздел, логическая группа-контейнер без собственного URL или внешняя ссылка. |
| **`PagemapTypesEnum`** | `Item`, `Catalog`, `External` | Обычная страница, страница-каталог (имеющая дочерние страницы) или внешняя ссылка. |

### Формат заголовков (`Title` и `ShortTitle`)

При описании элемента (в XML или через `NodemapDef` / `PagemapDef`) заголовок можно задать в формате `"Краткое название|Полное название"`:
* До разделителя `|` записывается `ShortTitle` (используется в компактных меню и хлебных крошках).
* После разделителя `|` записывается полный `Title` (используется в заголовке страницы `<h1>` и `<title>` браузера).
* Если разделитель не указан, оба свойства получают одинаковое значение, а флаг `IsShortTitleUnique` остаётся `false`.

---

## 2. Декларативное описание в XML

Структура узлов и страниц описывается в XML-файлах по схемам `MapNodes.xsd` и `MapPages.xsd` (находятся в `Ans.Net10.Web\_Docs\`).

### Пример карты узлов (`map-nodes.xml`)

```xml
<?xml version="1.0" encoding="utf-8"?>
<nodes xmlns="urn:ans:net10:web:map-nodes">
    <item target="-index" face="Главная" />
    <item target="science" face="Наука|Научная деятельность" display="menu,sitemap">
        <item target="grants" face="Гранты и конкурсы" />
        <item target="labs" face="Лаборатории" />
    </item>
    <item target="system" face="Служебный раздел" passthroughs="admin-menu" />
</nodes>
```

### Пример карты страниц (`map-pages.xml`)

```xml
<?xml version="1.0" encoding="utf-8"?>
<pages xmlns="urn:ans:net10:web:map-pages">
    <item target="catalog" face="Каталог" hasNoIndex="true">
        <item target="item" face="Карточка элемента" />
    </item>
    <item target="archive" face="Архив новостей" display="sidebar" />
</pages>
```

---

## 3. Программное расширение (`ISitemapContributor` и `CustomBuilder`)

Граф карты сайта собирается при запуске приложения в `SitemapBuilder.InitializeAsync()`, после чего замораживается в потокобезопасные `FrozenDictionary` для быстрого чтения без блокировок. Изменять структуру можно двумя способами:

### Через `CustomBuilder` в `Program.cs`

```csharp
await app1.Use_AnsNet10WebAsync(sitemap =>
{
    sitemap.AddTopNodeDef(new NodemapDef(
        target: "portal",
        face: "Портал|Корпоративный портал",
        display: "menu",
        childNodes:
        [
            new NodemapDef("docs", "Документы")
        ],
        topPages:
        [
            new PagemapDef("contacts", "Контакты")
        ]));

    sitemap.InjectChildNode("science", new NodemapItem("conferences", "Конференции"));
});
```

### Через реализацию `ISitemapContributor`

Для модульного добавления разделов из разных сборок зарегистрируйте реализацию `ISitemapContributor` в DI-контейнере:

```csharp
public sealed class NewsSitemapContributor : ISitemapContributor
{
    public int Order => 100;

    public Task ContributeAsync(SitemapBuilder builder, CancellationToken cancellationToken)
    {
        builder.InjectPageToNode("news", new PagemapItem(
            builder.GetNode("news")!, "digest", "Еженедельный дайджест"));
        return Task.CompletedTask;
    }
}
```

---

## 4. Система тегов видимости (`display`) и сквозного прохода (`passthroughs`)

Элементы карты поддерживают фильтрацию по тегам контекста (например, `"menu"`, `"footer"`, `"sitemap"`):

* **`display`** — список тегов через запятую или точку с запятой, при которых элемент отображается в меню.
  * Если `display` не задан (`null`), элемент виден по умолчанию.
  * В навигационных методах можно передавать белые и чёрные списки тегов (`"menu"` — показать только с тегом `menu`, `"!hidden"` — скрыть элементы с тегом `hidden`).
* **`passthroughs`** — теги сквозного прохода: при совпадении тега сам узел-контейнер не отображается как пункт меню, а его дочерние элементы поднимаются на уровень выше.

---

## 5. Навигация и хлебные крошки в представлениях

Middleware `AnsSitemapProfilerMiddleware` автоматически сопоставляет URL входящего запроса с `SitemapBuilder` и заполняет `Current.Node.MapItem` и `Current.Page.MapItem`.

### Получение меню и хлебных крошек

```csharp
// Получить узлы верхнего уровня для главного меню
var mainMenu1 = Current.GetNodesNav(new NavRenderOptions(
    tags: "menu",
    maxDepth: 2,
    useShortTitle: true));

// Получить автоматическую цепочку хлебных крошек (Site -> Node -> Page)
var breadcrumbs1 = Current.Breadcrumbs;
```

### Встроенные частичные представления (`Areas/Ans/Helpers`)

В библиотеку включены готовые Razor-хелперы для рендеринга навигации на базе Bootstrap 5:
* `Breadcrumbs.cshtml` — хлебные крошки (`Current.Breadcrumbs`).
* `NodesNavbar.cshtml` / `PagesNavbar.cshtml` — горизонтальные панели навигации.
* `PagesAccordion.cshtml` / `PagesTabs.cshtml` / `PagesTree.cshtml` — аккордеоны, вкладки и древовидное меню страниц раздела.
* `SubNodes.cshtml` / `SubnodesCards.cshtml` / `SubPages.cshtml` — списки и карточки дочерних разделов и страниц.
