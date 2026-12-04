## Управление SEO-метаданными и Open Graph (`Current.Meta`)

Контейнер `Current.Meta` (класс `MetaData`) предоставляет централизованный API для управления SEO-тегами, директивами поисковых роботов, каноническими ссылками и разметкой социальных сетей (Open Graph, ВКонтакте) в рамках текущего HTTP-запроса.

### Подключение в мастер-шаблоне (Layout)

Для вывода всех сформированных метатегов в секции `<head>` достаточно вызвать метод `Render()`, который возвращает безопасный `HtmlString` с автоматическим HTML-экранированием значений:

```html
<head>
    <meta charset="utf-8" />
    <title>@Current.BrowserTitleHtml</title>
    @Current.Meta.Render()
</head>
```

---

### Основные SEO-свойства

| Свойство | Генерируемый тег | Описание |
| :--- | :--- | :--- |
| `Description` | `<meta name="description" ...>` | Краткое описание страницы. Также автоматически наследуется в `og:description`, если `Og_Description` не задан явно. |
| `Keywords` | `<meta name="keywords" ...>` | Ключевые слова страницы. |
| `ThemeColor` | `<meta name="theme-color" ...>` | Цвет верхней панели браузера на мобильных устройствах (например, `"#0d6efd"`). |
| `ColorScheme` | `<meta name="color-scheme" ...>` | Поддерживаемые цветовые схемы интерфейса (например, `"light dark"`, `"only light"`). |
| `FormatDetection` | `<meta name="format-detection" ...>` | Политика распознавания форматов данных мобильными браузерами (например, `"telephone=no"`). |
| `Referrer` | `<meta name="referrer" ...>` | Политика передачи HTTP-заголовка `Referer` при переходах со страницы. |

#### Вспомогательные методы
* `DisableTelephoneDetection()` — устанавливает `FormatDetection = "telephone=no"`, предотвращая превращение артикулов, кодов и индексов в кликабельные телефонные номера на мобильных устройствах.

---

### Управление индексацией (`Robots` и `IsRobotsOff`)

Управление директивой `<meta name="robots">` строится вокруг булева свойства `IsRobotsOff` и строкового свойства `Robots` по принципу приоритета последнего присваивания:

* **`IsRobotsOff`** (`bool`): первичный флаг запрета индексации и перехода по ссылкам.
  * При установке `IsRobotsOff = true` свойство `Robots` принимает значение `"noindex, nofollow"`, а автогенерация канонического URL отключается.
  * При сбросе `IsRobotsOff = false` директива очищается (`Robots` становится `null`).
* **`Robots`** (`string?`): произвольная директива для поисковых роботов (например, `"index, follow"`, `"noarchive"`).
  * При передаче комбинации директив `noindex` и `nofollow` в любом порядке и регистре (например, `"noindex,nofollow"` или `"NOFOLLOW, noindex"`) свойство `IsRobotsOff` автоматически устанавливается в `true`, а вывод нормализуется к `"noindex, nofollow"`.
  * При установке любого другого значения `IsRobotsOff` сбрасывается в `false`.
* **`RobotsOff()`**: метод-сокращение, эквивалентный вызову `IsRobotsOff = true`.

```csharp
// Запретить индексацию (например, на странице поиска или в личном кабинете)
Current.Meta.RobotsOff();

// Или задать кастомную политику
Current.Meta.Robots = "noindex, follow";
```

---

### Канонические ссылки (`Canonical`)

По умолчанию `MetaData` автоматически генерирует тег `<link rel="canonical">` на основе чистого URL текущего запроса (без query-параметров), если выполняются все три условия:
1. `UseAutoCanonical == true` (значение по умолчанию);
2. Страница открыта для индексации (`IsRobotsOff == false`);
3. HTTP-статус ответа равен `200 OK`.

#### Свойства и методы управления
* **`UseAutoCanonical`** (`bool`): включает или отключает автоматическую генерацию канонического тега.
* **`CanonicalUrl`** (`string?`): явный канонический URL-адрес (имеет приоритет над автогенерацией).
* **`SetCanonical(string? queryString = null)`**: формирует `CanonicalUrl` на базе текущего пути с сохранением значимых параметров пагинации или фильтрации.
* **`CanonicalOff()`**: полностью отключает вывод тега `rel="canonical"` (`UseAutoCanonical = false`, `CanonicalUrl = null`).

