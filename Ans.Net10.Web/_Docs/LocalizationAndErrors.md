# Локализация, обработка ошибок и диагностика

Библиотека `Ans.Net10.Web` обеспечивает единую систему многоязычности (RU/EN), централизованный перехват исключений и статусных кодов HTTP, а также встроенную панель диагностики и управления доступом `SystemHelpers`.

---

## 1. Многоязычность и определение культуры (`AnsLocalizationMiddleware`)

Middleware `AnsLocalizationMiddleware` определяет язык текущего запроса по строгому каскаду приоритетов (от высшего к низшему):

1. **Query-параметр `?lang=...`** — явное переключение языка в URL (например, `?lang=en`).
2. **HTTP-Cookie `.AspNetCore.Culture`** (`AnsLocalizationMiddleware.CULTURE_COOKIE_KEY`) — сохранённый выбор пользователя.
3. **Культура по умолчанию (`DefaultCulture`)** — значение из секции `Ans.Net10.Web` файла `appsettings.json`.

### Белый список культур (`SupportedCultures`)

Если в конфигурации задан массив `SupportedCultures` (например, `["ru", "en"]`), middleware проверяет запрошенный код языка по этому списку. Любые неподдерживаемые значения (например, `?lang=fr`) игнорируются с автоматическим откатом к `DefaultCulture`.

### Локализованные ресурсы (`Ans.Net10.Web.Resources`)

В состав сборки входят строго типизированные `.resx`-ресурсы на русском и английском языках:
* **`Resources.Common`** — стандартные элементы интерфейса и форматирования.
* **`Resources.Errors`** — локализованные описания HTTP-ошибок (`Text_PageNotFound`, `Text_AccessIsDenied`, `Text_BadRequest`, `Text_ServerError`, шаблон `Template_HttpError`).
* **`Resources.SystemHelpers`** — заголовки и подписи системной панели управления.

---

## 2. Централизованная обработка ошибок

### Исключения и статусные коды (`AnsExceptionHandler` и `AnsPageErrorModel`)

Обработка неперехваченных исключений и кодов состояния HTTP (400, 403, 404, 500 и др.) построена вокруг `AnsExceptionHandler` и модели страницы ошибок `AnsPageErrorModel`:

1. **Исключения приложения (`IExceptionHandlerPathFeature`):**
   * Если выброшено типизированное исключение `AnsHttpException` (например, `new AnsHttpException(HttpStatusCode.Forbidden, "...")`), модель автоматически выставляет соответствующий HTTP-статус (`403`) и локализованное сообщение.
   * Для остальных исключений устанавливается код `500` и фиксируется исходный путь запроса (`OriginalPath`) и заголовок `Referer`.
2. **Повторное выполнение для кодов состояния (`IStatusCodeReExecuteFeature`):**
   * При срабатывании `UseStatusCodePagesWithReExecute` модель восстанавливает исходный URL с query-строкой (`OriginalPath + OriginalQueryString`) и поддерживает переопределение кода через `?code=...`.
3. **Прямой вызов страницы ошибок:**
   * При обращении к странице ошибок напрямую без признаков сбоя устанавливается статус `404 Not Found`.

### API-ответы об ошибках (`ApiResultModel` и `Exts_Controller`)

Для контроллеров Web API доступны методы расширения `GetSuccessApiResult(...)` и `GetErrorApiResult(...)`, возвращающие унифицированную модель `ApiResultModel` (`Result`, `Title`, `Params`).

---

## 3. Встроенная система диагностики (`SystemHelpers`)

При подключении `Ans.Net10.Web` в приложении становятся доступны системные страницы и диагностические эндпоинты в области `/Ans/System` (защищённые политиками `SystemHelpers` из `appsettings.json`):

| Раздел / Маршрут | Назначение |
| :--- | :--- |
| **`/Ans/System/Info`** | Сводка о среде выполнения (.NET Runtime, ОС, сборка приложения, активная конфигурация). |
| **`/Ans/System/Console`** | Просмотр последних записей внутреннего кольцевого буфера логов (`AnsMemoryLogStore`) в реальном времени. |
| **`/Ans/System/Compilation`** | Диагностика динамической компиляции `App_Code` и Razor-представлений (статус сборок и ошибки Roslyn). |
| **`/Ans/System/KeyGen`** | Генератор пар «открытый ключ + PBKDF2-хэш» для настройки `SystemHelpers.AccessList` и `ApiKey.Clients`. |
| **`/Ans/System/TestPages`** | Набор тестовых страниц для проверки типографики, адаптивной сетки и компонентов интерфейса. |

---

## 4. Чек-лист переноса 5 существующих статей в `Ans.Net10.Web\_Docs`

После того как вы скопируете 5 готовых файлов из `_Docs\docs\Ans.Net10.Web\` в `Ans.Net10.Web\_Docs\` (и удалите старую папку `_Docs\docs\Ans.Net10.Web\`, чтобы избежать дублирования путей в DocFX):

1. **`MetaData.md`**:
   * В таблице Open Graph в строках `Og_Image` и `Vk_Image` замените упоминание `Meta.DefaultOgImage` / `Meta.DefaultVkImage` из `appsettings.json` на `Current.Site.DefaultOgImage` / `Current.Site.DefaultVkImage` (и удалите последний блок про секцию `Ans.Net10.Web:Meta` в `appsettings.json`, так как эти свойства задаются на `Current.Site`).
   * В примере `Current.Meta.SetCanonical("page=2");` дополните комментарий до полного URL: `https://example.com`.
2. **`Cors.md`**:
   * В JSON-примере `TrustedOrigins` замените дублирующуюся вторую строку `"https://example.ru"` на `"https://example.ru"`.
3. **`NetAccess.md`**:
   * В JSON-примере `SystemHelpers.RequiredPolicy` замените `"ANS_AUTHPOL_ADMINS"` на имя вашей политики авторизации ASP.NET Core (например, `"AdminOnly"`).
4. **`DynamicCompilation.md`** и **`AuthWebApi.md`**:
   * Готовы к переносу без изменений.
