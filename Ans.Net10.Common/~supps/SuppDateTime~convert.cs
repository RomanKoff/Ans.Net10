// rev 2026-12-28

using System.Globalization;

namespace Ans.Net10.Common
{

    public static partial class SuppDateTime
    {

        /* consts */


        public const long MIN_UNIX_SECONDS = -62135596800L;
        public const long MAX_UNIX_SECONDS = 253402300799L;
        public const long MIN_UNIX_MILLISECONDS = -62135596800000L;
        public const long MAX_UNIX_MILLISECONDS = 253402300799999L;


        /* functions */


        /// <summary>
        /// Преобразует Unix-таймстамп (в секундах) в локальное системное время.
        /// </summary>
        /// <param name="value">Значение таймстампа в секундах.</param>
        /// <returns>Объект <see cref="DateTime"/> в локальном часовом поясе.</returns>
        public static DateTime GetDateTimeFromUnixTimeStamp(
            double value)
        {
            if (!double.IsFinite(value)
                || value < MIN_UNIX_SECONDS
                || value > MAX_UNIX_SECONDS)
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Unix timestamp in seconds is out of valid DateTimeOffset range.");
            return DateTimeOffset.FromUnixTimeSeconds((long)value).DateTime.ToLocalTime();
        }


        /// <summary>
        /// Преобразует nullable Unix-таймстамп (в секундах) в локальное системное время.
        /// </summary>
        /// <param name="value">Значение таймстампа в секундах или <see langword="null"/>.</param>
        /// <returns>Объект <see cref="DateTime"/> в локальном часовом поясе или <see langword="null"/>, если входное значение отсутствовало или выходит за допустимые границы.</returns>
        public static DateTime? GetDateTimeFromUnixTimeStamp(
            double? value)
        {
            if (value is null
                || !double.IsFinite(value.Value)
                || value.Value < MIN_UNIX_SECONDS
                || value.Value > MAX_UNIX_SECONDS)
                return null;
            return DateTimeOffset.FromUnixTimeSeconds((long)value.Value).DateTime.ToLocalTime();
        }


        /// <summary>
        /// Преобразует Java/JavaScript-таймстамп (в миллисекундах) в локальное системное время.
        /// </summary>
        /// <param name="value">Значение таймстампа в миллисекундах.</param>
        /// <returns>Объект <see cref="DateTime"/> в локальном часовом поясе.</returns>
        public static DateTime GetDateTimeFromJavaTimeStamp(
            double value)
        {
            if (!double.IsFinite(value)
                || value < MIN_UNIX_MILLISECONDS
                || value > MAX_UNIX_MILLISECONDS)
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Unix timestamp in milliseconds is out of valid DateTimeOffset range.");
            return DateTimeOffset.FromUnixTimeMilliseconds((long)value).DateTime.ToLocalTime();
        }


        /// <summary>
        /// Преобразует nullable Java/JavaScript-таймстамп (в миллисекундах) в локальное системное время.
        /// </summary>
        /// <param name="value">Значение таймстампа в миллисекундах или <see langword="null"/>.</param>
        /// <returns>Объект <see cref="DateTime"/> в локальном часовом поясе или <see langword="null"/>, если входное значение отсутствовало или выходит за допустимые границы.</returns>
        public static DateTime? GetDateTimeFromJavaTimeStamp(
            double? value)
        {
            if (value is null
                || !double.IsFinite(value.Value)
                || value.Value < MIN_UNIX_MILLISECONDS
                || value.Value > MAX_UNIX_MILLISECONDS)
                return null;
            return DateTimeOffset.FromUnixTimeMilliseconds((long)value.Value).DateTime.ToLocalTime();
        }


        /// <summary>
        /// Возвращает дату из короткой строки в стандартном универсальном формате "yyyy-MM-dd".
        /// </summary>
        /// <param name="value">Строка с датой универсального формата. Допускает значение <see langword="null"/>.</param>
        /// <returns>Объект <see cref="DateTime"/> или <see langword="null"/>, если строка пуста, имеет некорректную длину или не соответствует формату.</returns>
        public static DateTime? GetDateFromUniDate(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length != 10)
                return null;
            return DateTime.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate)
                ? parsedDate
                : null;
        }


        /// <summary>
        /// Возвращает дату из короткой строки в специализированном внутреннем формате "yyyy-'0'MM-dd".
        /// </summary>
        /// <param name="value">Строка с датой формата AnsDate. Допускает значение <see langword="null"/>.</param>
        /// <returns>Объект <see cref="DateTime"/> или <see langword="null"/>, если строка пуста, имеет некорректную длину или не соответствует формату <see cref="ANS_DATE_FORMAT"/>.</returns>
        public static DateTime? GetDateFromAnsDate(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length != 11)
                return null;
            return DateTime.TryParseExact(
                value,
                ANS_DATE_FORMAT,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDate)
                ? parsedDate
                : null;
        }

    }

}