```csharp
// Сформировать canonical с учетом значимого параметра страницы: https://example.com
Current.Meta.SetCanonical("page=2");

// Полностью убрать тег canonical со страницы
Current.Meta.CanonicalOff();
```

---

### Open Graph и ВКонтакте

Большинство тегов Open Graph имеют интеллектуальные значения по умолчанию, поэтому базовую разметку для соцсетей и мессенджеров библиотека формирует автоматически:

| Свойство | Тег | Поведение по умолчанию |
| :--- | :--- | :--- |
| `Og_SiteName` | `og:site_name` | Берется из заголовка сайта (`Current.Site.Title`). |
| `Og_Title` | `og:title` | Вычисляется по цепочке: `Current.Page.Title` $\rightarrow$ `Current.Node.Title` $\rightarrow$ `Current.Site.Title`. |
| `Og_Description` | `og:description` | Наследует значение `Description`. |
| `Og_Url` | `og:url` | Наследует вычисленный `CanonicalUrl`, иначе берет `Current.Request.AbsoluteUrl`. |
| `Og_Type` | `og:type` | По умолчанию `"website"`. |
| `Og_Image` | `og:image` | Поддерживает семантические префиксы (`site:`, `node:`, `page:`). Если не задан, используется `Meta.DefaultOgImage` из конфигурации `appsettings.json`. |
| `Og_ImageWidth` | `og:image:width` | Ширина изображения в пикселях. Для изображения по умолчанию берется `Meta.DefaultOgImageWidth` (по умолчанию `1200`). |
| `Og_ImageHeight` | `og:image:height` | Высота изображения в пикселях. Для изображения по умолчанию берется `Meta.DefaultOgImageHeight` (по умолчанию `630`). |
| `Vk_Image` | `vk:image` | Специализированное превью для ВКонтакте (пропорция ~2.2:1, например, 1074×480). Поддерживает префиксы ресурсов и фолбэк на `Meta.DefaultVkImage`. |

> **Примечание по изображениям:** Все относительные пути и семантические префиксы (`site:images/cover.jpg`, `node:banner.png`, `page:photo.jpg`) автоматически преобразуются в полные абсолютные URL с указанием схемы и домена, как того требуют спецификации Open Graph и ВКонтакте.

---

### Метаданные статей (`Article`)

Для новостных публикаций, блогов и аналитических материалов предусмотрен набор свойств протокола `article:*` и удобный метод инициализации `SetArticle(...)`:

* **`Article_PublishedTime`** (`DateTimeOffset?`) $\rightarrow$ `article:published_time` (в формате ISO 8601)
* **`Article_ModifiedTime`** (`DateTimeOffset?`) $\rightarrow$ `article:modified_time` (в формате ISO 8601)
* **`Article_Section`** (`string?`) $\rightarrow$ `article:section` (рубрика или раздел)
* **`Article_Tags`** (`string[]?`) $\rightarrow$ набор тегов `article:tag`

```csharp
Current.Meta.Description = "Обзор ключевых возможностей новой версии платформы.";
Current.Meta.Og_Image = "page:preview.jpg";
Current.Meta.Og_ImageWidth = 1200;
Current.Meta.Og_ImageHeight = 630;

Current.Meta.SetArticle(
    publishedTime: model.PublishedAt,
    modifiedTime: model.UpdatedAt,
    section: "Технологии",
    tags: ["C# 14", ".NET 10", "SEO"]);
```

---

### Глобальная конфигурация (`appsettings.json`)

Изображения по умолчанию для всего сайта задаются в секции `Ans.Net10.Web:Meta`:

```json
{
  "Ans.Net10.Web": {
    "Meta": {
      "DefaultOgImage": "site:images/og-default.jpg",
      "DefaultOgImageWidth": 1200,
      "DefaultOgImageHeight": 630,
      "DefaultVkImage": "site:images/vk-default.jpg"
    }
  }
}
```
