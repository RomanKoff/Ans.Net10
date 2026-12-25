# Конфигурация и контекст запроса (`CurrentContext`)

Библиотека `Ans.Net10.Web` строится вокруг строгой валидации конфигурации при старте (`LibWebOptions`) и единого scoped-сервиса `CurrentContext`, объединяющего данные текущего HTTP-запроса, иерархию карты сайта и инфраструктурные хелперы.

---

## 1. Конфигурация (`LibWebOptions`)

Все настройки библиотеки считываются из секции `"Ans.Net10.Web"` файла `appsettings.json` и проверяются методом `LibWebOptions.Test()` при запуске приложения (fail-fast).

```json
{
  "Ans.Net10.Web": {
    "DefaultCulture": "ru",
    "SupportedCultures": [ "ru", "en" ],
    "UseDeveloperMode": false,
    "Errors": {
      "RedirectUrl": "/Ans/Errors"
    },
    "Proxy": {
      "UseForwardedHeaders": true,
      "KnownProxies": "127.0.0.1",
      "ForwardLimit": 1
    },
    "DynamicCompilation": {
      "Enabled": false,
      "AppCodePath": "App_Code"
    }
  }
}
```

### Обязательные проверки при старте (`LibWebOptions.Test()`)

1. **`DefaultCulture`** должен быть указан явно (например, `"ru"`).
2. Если в `SystemHelpers.AllowedSubnet` или `ApiKey.AllowedSubnet` задано ограничение по подсети и выключен `UseDeveloperMode`, обязан быть включён `Proxy.UseForwardedHeaders: true` (защита от спуфинга IP за обратным прокси).
3. Если включён `Serilog.Enabled`, проверяется корректность значения `Serilog.MinimumLevel`.
4. Для профилей CORS `ALLOW TRUSTED` и `ALLOW CREDENTIALS` требуется непустой список `Cors.TrustedOrigins`.

---

## 2. Единый контекст запроса (`CurrentContext`)

Сервис `CurrentContext` регистрируется со временем жизни `Scoped` и доступен в Razor-представлениях через `@inject CurrentContext Current` (встроен в базовый класс представлений и `_ViewImports` области `Ans`).

### Профили иерархии (`Site`, `Node`, `Page`)

| Профиль | Назначение | Основные свойства и методы |
| :--- | :--- | :--- |
| **`Current.Site`** | Уровень всего веб-приложения | `Title`, `ShortTitle`, `Url`, `ResUrl` (`/content`), `ContainerClasses`, `DefaultOgImage`, `DefaultVkImage`. |
| **`Current.Node`** | Текущий раздел (узел `NodemapItem`) | `MapItem`, `Title`, `ShortTitle`, `Url`, `ResUrl` (`/content/{node}`), `Parents`, `ContainerClasses`. |
| **`Current.Page`** | Текущая страница (`PagemapItem`) | `MapItem`, `Title`, `ShortTitle`, `Url`, `ResUrl` (`/content/{node}/{page}`), `Parents`, `ContainerClasses`. |

При присваивании `Current.Node.MapItem` или `Current.Page.MapItem` автоматически вычисляются заголовки, URL-адреса и цепочка родительских элементов `Parents`.

### Данные запроса и метаданные

* **`Current.Request`** (`RequestData`) — нормализованные сведения о текущем запросе: `RelativeUrl`, `AbsoluteUrl`, `BaseUrl`, `QueryString`, `IsAjaxRequest`.
* **`Current.Host`** (`HostData`) — параметры хоста и виртуального пути приложения (`PathBase`).
* **`Current.Meta`** (`MetaData`) — управление SEO-тегами, `robots`, `canonical`, Open Graph и ВКонтакте (см. [Управление SEO-метаданными](MetaData.md)).
* **`Current.BrowserTitleHtml`** — автоматически собранный заголовок вкладки браузера (`Страница — Раздел — Сайт`).

### Встроенные сервисы контекста

| Свойство | Класс | Назначение |
| :--- | :--- | :--- |
| **`Current.Network`** | `NetworkService` | Определение IP клиента и проверка принадлежности к группам `IsAdmin`, `IsSafe`, `IsAllow`, `IsDeny`. |
| **`Current.QueryString`** | `QueryStringService` | Безопасное чтение и модификация параметров URL (`GetHelper()`), генерация кнопок сортировки `GetSortingButton()`. |
| **`Current.Cache`** | `CacheService` | Обёртка над `HybridCache` для кэширования данных в рамках приложения. |
| **`Current.Cookies`** | `CookiesService` | Чтение и запись HTTP-кук с поддержкой опций безопасности. |
| **`Current.Send`** | `SendService` | Отправка электронных писем через `IMailerService` с рендерингом Razor-шаблонов в HTML. |
| **`Current.WebApi`** | `WebApiService` | Типизированный HTTP-клиент для обращения к внешним REST API. |

### Умная резолюция URL (`GetSmartUrl`)

Метод `Current.GetSmartUrl(string? url)` поддерживает семантические префиксы с автоматическим учётом виртуального пути приложения (`PathBase`):

```csharp
Current.GetSmartUrl("site:about");        // "/about" (или "/portal/about" при PathBase="/portal")
Current.GetSmartUrl("node:archive");      // "/science/archive"
Current.GetSmartUrl("page:2026");         // "/science/grants/2026"
Current.GetSmartUrl("site-res:logo.svg"); // "/content/logo.svg"
Current.GetSmartUrl("node-res:doc.pdf");  // "/content/science/doc.pdf"
Current.GetSmartUrl("page-res:img.jpg");  // "/content/science/grants/img.jpg"
```
