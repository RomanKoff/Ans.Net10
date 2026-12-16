// rev 2026-12-09

using System.Xml.Serialization;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Точка расширения для внедрения пользовательского кода в генерируемые артефакты.
    /// </summary>
    public class ExtentionXml
    {
        /// <summary>
        /// Целевой слой или файл генерации.
        /// </summary>
        [XmlAttribute("target")]
        public string Target { get; set; } = string.Empty;

        /// <summary>
        /// Ключ точки вставки внутри целевого слоя.
        /// </summary>
        [XmlAttribute("key")]
        public string Key { get; set; } = string.Empty;

        /// <summary>
        /// Текстовое содержимое вставки кода.
        /// </summary>
        [XmlText]
        public string? Value { get; set; }

        /// <summary>
        /// Служебный комментарий разработчика.
        /// </summary>
        [XmlAttribute("rem")]
        public string? Rem { get; set; }
    }

}
