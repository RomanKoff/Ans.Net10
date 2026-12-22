# Аутентификация Web API по персональным API-ключам

Библиотека `Ans.Net10.Web` предоставляет встроенный механизм защиты конечных точек Web API и АРМ на основе персональных API-ключей (`ApiKeyAuthenticationHandler`). Механизм работает по принципу *zero-configuration* и интегрируется в стандартную систему аутентификации и авторизации ASP.NET Core.

---

## 1. Архитектура и принципы работы

Аутентификация реализована через стандартный обработчик ASP.NET Core `ApiKeyAuthenticationHandler` (схема `ApiKeyDefaults.AuthenticationScheme = "ApiKey"`), который выполняет многоуровневую проверку каждого входящего запроса:

1. **Проверка наличия заголовка:** Извлекает значение из HTTP-заголовка, указанного в `ApiKey.HeaderName` (по умолчанию `X-Api-Key`). Если заголовок отсутствует, обработчик возвращает `AuthenticateResult.NoResult()`, позволяя публичным эндпоинтам (`[AllowAnonymous]` или без `[Authorize]`) работать в штатном режиме.
2. **Фильтрация по IP-подсетям:**
   * Запросы из черного списка (`Subnets.Deny`) немедленно отклоняются.
   * Если задана зона `ApiKey.AllowedSubnet` (`"Admin"`, `"Safe"` или `"Allow"`), проверяется принадлежность IP-адреса клиента к указанной зоне (в режиме Production требуется включенный `Proxy.UseForwardedHeaders`).
3. **Защита от перебора (Rate Limiting):** Ведется потокобезопасный учет неудачных попыток проверки ключа с одного IP-адреса в `IMemoryCache`. При достижении порога `MaxFailedAttemptsPerIp` запросы с этого IP блокируются на время `BlockDurationMinutes`.
4. **Криптографическая проверка и кэширование:**
   * Ключи хранятся в конфигурации исключительно в виде соленых хэшей **PBKDF2-SHA256** (`SuppSystemAccess.HashKey`).
   * Для защиты от атак по времени (*Timing Attacks*) при отсутствии совпадений выполняется фиктивная проверка (`DUMMY_HASH`).
   * Чтобы избежать нагрузки на CPU при частых запросах, результат успешной проверки кэшируется в `IMemoryCache` по быстрому хэшу `SHA-256` входящего ключа на время `CacheDurationMinutes` с обязательной проверкой актуальности клиента в словаре `Clients` (удаление ключа из `appsettings.json` отзывает доступ мгновенно).
5. **Формирование идентичности (`ClaimsPrincipal`):** При успешной проверке создается `ClaimsPrincipal` со следующими утверждениями:
   * `ClaimTypes.Name` — имя получателя из словаря `ApiKey.Clients`;
   * `ClaimTypes.AuthenticationMethod` — `"ApiKey"`.

---

## 2. Генерация ключей доступа

Для создания пары «открытый ключ + PBKDF2-хэш» используется встроенный инструмент генерации ключей `SystemHelpers`:

1. Перейдите в системный раздел управления доступом вашего приложения (по умолчанию `/Ans/System/Access` или POST-запрос на `/api/ans/access/keygen`).
2. Укажите имя получателя (приложения или пользователя, например `PortalClient`).
3. Скопируйте сгенерированный JSON-сниппет с хэшем в секцию `ApiKey.Clients` файла `appsettings.json`, а открытый ключ передайте клиенту-получателю по защищенному каналу.

---

## 3. Настройка приложения

### 3.1. Регистрация в `Program.cs`

Используйте профильные методы расширения `Add_AnsNet10WebArm()` и `Use_AnsNet10WebArmAsync()`, которые автоматически регистрируют схему аутентификации `ApiKey`, политики авторизации и документацию OpenAPI/Scalar:

```csharp
using Ans.Net10.Web;

var builder1 = WebApplication.CreateBuilder(args);
builder1.Add_AnsNet10WebArm();

var app1 = builder1.Build();
await app1.Use_AnsNet10WebArmAsync();
await app1.RunAsync();
```

### 3.2. Конфигурация в `appsettings.json`

