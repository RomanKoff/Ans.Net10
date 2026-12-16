// rev 2026-12-09

using System.Xml.Serialization;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Описание глобального перечисления в схеме данных.
    /// </summary>
    public class EnumXml
    {
        /// <summary>
        /// Системное имя перечисления.
        /// </summary>
        [XmlAttribute("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Строка определения элементов перечисления (например, <c>0=None;1=Active</c>).
        /// </summary>
        [XmlAttribute("data")]
        public string? Data { get; set; }

        /// <summary>
        /// Строка локализованных названий элементов перечисления.
        /// </summary>
        [XmlAttribute("localization")]
        public string? Localization { get; set; }

        /// <summary>
        /// Служебный комментарий разработчика.
        /// </summary>
        [XmlAttribute("rem")]
        public string? Rem { get; set; }
    }

}
