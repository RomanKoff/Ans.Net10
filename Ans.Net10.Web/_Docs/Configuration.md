# Полный справочник конфигурации (`LibWebOptions`)

Все параметры библиотеки `Ans.Net10.Web` задаются в секции `"Ans.Net10.Web"` файла `appsettings.json` и проходят обязательную проверку методом `LibWebOptions.Test()` при старте приложения (принцип *fail-fast*).

---

## Эталонный `appsettings.json`

Ниже приведён полный шаблон конфигурации со всеми доступными секциями и значениями по умолчанию:

```jsonc
{
    "Kestrel": {
        "Endpoints": {
            "Http": {
                "Url": "http://127.0.0.1:5001"
            }
        }
    },

    "Ans.Net10.Web": {

        "AppName": "MyPortal",
        "AppTitle": "Официальный портал организации",

        "CustomHomeUrl": null,

        "DefaultCulture": "ru", // --- ОБЯЗАТЕЛЬНЫЙ ---
        "DefaultLayout": "/Areas/Ans/Layouts/Default.cshtml",
        "DefaultContainerClasses": "container",
        "DefaultRegionPhoneCode": "7812",

        "SystemLayout": "/Areas/Ans/Layouts/System.cshtml",

        "UseDeveloperMode": false,
        "UseSession": false,

        "Mimetypes": [
            ".webp|image/webp",
            ".avif|image/avif"
        ],

        "Routes": null,

        "SystemHelpers": {
            "ConsoleApiUrl": "/api-ans/console",       // --- "" отключает эндпоинт ---
            "CompileApiUrl": "/api-ans/compile",       // --- "" отключает эндпоинт ---
            "SystemAccessApiUrl": "/api-ans/access", // --- "" отключает эндпоинт ---
            "AllowedSubnet": "Admin", // --- "Admin", "Safe", "Allow" или null ---
            "RequiredPolicy": "AnsAdmins", // --- имя политики авторизации ASP.NET Core или null ---
            "AccessList": {
                "admin": "соль.хэш_сгенерированный_в_KeyGen"
            },
            "CookieLifetimeHours": 8,
            "AllowInDeveloperMode": true,
            "KeyGenMaxPerWindow": 3,
            "KeyGenWindowMinutes": 10,
            "LoginMaxFailedAttemptsPerIp": 5,
            "LoginMaxFailedAttemptsPerUser": 10,
            "LoginBlockDurationMinutes": 10
        },

        "Errors": {
            "RazorPageErrorsPath": "/Ans/Errors",
            "Layout": null,
            "Picture400": "site:images/errors/400.svg",
            "Picture403": "site:images/errors/403.svg",
            "Picture404": "site:images/errors/404.svg",
            "Picture500": "site:images/errors/500.svg"
        },

        "Serilog": {
            "Enabled": true,
            "Path": "../_LOGS",
            "MinimumLevel": "Warning", // --- "Debug", "Information", "Warning", "Error", "Fatal" ---
            "MemoryBufferCapacity": 1000,
            "ExcludePaths": [ "/Ans/System/Console" ],
            "RetainedDays": 30
        },

        "Scalar": { // --- ОПЦИОНАЛЬНЫЙ (OpenAPI + UI Scalar) ---
            "Enabled": false,
            "Title": null,
            "RoutePrefix": "/scalar",
            "OnlyInDeveloperMode": false,
            "ShowOperationId": true
        },

        "DataProtection": {
            "Path": "../_DP",
            "CertificatePath": null,
            "CertificatePassword": null
        },

        "Proxy": { // --- ОБЯЗАТЕЛЬНЫЙ при использовании AllowedSubnet при UseDeveloperMode=false ---
            "UseForwardedHeaders": true,
            "KnownProxies": "127.0.0.1",
            "ForwardLimit": 1
        },

        "ApiKey": { // --- ОПЦИОНАЛЬНЫЙ ---
            "HeaderName": "X-Api-Key",
            "Clients": { // --- ОБЯЗАТЕЛЬНЫЙ, если задана секция "ApiKey" ---
                "PortalClient": "соль.хэш_сгенерированный_в_KeyGen",
                "UserIvanov": "соль.хэш_сгенерированный_в_KeyGen"
            },
            "AllowedSubnet": "Safe", // --- "Admin", "Safe", "Allow" или null ---
            "AllowInDeveloperMode": false,
            "MaxFailedAttemptsPerIp": 10,
            "BlockDurationMinutes": 10,
            "CacheDurationMinutes": 10
        },

        "Meta": {
            "DefaultOgImage": "site:images/og-default.jpg",
            "DefaultOgImageWidth": 1200,
            "DefaultOgImageHeight": 630,
            "DefaultVkImage": "site:images/vk-default.jpg"
        },

        "DynamicCompilation": { // --- ОПЦИОНАЛЬНЫЙ ---
            "Enabled": false,
            "AdditionalUsings": [ "Namespace1" ],
            "AutoResetThreshold": 100,
            "WarmupOnStartup": true,
            "IdleDefragmentMinutes": 5
        },

        "Cors": { // --- ОПЦИОНАЛЬНЫЙ (по умолчанию глобальный CORS отключен) ---
            "Profile": "ALLOW CREDENTIALS", // --- "ALLOW ALL", "ALLOW LOCAL", "ALLOW TRUSTED", "ALLOW CREDENTIALS", "ALLOW READ ONLY" ---
            "LocalOrigins": [
                "http://localhost:3000",
                "http://localhost:5173"
            ],
            "TrustedOrigins": [
                "https://example.ru",
                "https://example.ru"
            ]
        },

        "Subnets": { // --- ОПЦИОНАЛЬНЫЙ ---
            "Admin": "10.10.0.0/24",
            "Safe": "192.168.0.0/16",
            "Unsafe": null,
            "Allow": null,
            "Deny": null
        },

        "MailService": { // --- ОПЦИОНАЛЬНЫЙ ---
            "SmtpServer": "smtp.example.ru", // --- ОБЯЗАТЕЛЬНЫЙ, если задана секция "MailService" ---
            "SmtpPort": 465,
            "SmtpUseSsl": true,
            "SmtpUsername": "noreply@example.ru", // --- ОБЯЗАТЕЛЬНЫЙ, если задана секция "MailService" ---
            "SmtpPassword": "your-smtp-password", // --- ОБЯЗАТЕЛЬНЫЙ, если задана секция "MailService" ---
            "DefaultFromAddress": "noreply@example.ru", // --- ОБЯЗАТЕЛЬНЫЙ, если задана секция "MailService" ---
            "DefaultFromTitle": "Портал организации",
            "DebugCc": null
        },

        "PuppeteerSharpService": { // --- ОПЦИОНАЛЬНЫЙ ---
            "AppPath": "../chromium", // --- ОБЯЗАТЕЛЬНЫЙ, если задана секция "PuppeteerSharpService" ---
            "ExecutablePath": null,
            "NoSandbox": false,
            "MaxConcurrentPages": 4
        }

    },

    "AllowedHosts": "*"
}
```

