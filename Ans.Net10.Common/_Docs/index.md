# Ans.Net10.Common

Базовая фундаментальная библиотека решения **Ans.Net10** для платформы **.NET 10 (C# 14)**. Содержит низкоаллокационные утилиты, методы расширения, генераторы SQL/LINQ-выражений, инструменты локализации, работу с кэшем и базовый CRUD-слой для Entity Framework Core.

## Зависимости

Библиотека построена с минимальным набором внешних пакетов:
* `Microsoft.EntityFrameworkCore` — инфраструктура репозиториев и динамических запросов.
* `Microsoft.Extensions.DependencyInjection.Abstractions` — регистрация сервисов.
* `CsvHelper` — потоковый разбор и генерация CSV.
* `MailKit` / `MimeKit` — асинхронная отправка электронной почты по SMTP.
* `System.Security.Cryptography.Pkcs` — криптографические операции.

---

## Архитектура и пространства имен

| Пространство имен | Назначение |
| :--- | :--- |
| `Ans.Net10.Common` | Основные хелперы (`Supp*`), методы расширения (`Exts_*`), модели пагинации, кэширования, работы с сетью, строками и файлами. |
| `Ans.Net10.Common.Crud` | Базовые интерфейсы, прототипы репозиториев (`__CrudRepository_Base<T>`) и перечисления для построения CRUD-интерфейсов. |
| `Ans.Net10.Common.Json` | Кастомные конвертеры `System.Text.Json` для гибкой сериализации примитивов и булевых значений. |
| `Ans.Net10.Common.Services` | Инфраструктурные сервисы (интерфейс и реализация `Ans_MailerService` на базе MailKit). |
| `Ans.Net10.Common.Resources` | Встроенные `.resx` ресурсы локализации форматов дат, сообщений об ошибках и элементов форм (`ru` / `en`). |

---

## Подсистемы и компоненты

### Данные, кэширование и HTTP
* **HTTP + HybridCache (<xref:Ans.Net10.Common.Exts_HttpClient>):** методы `FetchJsonResultAsync`, `FetchJsonGenResultAsync` (AOT / Source Generation), `FetchXmlResultAsync` и `FetchGridResultAsync` выполняют GET-запросы с автоматическим кэшированием в `.NET 10 HybridCache` и возвращают унифицированную обертку <xref:Ans.Net10.Common.WebApiResult`1>.
* **Формат GRID (<xref:Ans.Net10.Common.SuppGrid>, <xref:Ans.Net10.Common.GridRowParser>):** потоковый построчный парсинг табличных текстовых данных через `IAsyncEnumerable<T>` и `ReadOnlySpan<char>`.
* **JSON и XML (<xref:Ans.Net10.Common.SuppJson>, <xref:Ans.Net10.Common.SuppXml>):** безопасная десериализация из `Span<byte>`, строк и потоков, дополненная конвертерами из `Ans.Net10.Common.Json` (<xref:Ans.Net10.Common.Json.BoolConverter>, <xref:Ans.Net10.Common.Json.AutoNumberToStringConverter>).

### Строки, типографика и локализация (RU/EN)
* **Обработка строк (<xref:Ans.Net10.Common.SuppString>, <xref:Ans.Net10.Common.Exts_String>):** низкоаллокационные операции на базе `string.Create` и `SearchValues<char>`, очистка HTML/эмодзи, извлечение тегов и сокращение текста.
* **Типографика (<xref:Ans.Net10.Common.TypografHelper>, <xref:Ans.Net10.Common.SuppTypograph>):** автоматическая расстановка неразрывных пробелов, кавычек-«ёлочек» и длинных тире в HTML-текстах.
* **Русская морфология (<xref:Ans.Net10.Common.SuppLangRu>):** склонение числительных и денежных сумм прописью (`GetNumberToText`, `GetCurrencyToText`), плюрализация существительных, форматирование ФИО, определение пола по отчеству и транслитерация по ГОСТ Р 7.0.34-2014.
* **Английская морфология (<xref:Ans.Net10.Common.SuppLangEn>):** преобразование существительных во множественное число (`GetPluralize`) с учетом исключений на базе `FrozenDictionary`.

### Пагинация, сортировка и коллекции
* **Пагинация (<xref:Ans.Net10.Common.PaginationHelper>, <xref:Ans.Net10.Common.PaginatedQueryableHelper`1>):** расчет границ страниц и формирование моделей <xref:Ans.Net10.Common.PaginationModel> и <xref:Ans.Net10.Common.PaginatedDataModel>.
* **Динамический LINQ (<xref:Ans.Net10.Common.SuppLinq>, <xref:Ans.Net10.Common.OrderBuilder>):** построение деревьев выражений `Expression<Func<T, bool>>` и многоуровневой сортировки по строковым описаниям полей.
* **Сравнение коллекций (<xref:Ans.Net10.Common.CollectionsComparer`3>):** вычисление списков добавленных, измененных и удаленных элементов при синхронизации данных.
* **Древовидные структуры (<xref:Ans.Net10.Common.TreeEntityHelper`1>):** преобразование плоских списков сущностей в иерархические деревья с подсчетом уровней вложенности.

### Безопасность, криптография и сети
* **Криптография (<xref:Ans.Net10.Common.SuppCrypto>):** хэширование паролей по стандарту PBKDF2-SHA256 с проверкой за константное время (`CryptographicOperations.FixedTimeEquals`), генерация Base64Url API-токенов и вычисление контрольных сумм SHA-256 / SHA-512.
* **Сети и защита от SSRF (<xref:Ans.Net10.Common.Exts_IPAddress>, <xref:Ans.Net10.Common.IPSubnet>):** проверка вхождения IPv4/IPv6 адресов в CIDR-подсети и валидация публичных URL (`IsSafePublicHttpUrlAsync`) с отсечением локальных, приватных и CGNAT-диапазонов.

### Базовый CRUD-слой (EF Core)
* **Иерархия сущностей (<xref:Ans.Net10.Common.Crud.IMasterEntity>, <xref:Ans.Net10.Common.Crud.ISlaveEntity>):** разделение корневых и подчиненных сущностей.
* **Репозитории (<xref:Ans.Net10.Common.Crud.__CrudRepository_Base`1>):** унифицированные операции выборки, добавления, обновления и удаления с поддержкой <xref:Ans.Net10.Common.Crud.CrudFace> для генерации метаданных форм.

### Сервисы (Почта)
* **Отправка писем (<xref:Ans.Net10.Common.Services.IMailerService>, <xref:Ans.Net10.Common.Services.Ans_MailerService>):** асинхронная отправка HTML-сообщений через SMTP (SSL/StartTLS) с поддержкой скрытых копий отладки (`DebugCc`) и логированием отклоненных адресов. Для сред разработки предусмотрена заглушка <xref:Ans.Net10.Common.Services.Fake_MailerService>.
