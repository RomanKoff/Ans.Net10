# Ans.Net10.Psql

Библиотека для работы с **PostgreSQL** и **Entity Framework Core** в **.NET 10**: генерация безопасных SQL-литералов, управление последовательностями, порционные миграции данных и резервное копирование через `pg_dump`.

## Зависимости
* `Microsoft.EntityFrameworkCore` и `Microsoft.EntityFrameworkCore.Relational`
* `Ans.Net10.Common` — парсеры примитивов (<xref:Ans.Net10.Common.Exts__to>), безопасная работа с файловой системой (<xref:Ans.Net10.Common.SuppIO>) и консольный вывод (<xref:Ans.Net10.Common.SuppConsole>).

## Основные компоненты

| Класс / Интерфейс | Назначение |
| :--- | :--- |
| <xref:Ans.Net10.Psql.SuppSql> | Экранирование идентификаторов (`QuoteIdentifier`), сброс последовательностей (`GetPsqlSerialSequence`) и безопасное форматирование значений .NET (`string`, `Guid`, числа, `NaN`/`Infinity`, `DateTime`, `DateOnly`, `TimeOnly`, `bool`) в SQL-литералы PostgreSQL. |
| <xref:Ans.Net10.Psql.Exts_DbContext> | Методы расширения для `DbContext` и `DbSet<T>`: синхронная и асинхронная очистка таблиц (`SqlClearTable`, `SqlTruncateTable`), батч-миграции (`Migration`, `MigrationAsync`), проверка существования таблиц (`TableExistsAsync`) и создание триггеров `DateUpdate`. |
| <xref:Ans.Net10.Psql.Services.IBackupService> / <xref:Ans.Net10.Psql.Services.BackupService> | Асинхронное резервное копирование выбранной схемы или всей БД через `pg_dump` в tar-формате с упаковкой в ZIP-архив. |