---

## Корневые параметры (`LibWebOptions`)

| Параметр | Тип | По умолчанию | Описание |
| :--- | :--- | :--- | :--- |
| **`DefaultCulture`** | `string` | `""` | **Обязательный.** Основная культура приложения (`"ru"`, `"en"`). |
| **`AppName`** | `string?` | `null` | Системное имя приложения (если `null` — определяется по имени входной сборки). |
| **`AppTitle`** | `string?` | `null` | Отображаемый заголовок портала (используется в `Current.Site.Title`). |
| **`CustomHomeUrl`** | `string?` | `null` | Переопределение URL главной страницы сайта. |
| **`DefaultLayout`** | `string` | `"/Areas/Ans/Layouts/Default.cshtml"` | Путь к основному мастер-шаблону разметки (Layout). |
| **`SystemLayout`** | `string?` | `"/Areas/Ans/Layouts/System.cshtml"` | Путь к системному шаблону разметки (для страниц ошибок и панели управления). |
| **`DefaultContainerClasses`** | `string` | `"container"` | CSS-классы главного контейнера страниц по умолчанию. |
| **`DefaultRegionPhoneCode`** | `string` | `"7812"` | Телефонный код региона без `+` для форматирования номеров. |
| **`UseDeveloperMode`** | `bool` | `false` | Включает расширенную диагностику и послабления проверок для локальной разработки. |
| **`UseSession`** | `bool` | `false` | Активирует серверные сессии ASP.NET Core (`ISession`). |
| **`Mimetypes`** | `string[]?` | `null` | Дополнительные сопоставления расширений и MIME-типов для раздачи статики (`".ext|mime/type"`). |
| **`Routes`** | `string[]?` | `null` | Пользовательские шаблоны маршрутизации MVC. |

---

## Подробное описание вложенных секций

### 1. `SystemHelpers` — системная панель и защита административных API
* **Маршруты API:** `ConsoleApiUrl` (`"/api-ans/console"`), `CompileApiUrl` (`"/api-ans/compile"`), `SystemAccessApiUrl` (`"/api-ans/access"`). Передача пустой строки `""` полностью отключает регистрацию соответствующего эндпоинта.
* **Авторизация:** доступ предоставляется при выполнении любого из условий:
  * запрос из разрешённой группы подсетей (`AllowedSubnet`: `"Admin"`, `"Safe"` или `"Allow"`);
  * соответствие политике ASP.NET Core (`RequiredPolicy`);
  * вход по персональному ключу из словаря `AccessList` (`"логин": "соль.хэш"`).
