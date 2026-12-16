// rev 2026-12-09

using System.Xml.Serialization;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Глобальный шаблон визуальных метаданных для типовых полей схемы.
    /// </summary>
    public class FaceXml
        : _FaceXml_Base
    {
        /// <summary>
        /// Служебный комментарий разработчика.
        /// </summary>
        [XmlAttribute("rem")]
        public string? Rem { get; set; }
    }



    /// <summary>
	/// Базовый класс для описания визуальных метаданных поля или шаблона отображения.
	/// </summary>
	public abstract class _FaceXml_Base
    {
        /// <summary>
        /// Системное имя поля или шаблона.
        /// </summary>
        [XmlAttribute("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Отображаемый заголовок.
        /// </summary>
        [XmlAttribute("title")]
        public string? Title { get; set; }

        /// <summary>
        /// Сокращенный заголовок для компактных представлений.
        /// </summary>
        [XmlAttribute("short")]
        public string? Short { get; set; }

        /// <summary>
        /// Подробное описание или подсказка.
        /// </summary>
        [XmlAttribute("description")]
        public string? Description { get; set; }

        /// <summary>
        /// Пример заполнения значения.
        /// </summary>
        [XmlAttribute("sample")]
        public string? Sample { get; set; }

        /// <summary>
        /// Ссылка на связанную документацию или ресурс.
        /// </summary>
        [XmlAttribute("link")]
        public string? Link { get; set; }
    }

}
