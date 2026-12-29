// rev 2026-12-29

using System.Xml.Serialization;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Корневой элемент XML-описания схемы данных приложения.
    /// </summary>
    [XmlRoot("schema", Namespace = SchemaXml.XmlNamespace)]
    public class SchemaXml
    {
        /// <summary>
        /// Пространство имен XML схемы кодогенератора.
        /// </summary>
        public const string XmlNamespace = "urn:ans:net10:codegen:schema";

        /// <summary>
        /// Глобальные шаблоны отображения полей.
        /// </summary>
        [XmlElement("face")]
        public List<FaceXml> Faces { get; set; } = [];

        /// <summary>
        /// Глобальные перечисления схемы.
        /// </summary>
        [XmlElement("enum")]
        public List<EnumXml> Enums { get; set; } = [];

        /// <summary>
        /// Каталоги сущностей приложения.
        /// </summary>
        [XmlElement("catalog")]
        public List<CatalogXml> Catalogs { get; set; } = [];

        /// <summary>
        /// Номер версии генерируемого Web API.
        /// </summary>
        [XmlAttribute("api-version")]
        public int ApiVersion { get; init; } = 1;
    }

}
