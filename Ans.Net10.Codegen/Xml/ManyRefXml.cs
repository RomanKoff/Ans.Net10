// rev 2026-12-09

using System.Xml.Serialization;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Описание связи многие-ко-многим с целевой сущностью.
    /// </summary>
    public class ManyRefXml
        : _EntityXml_Base
    {
        /// <summary>
        /// Полное системное имя целевой сущности (включая префикс каталога).
        /// </summary>
        [XmlAttribute("target")]
        public string Target { get; set; } = string.Empty;

        /// <summary>
        /// Признак расширенной связи, обрабатываемой как самостоятельная подчиненная сущность.
        /// </summary>
        [XmlAttribute("ext")]
        public bool Ext { get; set; }
    }

}
