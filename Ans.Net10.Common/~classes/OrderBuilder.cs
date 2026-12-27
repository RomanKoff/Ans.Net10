// rev 2026-12-27

using System.Text;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Представляет отдельный атомарный элемент цепочки сортировки, связывающий имя свойства (колонки) и направление.
    /// </summary>
    public class OrderItem
    {

        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="OrderItem"/> на основе строкового определения.
        /// </summary>
        /// <remarks>
        /// Начальные и конечные пробелы обрезаются. Если очищенная строка начинается с символа дефиса <c>'-'</c>, 
        /// направление сортировки устанавливается как убывающее (<see cref="IsDescending"/> = <see langword="true"/>), 
        /// а сам дефис и следующие за ним пробелы отсекаются от имени свойства.
        /// </remarks>
        /// <param name="order">
        /// Строковое имя свойства (колонки), опционально начинающееся с дефиса <c>'-'</c> для сортировки по убыванию 
        /// (например, <c>"Name"</c> или <c>"-Age"</c>). Если передана пустая строка или <see langword="null"/>, 
        /// свойство <see cref="Column"/> получит значение <see cref="string.Empty"/>.
        /// </param>
        public OrderItem(
            string? order)
        {
            var trimmed1 = order?.Trim();
            if (!string.IsNullOrEmpty(trimmed1) && trimmed1[0] == '-')
            {
                IsDescending = true;
                Column = trimmed1[1..].TrimStart();
            }
            else
                Column = trimmed1 ?? string.Empty;
        }


        /* readonly properties */


        /// <summary>
        /// Возвращает очищенное системное имя свойства (колонки) объекта, по которому осуществляется сортировка.
        /// </summary>
        /// <value>Строковое значение имени свойства. Если переданный аргумент был равен <see langword="null"/>, возвращается <see cref="string.Empty"/>.</value>
        public string Column { get; }


        /// <summary>
        /// Возвращает признак того, что сортировка должна выполняться по убыванию (Descending).
        /// </summary>
        /// <value>Значение <see langword="true"/>, если сортировка выполняется по убыванию; в противном случае (по возрастанию) — <see langword="false"/>.</value>
        public bool IsDescending { get; }


        /* functions */


        /// <summary>
        /// Возвращает каноническое строковое представление текущего элемента сортировки.
        /// </summary>
        /// <remarks>
        /// При убывающем направлении к началу строки автоматически добавляется префикс дефиса с помощью метода расширения <c>Make("-")</c>.
        /// </remarks>
        /// <returns>Строка формата <c>"ИмяПоля"</c> для возрастания или <c>"-ИмяПоля"</c> для убывания.</returns>
        public override string ToString()
        {
            return $"{IsDescending.Make("-")}{Column}";
        }

    }



    /// <summary>
    /// Строит, валидирует и инкапсулирует коллекцию элементов <see cref="OrderItem"/> для управления многокритериальным порядком сортировки данных.
    /// </summary>
    public class OrderBuilder
    {

        private readonly OrderItem[] _items;


        /* consts */


        /// <summary>
        /// Коллекция стандартных символов-разделителей, используемых для парсинга перечня правил сортировки.
        /// </summary>
        /// <value>Массив символов, содержащий точку с запятой (<c>;</c>) и запятую (<c>,</c>).</value>
        public static readonly char[] SEP_ITEMS = [';', ','];


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="OrderBuilder"/>, разбирая переданную строку с перечислением полей.
        /// </summary>
        /// <remarks>
        /// В качестве разделителей поддерживаются символы из поля <see cref="SEP_ITEMS"/>.
        /// Пустые сегменты между разделителями и лишние пробелы автоматически игнорируются.
        /// </remarks>
        /// <param name="order">Строка с перечислением полей и направлений сортировки (например, <c>"LastName, -Age, FirstName"</c>). Если строка пуста или равна <see langword="null"/>, коллекция останется пустой.</param>
        public OrderBuilder(
            string? order)
        {
            if (string.IsNullOrWhiteSpace(order))
            {
                _items = [];
                return;
            }
            var a1 = order.Split(
                SEP_ITEMS, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var list1 = new List<OrderItem>(a1.Length);
            foreach (var item1 in a1)
            {
                var orderItem1 = new OrderItem(item1);
                if (!string.IsNullOrEmpty(orderItem1.Column))
                    list1.Add(orderItem1);
            }
            _items = [.. list1];
        }


        /* readonly properties */


        /// <summary>
        /// Возвращает кэшированный фиксированный массив всех распознанных элементов многокритериальной сортировки.
        /// </summary>
        /// <value>Массив объектов <see cref="OrderItem"/>.</value>
        public OrderItem[] Items
            => _items;


        /* functions */


        /// <summary>
        /// Возвращает строковое представление всей цепочки правил сортировок, где элементы объединены через запятую.
        /// </summary>
        /// <returns>Строка сериализованных правил сортировки (например, <c>"LastName,-Age"</c>). Если правила отсутствуют, возвращается <see cref="string.Empty"/>.</returns>
        public override string ToString()
        {
            return string.Join(",", _items.Select(x => x.ToString()));
        }


        /// <summary>
        /// Генерирует и возвращает форматированный псевдокод цепочки методов LINQ (<c>.OrderBy().ThenBy()</c>), соответствующий текущему набору правил.
        /// </summary>
        /// <remarks>
        /// Метод используется преимущественно для диагностических целей, трассировки SQL-генерации или логирования сложных динамических запросов.
        /// </remarks>
        /// <param name="offset">Строковый префикс отступа (например, пробелы или знаки табуляции) для красивого выравнивания многострочного кода.</param>
        /// <returns>Форматированная многострочная строка псевдокода LINQ с символами переноса строк, либо <see cref="string.Empty"/>, если коллекция элементов сортировки пуста.</returns>
        public string GetLinqCode(
            string offset)
        {
            if (_items.Length == 0)
                return string.Empty;
            var sb1 = new StringBuilder();
            var s1 = (_items[0].IsDescending)
                ? $"\n{offset}.OrderByDescending(x => x.{_items[0].Column})"
                : $"\n{offset}.OrderBy(x => x.{_items[0].Column})";
            sb1.Append(s1);
            for (int i1 = 1; i1 < _items.Length; i1++)
            {
                var item1 = _items[i1];
                var s2 = (item1.IsDescending)
                    ? $"\n{offset}.ThenByDescending(x => x.{item1.Column})"
                    : $"\n{offset}.ThenBy(x => x.{item1.Column})";
                sb1.Append(s2);
            }
            return sb1.ToString();
        }

    }

}
