// rev 2026-12-28

using System.Globalization;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Вспомогательный класс для управления региональными настройками (культурой) приложения.
    /// </summary>
    public static class SuppCulture
    {

        /* methods */


        /// <summary>
        /// Устанавливает заданную культуру для текущего потока и его асинхронного контекста.
        /// </summary>
        /// <param name="culture">Объект информации о культуре <see cref="CultureInfo"/>.</param>
        public static void SetCulture(
            CultureInfo culture)
        {
            ArgumentNullException.ThrowIfNull(culture);
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;
        }


        /// <summary>
        /// Устанавливает культуру по её строковому имени (например, <c>"ru-RU"</c> или <c>"en-US"</c>).
        /// </summary>
        /// <param name="culture">Строковое имя (идентификатор) целевой культуры.</param>
        public static void SetCulture(
            string culture)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(culture);
            SetCulture(new CultureInfo(culture));
        }

    }

}