```json
{
    "Ans.Net10.Web": {
        "DefaultCulture": "ru",

        "Proxy": {
            "UseForwardedHeaders": true,
            "KnownProxies": "127.0.0.1",
            "ForwardLimit": 1
        },

        "Subnets": {
            "Safe": "192.168.0.0/16;10.10.0.0/24",
            "Deny": null
        },

        "ApiKey": {
            "HeaderName": "X-Api-Key",
            "Clients": {
                "PortalClient": "соль.хэш_сгенерированный_в_KeyGen",
                "UserIvanov": "соль.хэш_сгенерированный_в_KeyGen"
            },
            "AllowedSubnet": "Safe",
            "AllowInDeveloperMode": false,
            "MaxFailedAttemptsPerIp": 10,
            "BlockDurationMinutes": 10,
            "CacheDurationMinutes": 10
        },

        "Scalar": {
            "Enabled": true,
            "OnlyInDeveloperMode": true,
            "ShowOperationId": false
        }
    }
}
```

#### Описание параметров секции `ApiKey`

| Параметр | Тип | По умолчанию | Описание |
| :--- | :--- | :--- | :--- |
| `HeaderName` | `string` | `"X-Api-Key"` | Имя HTTP-заголовка, в котором клиент передает API-ключ. |
| `Clients` | `Dictionary<string, string>` | `null` | **Обязательный.** Словарь доверенных получателей: ключ — имя клиента для логов и идентификации, значение — PBKDF2-хэш ключа. |
| `AllowedSubnet` | `string?` | `null` | Имя разрешенной сетевой зоны из секции `Subnets` (`"Admin"`, `"Safe"` или `"Allow"`). Если `null`, ограничение по подсети не применяется. |
| `AllowInDeveloperMode` | `bool` | `false` | Если `true`, отключает проверку `AllowedSubnet` при включенном `UseDeveloperMode`. |
| `MaxFailedAttemptsPerIp` | `int` | `10` | Максимальное число неудачных попыток аутентификации с одного IP до временной блокировки. |
| `BlockDurationMinutes` | `int` | `10` | Длительность временной блокировки IP-адреса (в минутах) при превышении лимита ошибок. |
| `CacheDurationMinutes` | `int` | `10` | Скользящее время жизни кэша успешных проверок ключей (в минутах). |

---

## 4. Защита конечных точек

Поскольку `ApiKeyAuthenticationHandler` интегрирован в стандартный конвейер авторизации ASP.NET Core, защита контроллеров и Minimal API выполняется штатными атрибутами:

### Контроллеры Web API

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ScheduleController : ControllerBase
{
    [HttpGet]
    public IActionResult GetSchedule()
    {
        // Имя обратившегося клиента из ApiKey.Clients
        var clientName1 = User.Identity?.Name;
        return Ok(new { requestedBy = clientName1 });
    }

    [HttpGet("public-info")]
    [AllowAnonymous]
    public IActionResult GetPublicInfo()
    {
        return Ok("Доступно без API-ключа");
    }
}
```

### Minimal API

```csharp
app1.MapGet("/api/v1/status", (HttpContext ctx) =>
{
    return Results.Ok(new { client = ctx.User.Identity?.Name });
}).RequireAuthorization();
```

---

## 5. Тестирование запросов

### Через интерфейс Scalar
При включенной секции `Scalar` схема безопасности `ApiKey` автоматически регистрируется в документе OpenAPI. Откройте `/scalar` в браузере, перейдите в раздел **Authentication**, выберите схему `ApiKey` и укажите открытый ключ — все тестовые запросы будут автоматически отправляться с заголовком `X-Api-Key`.

### Через `.http`-файл в Visual Studio

```http
@HostAddress = http://localhost:5106
@ApiKey = ваш_открытый_ключ

### Запрос без ключа (ожидается 401 Unauthorized)
GET {{HostAddress}}/api/v1/schedule
Accept: application/json

### Запрос с валидным ключом (ожидается 200 OK)
GET {{HostAddress}}/api/v1/schedule
X-Api-Key: {{ApiKey}}
Accept: application/json
```

### Через `Ans.Net10.Common.WebApiHelper<T>`

```csharp
var helper1 = new WebApiHelper<ScheduleDto>(httpClient, baseUrl, hybridCache);
var result1 = await helper1.SendGetAsync(
    "/api/v1/schedule",
    configureRequest: req => req.Headers.Add("X-Api-Key", apiKey));
```
