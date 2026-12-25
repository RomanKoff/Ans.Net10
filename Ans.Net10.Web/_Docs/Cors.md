# Настройка CORS в Ans.Net10.Web

Библиотека `Ans.Net10.Web` обеспечивает централизованную настройку политик **CORS (Cross-Origin Resource Sharing)** как для контроллеров и API-эндпоинтов, так и для статических файлов (`UseStaticFiles`).

---

## 1. Поведение по умолчанию (если раздел `Cors` не задан)

Если раздел `Cors` отсутствует в `appsettings.json` или параметр `Profile` не указан (равен `null` или пустой строке):

* **Глобальная CORS-политика не активируется** — middleware `UseCors` и обработка заголовков для статики не подключаются.
* В браузере действует стандартная политика **Same-Origin Policy** — все междоменные (cross-origin) запросы к приложению и статическим файлам запрещены.
* Все стандартные профили из `SuppCors` при этом остаются зарегистрированными в контейнере зависимостей и могут быть применены точечно на уровне отдельных контроллеров, действий или Minimal API через атрибут `[EnableCors(SuppCors.CORS_ALLOW_ALL)]` или метод `.RequireCors(...)`.

---

## 2. Стандартные профили

Константы стандартных профилей определены в статическом классе `Ans.Net10.Web.SuppCors`:

| Имя профиля (`Profile`) | Константа | Описание и правила доступа |
| :--- | :--- | :--- |
| `"ALLOW ALL"` | `SuppCors.CORS_ALLOW_ALL` | Разрешает запросы с любых доменов (`*`), любые HTTP-методы и заголовки (без передачи кук и авторизационных заголовков). |
| `"ALLOW LOCAL"` | `SuppCors.CORS_ALLOW_LOCAL` | Разрешает любые методы и заголовки только для доменов, перечисленных в `LocalOrigins`. |
| `"ALLOW TRUSTED"` | `SuppCors.CORS_ALLOW_TRUSTED` | Разрешает любые методы и заголовки только для доменов, перечисленных в `TrustedOrigins`. |
| `"ALLOW CREDENTIALS"` | `SuppCors.CORS_ALLOW_CREDENTIALS` | Разрешает междоменную передачу кук и учетных данных (`AllowCredentials`) для `TrustedOrigins`. При включенном `UseDeveloperMode: true` автоматически объединяет `TrustedOrigins` и `LocalOrigins`. |
| `"ALLOW READ ONLY"` | `SuppCors.CORS_ALLOW_READ_ONLY` | Разрешает запросы с любых доменов (`*`), но ограничивает методы только безопасным чтением (`GET`, `HEAD`, `OPTIONS`). |

---

## 3. Конфигурация в `appsettings.json`

Для активации стандартного профиля достаточно добавить секцию `Cors` внутри блока `Ans.Net10.Web`:

```json
{
  "Ans.Net10.Web": {
    "UseDeveloperMode": false,
    "Cors": {
      "Profile": "ALLOW CREDENTIALS",
      "LocalOrigins": [
        "http://localhost:3000",
        "http://localhost:5173"
      ],
      "TrustedOrigins": [
        "https://example1.ru",
        "https://example2.ru"
      ]
    }
  }
}
```

> **Примечание:** завершающие слэши в адресах источников (например, `"https://example.ru/"`) удаляются автоматически при загрузке конфигурации.

---

## 4. Использование собственной (кастомной) политики CORS

Если стандартных профилей недостаточно (например, требуется открыть специфические заголовки через `WithExposedHeaders` или настроить `SetPreflightMaxAge`), можно зарегистрировать собственную политику в `Program.cs` после вызова `Add_AnsNet10Web()`:

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Add_AnsNet10Web();

builder.Services.AddCors(options =>
{
    options.AddPolicy("PARTNER_API", policy =>
    {
        policy
            .WithOrigins("https://example.ru")
            .WithMethods("GET", "POST")
            .AllowAnyHeader()
            .WithExposedHeaders("Content-Disposition")
            .SetPreflightMaxAge(TimeSpan.FromHours(1));
    });
});

var app = builder.Build();
await app.Use_AnsNet10WebAsync();
await app.RunAsync();
```

После этого укажите имя вашей политики в `appsettings.json`:

```json
{
  "Ans.Net10.Web": {
    "Cors": {
      "Profile": "PARTNER_API"
    }
  }
}
```

Библиотека автоматически применит кастомный профиль `PARTNER_API` как к конвейеру маршрутизации (`UseCors`), так и к раздаче статических файлов (`UseStaticFiles`).
