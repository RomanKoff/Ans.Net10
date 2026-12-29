// rev 2026-12-29

using System.Xml.Serialization;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Описание логического каталога (модуля) сущностей.
    /// </summary>
    public class CatalogXml
    {
        /// <summary>
        /// Коллекция корневых сущностей каталога.
        /// </summary>
        [XmlElement("entity")]
        public List<EntityXml> Entities { get; set; } = [];

        /// <summary>
        /// Системное имя каталога.
        /// </summary>
        [XmlAttribute("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Отображаемый заголовок каталога.
        /// </summary>
        [XmlAttribute("title")]
        public string? Title { get; set; }

        /// <summary>
        /// Флаг скрытия поля в Web API.
        /// </summary>
        [XmlAttribute("no-api")]
        public bool NoApi { get; set; }

        /// <summary>
        /// Служебный комментарий разработчика.
        /// </summary>
        [XmlAttribute("rem")]
        public string? Rem { get; set; }
    }

}
