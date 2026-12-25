# Ans.Net10.Web

Инфраструктурная библиотека для построения веб-порталов, корпоративных сайтов и защищённых REST API на базе **ASP.NET Core (.NET 10)** и **C# 14**.

---

## Быстрый старт

### 1. Подключение портала (MVC + Razor Pages + Sitemap)

В файле `Program.cs` зарегистрируйте сервисы и конвейер обработки запросов с помощью методов расширения `Add_AnsNet10Web()` и `Use_AnsNet10WebAsync()`:

```csharp
using Ans.Net10.Web;

var builder1 = WebApplication.CreateBuilder(args);
builder1.Add_AnsNet10Web();

var app1 = builder1.Build();
await app1.Use_AnsNet10WebAsync();
await app1.RunAsync();
```

### 2. Подключение Web API / АРМ (с аутентификацией по API-ключам и OpenAPI/Scalar)

Для сервисов без пользовательского веб-интерфейса используйте облегчённый профиль:

```csharp
using Ans.Net10.Web;

var builder1 = WebApplication.CreateBuilder(args);
builder1.Add_AnsNet10WebArm();

var app1 = builder1.Build();
await app1.Use_AnsNet10WebArmAsync();
await app1.RunAsync();
```

### 3. Базовая секция в `appsettings.json`

Минимально обязательным параметром является `DefaultCulture`:

```json
{
  "Ans.Net10.Web": {
    "DefaultCulture": "ru",
    "UseDeveloperMode": false,
    "Errors": {
      "RedirectUrl": "/Ans/Errors"
    }
  }
}
```

---

## Ключевые подсистемы

| Раздел | Описание |
| :--- | :--- |
| **[Контекст запроса и архитектура](GettingStarted.md)** | Валидация старта, конвейер middleware и единый контекст запроса `Current` (`Site`, `Node`, `Page`, `Meta`, `Network`, `QueryString`, `Cache`). |
| **[Полный справочник конфигурации](Configuration.md)** | Эталонный `appsettings.json` и описание всех 17 секций `LibWebOptions`. |
| **[Карта сайта и навигация](Sitemap.md)** | Декларативное описание разделов (`MapNodes.xsd`, `MapPages.xsd`), программные инъекции, теги видимости и хлебные крошки. |
| **[Tag Helpers и HTML-билдеры](TagHelpersAndHtml.md)** | Пагинация `<ans-pagination>`, умные ссылки `<a>` и `<img>`, контейнеры с проверкой подсетей, `TagBuilderExt` и `TagStyler`. |
| **[Формы, валидация и CRUD](FormsAndCrud.md)** | Автоматическая валидация моделей (`AnsFormsValidationFilter`), базовые CRUD-контроллеры и постраничная выборка. |
| **[SEO-метаданные и Open Graph](MetaData.md)** | Управление тегами `<meta>`, директивами `robots`, `canonical`, Open Graph и разметкой ВКонтакте через `Current.Meta`. |
| **[Динамическая компиляция](DynamicCompilation.md)** | Рантайм-сборка `App_Code` и представлений `.cshtml` на базе Roslyn с горячей выгрузкой сборок. |
| **[Сетевой доступ и обратный прокси](NetAccess.md)** | Фильтрация по IPv4/IPv6 CIDR-подсетям, заголовки `X-Forwarded-*` и защита системных страниц `SystemHelpers`. |
| **[Настройка CORS](Cors.md)** | Профили междоменных запросов для контроллеров, Minimal API и статических файлов. |
| **[Аутентификация Web API](AuthWebApi.md)** | Защита API по персональным ключам (`X-Api-Key`), хэширование PBKDF2 и защита от перебора. |
| **[Локализация, ошибки и диагностика](LocalizationAndErrors.md)** | Каскадное определение культуры, перехват исключений `AnsExceptionHandler`, локализованные ресурсы и консоль `SystemHelpers`. |
