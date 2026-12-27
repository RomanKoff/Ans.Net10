// rev 2026-12-27

using Ans.Net10.Common.Resources;
using System.Resources;

namespace Ans.Net10.Common
{

    /// <summary>
    /// Хелпер для каскадного извлечения и объединения метаданных отображения полей 
    /// из менеджеров локализованных ресурсов (<see cref="ResourceManager"/>).
    /// </summary>
    public class ResourcesHelper
    {

        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="ResourcesHelper"/>,
        /// дополняя переданные ресурсы базовым ресурсом <see cref="Ans.Net10.Common.Resources.Faces"/>.
        /// </summary>
        /// <param name="resources">
        /// Список дополнительных менеджеров ресурсов для поиска метаданных.
        /// </param>
        public ResourcesHelper(
            params ResourceManager[] resources)
        {
            Resources = GetFormResourceManagers(resources);
        }


        /* readonly properties */


        /// <summary>
        /// Возвращает каскадный массив используемых менеджеров ресурсов.
        /// </summary>
        /// <value>
        /// Массив объектов <see cref="ResourceManager"/>, упорядоченный по приоритету поиска.
        /// </value>
        public ResourceManager[] Resources { get; }


        /* functions */


        /// <summary>
        /// Формирует и возвращает каскадный массив менеджеров ресурсов, объединяя переданные ресурсы 
        /// со стандартным базовым менеджером ресурсов локализации интерфейсов полей <see cref="Ans.Net10.Common.Resources.Faces"/>.
        /// </summary>
        /// <param name="resources">Набор дополнительных пользовательских менеджеров ресурсов локализации.</param>
        /// <returns>
        /// Объединенный массив <see cref="ResourceManager"/>, готовый для каскадного поиска метаданных.
        /// </returns>
        public static ResourceManager[] GetFormResourceManagers(
            params ResourceManager[] resources)
        {
            return [.. resources ?? [], Faces.ResourceManager];
        }


        /// <summary>
        /// Каскадно собирает метаданные поля из всех зарегистрированных ресурсов в порядке их приоритета. 
        /// Каждый атрибут берется из первого ресурса (слева направо), в котором он задан и не пуст.
        /// </summary>
        /// <param name="key">Ключ (имя поля) для поиска в ресурсах.</param>
        /// <returns>
        /// Заполненный объект <see cref="CrudFace"/>, содержащий объединенные метаданные поля, 
        /// или <see langword="null"/>, если параметр <paramref name="key"/> равен <see langword="null"/>.
        /// </returns>
        public CrudFace? GetCrudFace(
            string? key)
        {
            if (key is null)
                return null;
            string titleRaw1 = string.Empty;
            string shortTitleRaw1 = string.Empty;
            string description1 = string.Empty;
            string sample1 = string.Empty;
            string helpLink1 = string.Empty;
            if (Resources is not null)
            {
                foreach (var resource1 in Resources)
                {
                    if (resource1 is null)
                        continue;
                    var s1 = resource1.GetString(key);
                    if (string.IsNullOrEmpty(s1))
                        continue;
                    var parser1 = new StringParser(s1);
                    titleRaw1 = _pick(parser1, 0, titleRaw1);
                    shortTitleRaw1 = _pick(parser1, 1, shortTitleRaw1);
                    description1 = _pick(parser1, 2, description1);
                    sample1 = _pick(parser1, 3, sample1);
                    helpLink1 = _pick(parser1, 4, helpLink1);
                }
            }
            return new CrudFace(
                key, titleRaw1, shortTitleRaw1, description1, sample1, helpLink1);
        }


        /* privates */


        private static string _pick(
            StringParser parser,
            int index,
            string current)
        {
            if (!string.IsNullOrEmpty(current))
                return current;
            var val1 = parser.Get(index);
            return !string.IsNullOrEmpty(val1) ? val1 : current;
        }

    }

}