* **Защита от перебора:** параметры `KeyGenMaxPerWindow` (≥ 1), `KeyGenWindowMinutes` (≥ 1), `LoginMaxFailedAttemptsPerIp` (≥ 1), `LoginMaxFailedAttemptsPerUser` (≥ 1), `LoginBlockDurationMinutes` (≥ 1) и время жизни сессионной куки `CookieLifetimeHours` (≥ 1).

### 2. `Errors` — страницы ошибок и статусных кодов
* **`RazorPageErrorsPath`** (`"/Ans/Errors"`) — маршрут единой страницы обработки исключений (`500`) и статусных кодов (`400`, `403`, `404`).
* **`Layout`** — переопределение мастер-шаблона для страницы ошибок.
* **`Picture400` / `Picture403` / `Picture404` / `Picture500`** — иллюстрации для кодов ошибок (поддерживают семантические префиксы `site:`, `node:`, `page:`).

### 3. `Serilog` — файловое и оперативное логирование
* **`Enabled`** (`true`) — автоматическая настройка Serilog при старте.
* **`Path`** (`"../_LOGS"`) — каталог хранения журналов.
* **`MinimumLevel`** (`"Warning"`) — минимальный уровень (`Debug`, `Information`, `Warning`, `Error`, `Fatal`).
* **`MemoryBufferCapacity`** (`1000`) — размер кольцевого буфера в ОЗУ для просмотра логов в `/Ans/System/Console` (`<= 0` отключает буфер).
* **`ExcludePaths`** (`["/Ans/System/Console"]`) — пути, исключаемые из записи в буфер консоли.
* **`RetainedDays`** (`30`) — срок хранения файлов логов в днях (`0` — бессрочно).

### 4. `Scalar` — документация OpenAPI и UI Scalar
* **`Enabled`** (`false`) — публикация спецификации OpenAPI и интерактивного интерфейса Scalar.
* **`Title`** — заголовок документации (по умолчанию берётся `AppTitle` или `AppName`).
* **`RoutePrefix`** (`"/scalar"`) — префикс маршрута UI.
* **`OnlyInDeveloperMode`** (`false`) — ограничивать доступность документации только режимом `UseDeveloperMode: true`.
* **`ShowOperationId`** (`true`) — отображать идентификаторы операций `operationId`.

### 5. `DataProtection` — шифрование ключей ASP.NET Core
* **`Path`** (`"../_DP"`) — каталог для хранения ключей защиты данных (куки, антифорджери-токены).
* **`CertificatePath` / `CertificatePassword`** — путь и пароль к X.509-сертификату (`.pfx`) для шифрования ключей на диске (рекомендуется в Production).

### 6. `Proxy` — работа за обратным прокси (Nginx / IIS / YARP)
* **`UseForwardedHeaders`** (`false`) — обязателен (`true`) при использовании `AllowedSubnet` в `SystemHelpers` или `ApiKey`, если `UseDeveloperMode: false`.
* **`KnownProxies`** — список доверенных IP/CIDR прокси-серверов через `;` (если `null` — доверяется только Loopback).
* **`ForwardLimit`** (`1`) — максимальное число промежуточных прокси в цепочке `X-Forwarded-*` (≥ 1).

### 7. `ApiKey`, `Cors` и `Subnets` — сетевая безопасность и API
Подробно описаны в профильных руководствах:
* [Аутентификация Web API по API-ключам](AuthWebApi.md) (`ApiKey`)
* [Настройка CORS](Cors.md) (`Cors`)
* [Сетевой доступ, IP-подсети и обратный прокси](NetAccess.md) (`Subnets`)

### 8. `Meta` и `DynamicCompilation` — SEO и рантайм-компиляция
Подробно описаны в профильных руководствах:
* [Управление SEO-метаданными и Open Graph](MetaData.md) (`Meta`)
* [Динамическая компиляция кода и представлений](DynamicCompilation.md) (`DynamicCompilation`)

### 9. `MailService` — отправка электронной почты (SMTP)
При наличии секции обязательны параметры **`SmtpServer`**, **`SmtpUsername`**, **`SmtpPassword`** и **`DefaultFromAddress`**. Дополнительно настраиваются `SmtpPort`, `SmtpUseSsl`, `DefaultFromTitle` и `DebugCc` (адрес для дублирования писем при отладке).

### 10. `PuppeteerSharpService` — генерация PDF и скриншотов через Chromium
При наличии секции обязателен параметр **`AppPath`** (каталог загрузки браузера). Опционально задаются `ExecutablePath` (путь к предустановленному браузеру), `NoSandbox` (для Linux/Docker-контейнеров) и `MaxConcurrentPages` (по умолчанию `4`).
