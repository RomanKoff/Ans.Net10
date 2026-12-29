// rev 2026-12-28

using System.Buffers;

namespace Ans.Net10.Common
{

    public static partial class SuppDateTime
    {

        private static readonly SearchValues<char> _SEP_DATES_CHARS = SearchValues.Create(['|', '_', ':']);


        /* consts */


        /// <summary>
        /// Массив стандартных строковых разделителей, используемых для поиска и разбиения интервалов дат в строках.
        /// </summary>
        /// <value>Массив строк, содержащий маркеры <c>"|"</c>, <c>"_"</c> и <c>":"</c>.</value>
        public static readonly string[] SEP_DATES = ["|", "_", ":"];


        /* functions */


        /// <summary>
        /// Возвращает диапазон дат, отформатированный для публикации в блоге с автоматическим схлопыванием одинаковых дней, месяцев или лет.
        /// </summary>
        /// <param name="date1">Начальная дата календарного диапазона.</param>
        /// <param name="date2">Конечная дата календарного диапазона. Допускает значение <see langword="null"/>.</param>
        /// <param name="showCurrentYear">Признак принудительного вывода года в строке ответа, даже если он совпадает с текущим календарным годом.</param>
        /// <returns>Форматированная строка диапазона дат, адаптированная для отображения в интерфейсах блога.</returns>
        public static string GetSpan(
            DateTime date1,
            DateTime? date2,
            bool showCurrentYear)
        {
            int currentYear1 = Today.Year;

            // Если date2 не задан или даты равны — обрабатываем как одну дату
            if (date2 is null || date1.Date.Equals(date2.Value.Date))
            {
                bool needYear1 = showCurrentYear || date1.Year != currentYear1;
                return needYear1
                    ? date1.ToString(Resources.Common.Format_Date_Full)
                    : date1.ToString(Resources.Common.Format_Date_DayAndMonth);
            }
            DateTime d2 = date2.Value;
            if (date1 > d2)
                (date1, d2) = (d2, date1);
            bool needEndYear1 = showCurrentYear || d2.Year != currentYear1;

            // Сценарий А: Разные года
            if (date1.Year != d2.Year)
                return $"{date1.ToString(Resources.Common.Format_Date_Full)} – {d2.ToString(Resources.Common.Format_Date_Full)}";

            // Сценарий Б: Год один, но разные месяцы
            if (date1.Month != d2.Month)
            {
                var endDateFormat1 = needEndYear1
                    ? Resources.Common.Format_Date_Full
                    : Resources.Common.Format_Date_DayAndMonth;
                return $"{date1.ToString(Resources.Common.Format_Date_DayAndMonth)} – {d2.ToString(endDateFormat1)}";
            }

            // Сценарий В: Разные дни одного и того же месяца
            var lastDateFormat1 = needEndYear1
                ? Resources.Common.Format_Date_Full
                : Resources.Common.Format_Date_DayAndMonth;
            return $"{date1.ToString(Resources.Common.Format_Date_Day)}–{d2.ToString(lastDateFormat1)}";
        }


        /// <summary>
        /// Возвращает диапазон дат для публикаций на основе объектов календарной даты <see cref="DateOnly"/>.
        /// </summary>
        /// <param name="date1">Начальная календарная дата диапазона.</param>
        /// <param name="date2">Конечная календарная дата диапазона. Допускает значение <see langword="null"/>.</param>
        /// <param name="showCurrentYear">Признак принудительного вывода года в строке ответа.</param>
        /// <returns>Форматированная строка диапазона дат.</returns>
        public static string GetSpan(
            DateOnly date1,
            DateOnly? date2,
            bool showCurrentYear)
        {
            return GetSpan(
                date1.GetDateTime(),
                date2?.GetDateTime(),
                showCurrentYear);
        }


        /// <summary>
        /// Разбирает строку диапазона дат вида "дата1|дата2", "дата1_дата2" или "дата1:дата2" и возвращает форматированный интервал для блога.
        /// </summary>
        /// <param name="span">Исходная строка, содержащая одну или две даты с разделителем. Допускает значение <see langword="null"/>.</param>
        /// <param name="showCurrentYear">Признак принудительного вывода года в строке ответа.</param>
        /// <param name="provider">Поставщик региональных настроек для парсинга строковых представлений дат. Если равен <see langword="null"/>, используется инвариантная культура.</param>
        /// <returns>Форматированная строка диапазона или <see cref="string.Empty"/>, если не удалось распарсить даже начальную дату.</returns>
        public static string GetSpan(
            string? span,
            bool showCurrentYear,
            IFormatProvider? provider = null)
        {
            if (string.IsNullOrWhiteSpace(span))
                return string.Empty;
            var span1 = span.AsSpan();
            int idx1 = span1.IndexOfAny(_SEP_DATES_CHARS);
            string part1;
            string? part2;
            if (idx1 >= 0)
            {
                part1 = span1[..idx1].Trim().ToString();
                part2 = span1[(idx1 + 1)..].Trim().ToString();
            }
            else
            {
                part1 = span1.Trim().ToString();
                part2 = null;
            }
            var d1 = part1.ToDateTime(provider);
            if (d1 is null)
                return string.Empty;
            var d2 = part2.ToDateTime(provider);
            return GetSpan(d1.Value, d2, showCurrentYear);
        }

    }

}
