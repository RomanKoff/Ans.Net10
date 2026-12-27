// rev 2026-12-27

using System.Linq.Expressions;
using System.Reflection;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Методы расширения для динамического построения LINQ-запросов, включая строковую сортировку коллекций и комбинирование деревьев выражений (Expression Trees).
    /// </summary>
    public static partial class Exts__linq
    {

        private static readonly Dictionary<string, MethodInfo> _QUERYABLE_METHODS = typeof(Queryable)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(m => m.IsGenericMethodDefinition
                && m.GetGenericArguments().Length == 2
                && m.GetParameters().Length == 2)
            .GroupBy(m => m.Name)
            .ToDictionary(g => g.Key, g => g.First());


        /* IQueryable order */


        /// <summary>
        /// Применяет цепочку сортировок к запросу на основе переданного объекта конфигурации порядка сортировки,
        /// безопасно отфильтровывая несуществующие или неразрешенные колонки без генерации исключений.
        /// </summary>
        /// <typeparam name="T">Тип сущности в обрабатываемом запросе.</typeparam>
        /// <param name="query">Исходный запрос <see cref="IQueryable{T}"/>.</param>
        /// <param name="order">Объект построителя порядка сортировки <see cref="OrderBuilder"/>.</param>
        /// <param name="allowedColumns">Опциональный белый список разрешенных путей свойств для сортировки (без учета регистра).</param>
        /// <returns>Запрос <see cref="IQueryable{T}"/> с примененными валидными сортировками.</returns>
        public static IQueryable<T> ApplyOrder<T>(
            this IQueryable<T> query,
            OrderBuilder order,
            IEnumerable<string>? allowedColumns = null)
        {
            _applyOrderSequence(query, order, allowedColumns, strict: false, out var ordered1);
            return ordered1;
        }


        /// <summary>
        /// Применяет первичную сортировку по возрастанию для указанного строкового имени свойства. Поддерживает вложенность через точку.
        /// </summary>
        /// <typeparam name="T">Тип сущности в обрабатываемом запросе.</typeparam>
        /// <param name="query">Исходный запрос <see cref="IQueryable{T}"/>.</param>
        /// <param name="property">Имя свойства для сортировки (например, <c>"Name"</c> или со вложенностью — <c>"Category.Title"</c>).</param>
        /// <returns>Отсортированный запрос <see cref="IOrderedQueryable{T}"/>.</returns>
        /// <exception cref="InvalidOperationException">Выбрасывается, если указанное свойство или вложенный путь не найдены в типе сущности.</exception>
        public static IOrderedQueryable<T> ApplyOrderBy<T>(
            this IQueryable<T> query,
            string property)
        {
            return _applyOrder(query, property, "OrderBy");
        }


        /// <summary>
        /// Применяет первичную сортировку по убыванию для указанного строкового имени свойства. Поддерживает вложенность через точку.
        /// </summary>
        /// <typeparam name="T">Тип сущности в обрабатываемом запросе.</typeparam>
        /// <param name="query">Исходный запрос <see cref="IQueryable{T}"/>.</param>
        /// <param name="property">Имя свойства для сортировки (например, <c>"Id"</c> или <c>"User.Profile.LastName"</c>).</param>
        /// <returns>Отсортированный запрос <see cref="IOrderedQueryable{T}"/>.</returns>
        /// <exception cref="InvalidOperationException">Выбрасывается, если указанное свойство или вложенный путь не найдены в типе сущности.</exception>
        public static IOrderedQueryable<T> ApplyOrderByDescending<T>(
            this IQueryable<T> query,
            string property)
        {
            return _applyOrder(query, property, "OrderByDescending");
        }


        /// <summary>
        /// Применяет последующую сортировку по возрастанию для указанного строкового имени свойства в уже упорядоченном запросе. Поддерживает вложенность через точку.
        /// </summary>
        /// <typeparam name="T">Тип сущности в обрабатываемом запросе.</typeparam>
        /// <param name="query">Отсортированный запрос <see cref="IOrderedQueryable{T}"/>.</param>
        /// <param name="property">Имя свойства для последующей сортировки (например, <c>"CreatedAt"</c>).</param>
        /// <returns>Запрос <see cref="IOrderedQueryable{T}"/> с добавленной вторичной сортировкой.</returns>
        /// <exception cref="InvalidOperationException">Выбрасывается, если указанное свойство или вложенный путь не найдены в типе сущности.</exception>
        public static IOrderedQueryable<T> ApplyThenBy<T>(
            this IOrderedQueryable<T> query,
            string property)
        {
            return _applyOrder(query, property, "ThenBy");
        }


        /// <summary>
        /// Применяет последующую сортировку по убыванию для указанного строкового имени свойства в уже упорядоченном запросе. Поддерживает вложенность через точку.
        /// </summary>
        /// <typeparam name="T">Тип сущности в обрабатываемом запросе.</typeparam>
        /// <param name="query">Отсортированный запрос <see cref="IOrderedQueryable{T}"/>.</param>
        /// <param name="property">Имя свойства для последующей сортировки по убыванию (например, <c>"Rating"</c>).</param>
        /// <returns>Запрос <see cref="IOrderedQueryable{T}"/> с добавленной вторичной сортировкой по убыванию.</returns>
        /// <exception cref="InvalidOperationException">Выбрасывается, если указанное свойство или вложенный путь не найдены в типе сущности.</exception>
        public static IOrderedQueryable<T> ApplyThenByDescending<T>(
            this IOrderedQueryable<T> query,
            string property)
        {
            return _applyOrder(query, property, "ThenByDescending");
        }


        /// <summary>
        /// Проверяет и применяет цепочку сортировок к запросу, возвращая <see langword="false"/>,
        /// если хотя бы одна колонка не входит в белый список или отсутствует в типе <typeparamref name="T"/>.
        /// </summary>
        public static bool TryApplyOrder<T>(
            this IQueryable<T> query,
            OrderBuilder order,
            IEnumerable<string>? allowedColumns,
            out IQueryable<T> orderedQuery)
        {
            return _applyOrderSequence(query, order, allowedColumns, strict: true, out orderedQuery);
        }


        /* expressions */


        /// <summary>
        /// Объединяет два выражения условий логическим оператором ИЛИ (<see cref="Expression.OrElse(Expression, Expression)"/>).
        /// </summary>
        /// <typeparam name="T">Тип фильтруемого объекта, к которому применяется спецификация предикатов.</typeparam>
        /// <param name="expr1">Первое базовое выражение-предикат.</param>
        /// <param name="expr2">Второе выражение-предикат, объединяемое со структурой первого.</param>
        /// <returns>Новое комбинированное дерево выражений типа <see cref="Expression{TDelegate}"/> с логическим условием <c>OR</c>.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если параметр <paramref name="expr1"/> или <paramref name="expr2"/> равен <see langword="null"/>.</exception>
        public static Expression<Func<T, bool>> Or<T>(
            this Expression<Func<T, bool>> expr1,
            Expression<Func<T, bool>> expr2)
        {
            return _combine(expr1, expr2, Expression.OrElse);
        }


        /// <summary>
        /// Объединяет два выражения условий логическим оператором И (<see cref="Expression.AndAlso(Expression, Expression)"/>).
        /// </summary>
        /// <typeparam name="T">Тип фильтруемого объекта, к которому применяется спецификация предикатов.</typeparam>
        /// <param name="expr1">Первое базовое выражение-предикат.</param>
        /// <param name="expr2">Второе выражение-предикат, объединяемое со структурой первого.</param>
        /// <returns>Новое комбинированное дерево выражений типа <see cref="Expression{TDelegate}"/> с логическим условием <c>AND</c>.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если параметр <paramref name="expr1"/> или <paramref name="expr2"/> равен <see langword="null"/>.</exception>
        public static Expression<Func<T, bool>> And<T>(
            this Expression<Func<T, bool>> expr1,
            Expression<Func<T, bool>> expr2)
        {
            return _combine(expr1, expr2, Expression.AndAlso);
        }


        /* privates */


        private static Expression<Func<T, bool>> _combine<T>(
            Expression<Func<T, bool>> expr1,
            Expression<Func<T, bool>> expr2,
            Func<Expression, Expression, BinaryExpression> combiner)
        {
            ArgumentNullException.ThrowIfNull(expr1);
            ArgumentNullException.ThrowIfNull(expr2);
            var param1 = expr1.Parameters[0];
            var body2 = new ParameterReplacer(expr2.Parameters[0], param1).Visit(expr2.Body);
            return Expression.Lambda<Func<T, bool>>(combiner(expr1.Body, body2), param1);
        }


        private static bool _applyOrderSequence<T>(
            IQueryable<T> query,
            OrderBuilder order,
            IEnumerable<string>? allowedColumns,
            bool strict,
            out IQueryable<T> orderedQuery)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(order);

            orderedQuery = query;
            if (order.Items.Length == 0)
                return true;

            HashSet<string>? allowSet1 = allowedColumns is not null
                ? new HashSet<string>(allowedColumns, StringComparer.OrdinalIgnoreCase)
                : null;

            IOrderedQueryable<T>? ordered1 = null;
            foreach (var item1 in order.Items)
            {
                bool invalid1 = string.IsNullOrWhiteSpace(item1.Column)
                    || (allowSet1 is not null && !allowSet1.Contains(item1.Column));
                if (invalid1)
                {
                    if (strict)
                        return false;
                    continue;
                }

                var methodName1 = ordered1 is null
                    ? (item1.IsDescending ? "OrderByDescending" : "OrderBy")
                    : (item1.IsDescending ? "ThenByDescending" : "ThenBy");

                if (!_tryApplyOrder(ordered1 ?? query, item1.Column, methodName1, out var next1))
                {
                    if (strict)
                        return false;
                    continue;
                }
                ordered1 = next1;
            }

            orderedQuery = ordered1 ?? query;
            return true;
        }


        private static IOrderedQueryable<T> _applyOrder<T>(
            IQueryable<T> query,
            string property,
            string methodName)
        {
            if (!_tryApplyOrder(query, property, methodName, out var result1))
                throw new InvalidOperationException(
                    string.Format(
                        Resources.Exceptions.Linq_PropertyOrMethodNotSupported,
                        property,
                        typeof(T).Name,
                        methodName));
            return result1!;
        }


        private static bool _tryApplyOrder<T>(
            IQueryable<T> query,
            string property,
            string methodName,
            out IOrderedQueryable<T>? orderedQuery)
        {
            orderedQuery = null;
            if (string.IsNullOrWhiteSpace(property)
                || !_QUERYABLE_METHODS.TryGetValue(methodName, out var methodTemplate1))
                return false;

            var type1 = typeof(T);
            var props1 = property.Split('.');
            var arg1 = Expression.Parameter(type1, "x");
            Expression expr1 = arg1;

            foreach (var prop1 in props1)
            {
                if (string.IsNullOrWhiteSpace(prop1))
                    return false;

                var info1 = type1.GetProperty(
                    prop1,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (info1 is null)
                    return false;

                expr1 = Expression.Property(expr1, info1);
                type1 = info1.PropertyType;
            }

            var funcType1 = typeof(Func<,>).MakeGenericType(typeof(T), type1);
            var lambda1 = Expression.Lambda(funcType1, expr1, arg1);
            var result1 = methodTemplate1
                .MakeGenericMethod(typeof(T), type1)
                .Invoke(null, [query, lambda1]);

            orderedQuery = result1 as IOrderedQueryable<T>;
            return orderedQuery is not null;
        }


        /* private classes */


        private sealed class ParameterReplacer(
            ParameterExpression source,
            ParameterExpression target)
            : ExpressionVisitor
        {
            protected override Expression VisitParameter(
                ParameterExpression node)
                => ReferenceEquals(node, source) ? target : base.VisitParameter(node);
        }

    }

}
