// rev 2026-12-28

using System.Collections;
using System.Reflection;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Вспомогательный класс для работы с рефлексией и метаданными типов.
    /// </summary>
    public static class SuppReflection
    {

        /* functions */


        /// <summary>
        /// Преобразует системное имя встроенного типа CTS в его стандартный C# эквивалент (алиас).
        /// </summary>
        /// <param name="name">Исходное системное имя типа (например, <c>"Int32"</c> или <c>"Boolean"</c>).</param>
        /// <returns>Строковый алиас типа, принятый в синтаксисе языка C# (например, <c>"int"</c>, <c>"bool"</c>).</returns>
        public static string FixCSharpName(
            string name)
        {
            return name switch
            {
                "Boolean" => "bool",
                "Char" => "char",
                "Decimal" => "decimal",
                "Double" => "double",
                "Int32" => "int",
                "Int64" => "long",
                "Single" => "float",
                "String" => "string",
                "Void" => "void",
                _ => name
            };
        }


        /// <summary>
        /// Возвращает текстовое представление значения любого объекта, адаптированное под синтаксис языка C# или детальный отладочный вывод.
        /// </summary>
        /// <remarks>
        /// Метод интеллектуально обрабатывает пустые строки, типы <c>HtmlString</c>, логические флаги, даты, перечисления (с получением лежащего в основе числового значения), а также вычисляет размеры массивов и коллекций.
        /// </remarks>
        /// <param name="value">Исходный объект для текстового анализа. Допускает значение <see langword="null"/>.</param>
        /// <param name="useFullView">Признак генерации развернутого (полного) текстового описания для сложных объектов, словарей и обобщений. По умолчанию равен <see langword="false"/>.</param>
        /// <returns>Строка с форматированным значением объекта; если передан <see langword="null"/>, возвращает строковый маркер <c>"null"</c>.</returns>
        public static string GetCSharpValue(
            object? value,
            bool useFullView = false)
        {
            if (value is null)
                return "null";
            var type1 = value.GetType();
            var name1 = type1.Name;
            return name1 switch
            {
                "String" => (string)value == string.Empty
                    ? "Empty" : $"\"{value}\"",
                "HtmlString" => value.ToString() == string.Empty
                    ? "HtmlEmpty" : $"~{value}~",
                "Int32" or
                "Int64" or
                "Single" or
                "Double" or
                "Decimal" => value.ToString()!,
                "Boolean" => (bool)value
                    ? "true" : "false",
                _ => _getCSharpValueObject(value, name1, type1, useFullView)
            };
        }


        /// <summary>
        /// Возвращает упорядоченный по алфавиту массив типов, принадлежащих исключительно указанному пространству имен в заданной сборке.
        /// </summary>
        /// <param name="assembly">Исследуемая сборка объектов <see cref="Assembly"/>.</param>
        /// <param name="ns">Целевое строгое пространство имен (Namespace) для фильтрации типов.</param>
        /// <returns>Массив отфильтрованных и отсортированных объектов <see cref="Type"/>.</returns>
        public static Type[] GetNamespaceTypes(
            Assembly assembly,
            string ns)
        {
            ArgumentNullException.ThrowIfNull(assembly);
            return [.. assembly.GetTypes()
                .Where(x => string.Equals(x.Namespace, ns, StringComparison.Ordinal))
                .OrderBy(x => x.Name)];
        }


        /* privates */


        private static string _getCSharpValueObject(
            object value,
            string name,
            Type type,
            bool useFullView)
        {
            if (type.IsEnum)
                return $"{Convert.ChangeType(value, Enum.GetUnderlyingType(type))}.{value}";
            if (value is DateTime dateTime1)
                return dateTime1.ToString("G");
            if (value is DateOnly dateOnly1)
                return dateOnly1.ToString();
            if (value is TimeOnly timeOnly1)
                return timeOnly1.ToString("HH:mm:ss");
            if (type.IsArray || value is ICollection || value is IDictionary)
            {
                if (value is ICollection collection1)
                    return $"[{collection1.Count}]";
                if (value is IDictionary dictionary1)
                    return $"[{dictionary1.Count}]";
                if (value is IEnumerable enumerable1)
                    return $"[{_countEnumerable(enumerable1)}]";
            }
            if (!name.Contains('`'))
                return useFullView ? $"[{value}]" : "[object]";
            if (name.Contains("Dictionary"))
                return useFullView ? $"[{name}]" : "[dict]";
            if (value is IEnumerable enumFallback1)
                return $"[{_countEnumerable(enumFallback1)}]";
            return useFullView ? $"[{name}]" : "[object]";
        }


        private static int _countEnumerable(
            IEnumerable enumerable)
        {
            int count1 = 0;
            var enumerator1 = enumerable.GetEnumerator();
            try
            {
                while (enumerator1.MoveNext())
                    count1++;
            }
            finally
            {
                (enumerator1 as IDisposable)?.Dispose();
            }
            return count1;
        }

    }

}
