// rev 2026-12-22

using Ans.Net10.Common;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace Ans.Net10.Psql
{

    /// <summary>
    /// Методы расширения для объектов <see cref="DbContext"/> и <see cref="DbSet{T}"/>, 
    /// автоматизирующие выполнение сырых SQL-команд, миграций и администрирование таблиц в PostgreSQL.
    /// </summary>
    public static partial class Exts_DbContext
    {

        /* methods */


        /// <summary>
        /// Переназначает права владения на все объекты СУБД, принадлежащие текущей роли (<c>CURRENT_ROLE</c>), 
        /// в пользу указанного нового владельца.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="owner">Имя роли (пользователя) в PostgreSQL, которой передаются права владения.</param>
        public static void SqlReassignOwned(
            this DbContext context,
            string owner)
        {
            ArgumentNullException.ThrowIfNull(context);
            var quotedOwner1 = SuppSql.QuoteIdentifier(owner);
#pragma warning disable EF1002 // Risk of vulnerability to SQL injection.
            _ = context.Database.ExecuteSqlRaw($"REASSIGN OWNED BY CURRENT_ROLE TO {quotedOwner1};");
#pragma warning restore EF1002 // Risk of vulnerability to SQL injection.
            Console.WriteLine($"[Ans.Net10.Psql] SqlReassignOwned(\"{owner}\")");
        }


        /// <summary>
        /// Изменяет владельца указанной таблицы в PostgreSQL.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя целевой таблицы базы данных.</param>
        /// <param name="owner">Имя новой роли-владельца таблицы.</param>
        public static void SqlAlterTableOwnerTo(
            this DbContext context,
            string table,
            string owner)
        {
            ArgumentNullException.ThrowIfNull(context);
            var quotedTable1 = SuppSql.QuoteIdentifier(table);
            var quotedOwner1 = SuppSql.QuoteIdentifier(owner);
#pragma warning disable EF1002 // Risk of vulnerability to SQL injection.
            _ = context.Database.ExecuteSqlRaw($"ALTER TABLE public.{quotedTable1} OWNER TO {quotedOwner1};");
#pragma warning restore EF1002 // Risk of vulnerability to SQL injection.
            Console.WriteLine($"[Ans.Net10.Psql] SqlAlterTableOwnerTo(\"{table}\", \"{owner}\")");
        }


        /// <summary>
        /// Выполняет быструю очистку таблицы командой <c>TRUNCATE TABLE ... RESTART IDENTITY</c> со сбросом счетчиков последовательностей.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя очищаемой таблицы базы данных.</param>
        /// <param name="cascade">Если <see langword="true"/>, автоматически очищает связанные по внешним ключам таблицы (<c>CASCADE</c>).</param>
        public static void SqlTruncateTable(
            this DbContext context,
            string table,
            bool cascade = false)
        {
            ArgumentNullException.ThrowIfNull(context);
            var quotedTable1 = SuppSql.QuoteIdentifier(table);
            var cascadeSql1 = cascade ? " CASCADE" : string.Empty;
#pragma warning disable EF1002 // Risk of vulnerability to SQL injection.
            _ = context.Database.ExecuteSqlRaw($"TRUNCATE TABLE public.{quotedTable1} RESTART IDENTITY{cascadeSql1};");
#pragma warning restore EF1002 // Risk of vulnerability to SQL injection.
            Console.WriteLine($"[Ans.Net10.Psql] SqlTruncateTable(\"{table}\", cascade: {cascade})");
        }


        /// <summary>
        /// Асинхронно выполняет быструю очистку таблицы командой <c>TRUNCATE TABLE ... RESTART IDENTITY</c>.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя очищаемой таблицы базы данных.</param>
        /// <param name="cascade">Если <see langword="true"/>, автоматически очищает связанные по внешним ключам таблицы (<c>CASCADE</c>).</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        public static async Task SqlTruncateTableAsync(
            this DbContext context,
            string table,
            bool cascade = false,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            var quotedTable1 = SuppSql.QuoteIdentifier(table);
            var cascadeSql1 = cascade ? " CASCADE" : string.Empty;
#pragma warning disable EF1002 // Risk of vulnerability to SQL injection.
            _ = await context.Database.ExecuteSqlRawAsync(
                $"TRUNCATE TABLE public.{quotedTable1} RESTART IDENTITY{cascadeSql1};",
                cancellationToken).ConfigureAwait(false);
#pragma warning restore EF1002 // Risk of vulnerability to SQL injection.
            Console.WriteLine($"[Ans.Net10.Psql] SqlTruncateTableAsync(\"{table}\", cascade: {cascade})");
        }


        /* functions */


        /// <summary>
        /// Полностью очищает указанную таблицу с помощью команды <c>DELETE</c> и принудительно 
        /// сбрасывает значение её автоинкрементного первичного ключа <c>Id</c> в начальное состояние (<c>1</c>).
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя очищаемой таблицы базы данных.</param>
        /// <returns>Количество удаленных записей в таблице.</returns>
        public static int SqlClearTable(
            this DbContext context,
            string table)
        {
            ArgumentNullException.ThrowIfNull(context);
            var quotedTable1 = SuppSql.QuoteIdentifier(table);
            var literalTable1 = $"public.{quotedTable1}".Replace("'", "''");
#pragma warning disable EF1002 // Risk of vulnerability to SQL injection.
            var count1 = context.Database.ExecuteSqlRaw($"DELETE FROM public.{quotedTable1};");
            _ = context.Database.ExecuteSqlRaw($"SELECT setval(pg_get_serial_sequence('{literalTable1}', 'Id'), 1, false);");
#pragma warning restore EF1002 // Risk of vulnerability to SQL injection.
            Console.WriteLine($"[Ans.Net10.Psql] SqlClearTable(\"{table}\")");
            return count1;
        }


        /// <summary>
        /// Асинхронно очищает указанную таблицу командой <c>DELETE</c> и сбрасывает автоинкремент первичного ключа <c>Id</c>.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя очищаемой таблицы базы данных.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Количество удаленных записей в таблице.</returns>
        public static async Task<int> SqlClearTableAsync(
            this DbContext context,
            string table,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            var quotedTable1 = SuppSql.QuoteIdentifier(table);
            var literalTable1 = $"public.{quotedTable1}".Replace("'", "''");
#pragma warning disable EF1002 // Risk of vulnerability to SQL injection.
            var count1 = await context.Database.ExecuteSqlRawAsync(
                $"DELETE FROM public.{quotedTable1};", cancellationToken).ConfigureAwait(false);
            _ = await context.Database.ExecuteSqlRawAsync(
                $"SELECT setval(pg_get_serial_sequence('{literalTable1}', 'Id'), 1, false);", cancellationToken).ConfigureAwait(false);
#pragma warning restore EF1002 // Risk of vulnerability to SQL injection.
            Console.WriteLine($"[Ans.Net10.Psql] SqlClearTableAsync(\"{table}\")");
            return count1;
        }


        /// <summary>
        /// Извлекает физическое имя таблицы в базе данных PostgreSQL и связанный контекст <see cref="DbContext"/> 
        /// на основе метаданных текущего набора <see cref="DbSet{T}"/>. Поддерживает Nullable-контекст.
        /// </summary>
        /// <typeparam name="T">Тип доменной сущности, управляемой набором данных.</typeparam>
        /// <param name="dbSet">Текущий экземпляр набора данных.</param>
        /// <returns>Кортеж, содержащий строковое имя таблицы и ссылку на контекст базы данных. Элементы кортежа могут быть равны <see langword="null"/>.</returns>
        public static
            (string? TableName, DbContext? Context)
            GetTableNameAndContext<T>(
                this DbSet<T> dbSet)
                where T : class
        {
            var context1 = dbSet.GetDbContext();
            var type1 = context1?.Model.FindEntityType(typeof(T));
            return (type1?.GetTableName(), context1);
        }


        /// <summary>
        /// Очищает таблицу, связанную с типизированным набором <see cref="DbSet{T}"/>, со сбросом автоинкремента первичного ключа. 
        /// Производит безопасную валидацию метаданных на равенство <see langword="null"/>.
        /// </summary>
        /// <typeparam name="T">Тип доменной сущности.</typeparam>
        /// <param name="dbSet">Текущий экземпляр набора данных.</param>
        /// <returns>Результат выполнения операции очистки контекста, либо <c>-1</c>, если метаданные таблицы не найдены.</returns>
        public static int SqlClearTable<T>(
            this DbSet<T> dbSet)
            where T : class
        {
            var (name1, context1) = dbSet.GetTableNameAndContext();
            if (name1 == null || context1 == null)
                return -1;
            return context1.SqlClearTable(name1);
        }


        /// <summary>
        /// Асинхронно очищает таблицу, связанную с типизированным набором <see cref="DbSet{T}"/>, со сбросом автоинкремента.
        /// </summary>
        /// <typeparam name="T">Тип доменной сущности.</typeparam>
        /// <param name="dbSet">Текущий экземпляр набора данных.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Количество удаленных записей, либо <c>-1</c>, если метаданные таблицы не найдены.</returns>
        public static Task<int> SqlClearTableAsync<T>(
            this DbSet<T> dbSet,
            CancellationToken cancellationToken = default)
            where T : class
        {
            var (name1, context1) = dbSet.GetTableNameAndContext();
            if (name1 == null || context1 == null)
                return Task.FromResult(-1);
            return context1.SqlClearTableAsync(name1, cancellationToken);
        }


        /// <summary>
        /// Выполняет быструю очистку таблицы набора <see cref="DbSet{T}"/> командой <c>TRUNCATE TABLE ... RESTART IDENTITY</c>.
        /// </summary>
        /// <typeparam name="T">Тип доменной сущности.</typeparam>
        /// <param name="dbSet">Текущий экземпляр набора данных.</param>
        /// <param name="cascade">Если <see langword="true"/>, автоматически очищает связанные таблицы (<c>CASCADE</c>).</param>
        /// <returns><see langword="true"/>, если метаданные таблицы найдены и команда выполнена; иначе — <see langword="false"/>.</returns>
        public static bool SqlTruncateTable<T>(
            this DbSet<T> dbSet,
            bool cascade = false)
            where T : class
        {
            var (name1, context1) = dbSet.GetTableNameAndContext();
            if (name1 == null || context1 == null)
                return false;
            context1.SqlTruncateTable(name1, cascade);
            return true;
        }


        /// <summary>
        /// Вычисляет максимальное текущее значение первичного ключа <c>Id</c> в таблице типизированного набора 
        /// и синхронизирует с ним связанный автоинкрементный счетчик последовательности PostgreSQL.
        /// </summary>
        /// <typeparam name="T">Тип доменной сущности.</typeparam>
        /// <param name="dbSet">Текущий экземпляр набора данных.</param>
        /// <returns>Количество затронутых строк СУБД, либо <c>-1</c>, если контекст или имя таблицы равны <see langword="null"/>.</returns>
        public static int SerialSequenceSetMax<T>(
            this DbSet<T> dbSet)
            where T : class
        {
            var (name1, context1) = dbSet.GetTableNameAndContext();
            if (name1 == null || context1 == null)
                return -1;
            return context1.SerialSequenceSetMax(name1);
        }


        /// <summary>
        /// Асинхронно синхронизирует автоинкрементный счетчик последовательности PostgreSQL с максимальным значением <c>Id</c> в таблице набора <see cref="DbSet{T}"/>.
        /// </summary>
        /// <typeparam name="T">Тип доменной сущности.</typeparam>
        /// <param name="dbSet">Текущий экземпляр набора данных.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Количество затронутых строк СУБД, либо <c>-1</c>, если метаданные таблицы не найдены.</returns>
        public static Task<int> SerialSequenceSetMaxAsync<T>(
            this DbSet<T> dbSet,
            CancellationToken cancellationToken = default)
            where T : class
        {
            var (name1, context1) = dbSet.GetTableNameAndContext();
            if (name1 == null || context1 == null)
                return Task.FromResult(-1);
            return context1.SerialSequenceSetMaxAsync(name1, cancellationToken);
        }


        /// <summary>
        /// Выполняет порционную высокопроизводительную миграцию данных из внешнего источника в целевой набор <see cref="DbSet{TTarget}"/> 
        /// с периодическим сохранением транзакций в базу данных PostgreSQL и очисткой трекера изменений.
        /// </summary>
        /// <typeparam name="TSource">Тип объектов источника данных.</typeparam>
        /// <typeparam name="TTarget">Тип доменных сущностей назначения.</typeparam>
        /// <param name="target">Целевой набор данных <see cref="DbSet{TTarget}"/>, в который выполняется вставка.</param>
        /// <param name="source">Исходная коллекция элементов для миграции.</param>
        /// <param name="newItem">Делегат функции маппинга, преобразующий объект источника в сущность назначения.</param>
        /// <param name="bufferCount">Размер порции (батча) записей, после достижения которого вызывается сохранение изменений на диске. По умолчанию: <c>999</c>.</param>
        /// <param name="funcDebug">Опциональный делегат для генерации и вывода отладочной информации по каждому обрабатываемому элементу.</param>
        /// <returns>Общее количество успешно мигрированных и сохраненных записей в базе данных.</returns>
        public static int Migration<TSource, TTarget>(
            this DbSet<TTarget> target,
            IEnumerable<TSource> source,
            Func<TSource, TTarget> newItem,
            int bufferCount = 999,
            Func<TSource, string>? funcDebug = null)
            where TSource : class
            where TTarget : class
        {
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(newItem);
            if (bufferCount < 1)
                bufferCount = 999;

            var (name1, db1) = target.GetTableNameAndContext();
            if (name1 == null || db1 == null)
                return -1;
            if (source == null)
            {
                Console.WriteLine("the source is empty.");
                return -1;
            }
            int c1 = source switch
            {
                ICollection<TSource> c => c.Count,
                IReadOnlyCollection<TSource> rc => rc.Count,
                _ => source.Count()
            };
            if (c1 == 0)
            {
                Console.WriteLine("the source is empty.");
                return 0;
            }
            var count1 = 0;
            var i1 = bufferCount;
            var isInteractive1 = !Console.IsOutputRedirected;
            Console.Write($"Migration [{name1}] — {c1}:");
            if (isInteractive1)
            {
                Console.CursorVisible = false;
                SuppConsole.CursorSavePos();
            }
            try
            {
                foreach (var item1 in source)
                {
                    if (funcDebug != null)
                    {
                        Console.WriteLine($"{name1}: {c1--} {funcDebug(item1)}  ");
                        if (isInteractive1)
                            SuppConsole.CursorRestorePos();
                    }
                    var item2 = newItem(item1);
                    target.Add(item2);
                    if (--i1 < 1)
                    {
                        count1 += db1.SaveChanges();
                        db1.ChangeTracker.Clear();
                        if (isInteractive1)
                        {
                            Console.Write(count1);
                            SuppConsole.CursorRestorePos();
                        }
                        i1 = bufferCount;
                    }
                }
                if (i1 != bufferCount)
                {
                    count1 += db1.SaveChanges();
                    db1.ChangeTracker.Clear();
                }
                db1.SerialSequenceSetMax(name1);
                Console.WriteLine(SuppLangEn.GetPlural("{0} {1} added.", count1, "entity", "entities"));
                return count1;
            }
            finally
            {
                if (isInteractive1)
                    Console.CursorVisible = true;
            }
        }


        /// <summary>
        /// Асинхронно выполняет порционную миграцию данных в целевой набор <see cref="DbSet{TTarget}"/> 
        /// с периодическим сохранением в базу данных PostgreSQL и очисткой трекера изменений.
        /// </summary>
        /// <typeparam name="TSource">Тип объектов источника данных.</typeparam>
        /// <typeparam name="TTarget">Тип доменных сущностей назначения.</typeparam>
        /// <param name="target">Целевой набор данных <see cref="DbSet{TTarget}"/>.</param>
        /// <param name="source">Исходная коллекция элементов для миграции.</param>
        /// <param name="newItem">Делегат функции маппинга.</param>
        /// <param name="bufferCount">Размер порции (батча) записей. По умолчанию: <c>999</c>.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Общее количество успешно мигрированных и сохраненных записей.</returns>
        public static async Task<int> MigrationAsync<TSource, TTarget>(
            this DbSet<TTarget> target,
            IEnumerable<TSource> source,
            Func<TSource, TTarget> newItem,
            int bufferCount = 999,
            CancellationToken cancellationToken = default)
            where TSource : class
            where TTarget : class
        {
            ArgumentNullException.ThrowIfNull(target);
            ArgumentNullException.ThrowIfNull(newItem);
            if (bufferCount < 1)
                bufferCount = 999;

            var (name1, db1) = target.GetTableNameAndContext();
            if (name1 == null || db1 == null)
                return -1;
            if (source == null)
            {
                Console.WriteLine("the source is empty.");
                return -1;
            }

            var count1 = 0;
            var i1 = bufferCount;
            foreach (var item1 in source)
            {
                cancellationToken.ThrowIfCancellationRequested();
                target.Add(newItem(item1));
                if (--i1 < 1)
                {
                    count1 += await db1.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                    db1.ChangeTracker.Clear();
                    i1 = bufferCount;
                }
            }
            if (i1 != bufferCount)
            {
                count1 += await db1.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                db1.ChangeTracker.Clear();
            }
            if (count1 > 0)
                await db1.SerialSequenceSetMaxAsync(name1, cancellationToken).ConfigureAwait(false);
            Console.WriteLine($"Migration [{name1}] — " + SuppLangEn.GetPlural("{0} {1} added.", count1, "entity", "entities"));
            return count1;
        }


        /// <summary>
        /// Выполняет миграцию данных из внешнего источника методом <see cref="Migration"/> только в том случае, 
        /// если целевая таблица набора <see cref="DbSet{TTarget}"/> полностью пуста.
        /// </summary>
        /// <typeparam name="TSource">Тип объектов источника данных.</typeparam>
        /// <typeparam name="TTarget">Тип доменных сущностей назначения.</typeparam>
        /// <param name="target">Целевой набор данных <see cref="DbSet{TTarget}"/>.</param>
        /// <param name="source">Исходная коллекция элементов для миграции.</param>
        /// <param name="newItem">Делегат функции маппинга объектов.</param>
        /// <param name="bufferCount">Размер батча сохраняемых записей. По умолчанию: <c>999</c>.</param>
        /// <returns>Количество сохраненных записей либо <c>0</c>, если таблица уже содержала данные.</returns>
        public static int MigrationIfNotAny<TSource, TTarget>(
            this DbSet<TTarget> target,
            IEnumerable<TSource> source,
            Func<TSource, TTarget> newItem,
            int bufferCount = 999)
            where TSource : class
            where TTarget : class
        {
            if (target.Any())
            {
                var (name1, _) = target.GetTableNameAndContext();
                if (name1 == null)
                    return -1;
                Console.Write($"Migration [{name1}] — ");
                Console.WriteLine(SuppLangEn.GetPlural(
                    "already contains {0} {1}.", target.Count(), "entity", "entities"));
                return 0;
            }
            return target.Migration(source, newItem, bufferCount);
        }


        /// <summary>
        /// Асинхронно выполняет миграцию данных методом <see cref="MigrationAsync"/> только если целевая таблица пуста.
        /// </summary>
        /// <typeparam name="TSource">Тип объектов источника данных.</typeparam>
        /// <typeparam name="TTarget">Тип доменных сущностей назначения.</typeparam>
        /// <param name="target">Целевой набор данных <see cref="DbSet{TTarget}"/>.</param>
        /// <param name="source">Исходная коллекция элементов для миграции.</param>
        /// <param name="newItem">Делегат функции маппинга объектов.</param>
        /// <param name="bufferCount">Размер батча сохраняемых записей. По умолчанию: <c>999</c>.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Количество сохраненных записей либо <c>0</c>, если таблица уже содержала данные.</returns>
        public static async Task<int> MigrationIfNotAnyAsync<TSource, TTarget>(
            this DbSet<TTarget> target,
            IEnumerable<TSource> source,
            Func<TSource, TTarget> newItem,
            int bufferCount = 999,
            CancellationToken cancellationToken = default)
            where TSource : class
            where TTarget : class
        {
            if (await target.AnyAsync(cancellationToken).ConfigureAwait(false))
            {
                var (name1, _) = target.GetTableNameAndContext();
                if (name1 == null)
                    return -1;
                var existingCount1 = await target.CountAsync(cancellationToken).ConfigureAwait(false);
                Console.Write($"Migration [{name1}] — ");
                Console.WriteLine(SuppLangEn.GetPlural(
                    "already contains {0} {1}.", existingCount1, "entity", "entities"));
                return 0;
            }
            return await target.MigrationAsync(source, newItem, bufferCount, cancellationToken).ConfigureAwait(false);
        }


        /// <summary>
        /// Выполняет сырой SQL-запрос, если переданная строка команды не является пустой или равной <see langword="null"/>.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="sql">Строка сырого SQL-запроса.</param>
        /// <returns>Количество обработанных строк СУБД либо <c>0</c>, если запрос был пуст.</returns>
        public static int ExecuteSqlRawIfPresent(
            this DbContext context,
            string? sql)
        {
            ArgumentNullException.ThrowIfNull(context);
            return string.IsNullOrWhiteSpace(sql)
                ? 0 : context.Database.ExecuteSqlRaw(sql);
        }


        /// <summary>
        /// Асинхронно выполняет сырой SQL-запрос, если переданная строка команды не является пустой.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="sql">Строка сырого SQL-запроса.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Количество обработанных строк СУБД либо <c>0</c>, если запрос был пуст.</returns>
        public static Task<int> ExecuteSqlRawIfPresentAsync(
            this DbContext context,
            string? sql,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            return string.IsNullOrWhiteSpace(sql)
                ? Task.FromResult(0)
                : context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        }


        /// <summary>
        /// Синхронизирует связанный автоинкрементный счетчик последовательности PostgreSQL
        /// с максимальным текущим значением столбца <c>Id</c>.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя целевой таблицы.</param>
        /// <returns>Количество затронутых строк СУБД.</returns>
        public static int SerialSequenceSetMax(
            this DbContext context,
            string table)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Database.ExecuteSqlRaw(
                SuppSql.GetPsqlSerialSequence(table, "Id"));
        }


        /// <summary>
        /// Асинхронно синхронизирует связанный автоинкрементный счетчик последовательности PostgreSQL
        /// с максимальным текущим значением столбца <c>Id</c>.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя целевой таблицы.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Количество затронутых строк СУБД.</returns>
        public static Task<int> SerialSequenceSetMaxAsync(
            this DbContext context,
            string table,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Database.ExecuteSqlRawAsync(
                SuppSql.GetPsqlSerialSequence(table, "Id"), cancellationToken);
        }


        /// <summary>
        /// Асинхронно проверяет существование указанной таблицы в схеме PostgreSQL через <c>information_schema.tables</c>.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя проверяемой таблицы.</param>
        /// <param name="schema">Имя схемы базы данных (по умолчанию <c>"public"</c>).</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns><see langword="true"/>, если таблица существует в указанной схеме; иначе — <see langword="false"/>.</returns>
        public static async Task<bool> TableExistsAsync(
            this DbContext context,
            string table,
            string schema = "public",
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentException.ThrowIfNullOrWhiteSpace(table);
            ArgumentException.ThrowIfNullOrWhiteSpace(schema);

            var connection1 = context.Database.GetDbConnection();
            var shouldClose1 = connection1.State != ConnectionState.Open;
            if (shouldClose1)
                await connection1.OpenAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await using var cmd1 = connection1.CreateCommand();
                cmd1.CommandText = """
                    SELECT 1
                    FROM information_schema.tables
                    WHERE table_schema = @schema AND table_name = @table
                    LIMIT 1;
                    """;

                var pSchema1 = cmd1.CreateParameter();
                pSchema1.ParameterName = "@schema";
                pSchema1.Value = schema;
                cmd1.Parameters.Add(pSchema1);

                var pTable1 = cmd1.CreateParameter();
                pTable1.ParameterName = "@table";
                pTable1.Value = table;
                cmd1.Parameters.Add(pTable1);

                var result1 = await cmd1.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return result1 != null && result1 != DBNull.Value;
            }
            finally
            {
                if (shouldClose1)
                    await connection1.CloseAsync().ConfigureAwait(false);
            }
        }


        /// <summary>
        /// Создает или обновляет в базе данных PostgreSQL системную PL/pgSQL функцию <c>func_dateupdate()</c>, 
        /// автоматически присваивающую столбцу <c>DateUpdate</c> текущее время сервера при срабатывании триггеров.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <returns>Результат выполнения команды СУБД.</returns>
        public static int CreateFunction_DateUpdate(
            this DbContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            const string sql1 = @"
CREATE OR REPLACE FUNCTION func_dateupdate()
RETURNS TRIGGER AS $$
BEGIN
   NEW.""DateUpdate"" = LOCALTIMESTAMP; 
   RETURN NEW;
END;
$$ language 'plpgsql';";
            return context.Database.ExecuteSqlRaw(sql1);
        }


        /// <summary>
        /// Создает или обновляет в базе данных PostgreSQL триггер автоматического обновления даты модификации записи 
        /// для указанной таблицы, срабатывающий перед выполнением операции <c>UPDATE</c>.
        /// </summary>
        /// <param name="context">Текущий контекст базы данных Entity Framework Core.</param>
        /// <param name="table">Имя таблицы, для которой создается триггер.</param>
        /// <returns>Результат выполнения команды СУБД.</returns>
        public static int CreateTrigger_DateUpdate(
            this DbContext context,
            string table)
        {
            ArgumentNullException.ThrowIfNull(context);
            var quotedTable1 = SuppSql.QuoteIdentifier(table);
            var quotedTrigger1 = SuppSql.QuoteIdentifier($"trigger_{table}_dateupdate");
            string sql1 = @$"
CREATE OR REPLACE TRIGGER {quotedTrigger1}
BEFORE UPDATE ON public.{quotedTable1}
FOR EACH ROW EXECUTE PROCEDURE func_dateupdate();";
            return context.Database.ExecuteSqlRaw(sql1);
        }

    }

}
