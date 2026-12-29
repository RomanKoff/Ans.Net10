// rev 2026-12-29

using System.Xml.Serialization;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Описание сущности (таблицы) в каталоге схемы данных.
    /// </summary>
    public class EntityXml
        : _EntityXml_Base
    {
        /// <summary>
        /// Вложенные дочерние сущности (связь один-ко-многим).
        /// </summary>
        [XmlElement("entity")]
        public List<EntityXml> Entities { get; set; } = [];

        /// <summary>
        /// Связи многие-ко-многим с другими сущностями.
        /// </summary>
        [XmlElement("manyref")]
        public List<ManyRefXml> ManyRefs { get; set; } = [];

        /// <summary>
        /// Системное имя сущности.
        /// </summary>
        [XmlAttribute("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Тип организации записей сущности.
        /// </summary>
        [XmlAttribute("type")]
        public EntityTypeEnum Type { get; set; } = EntityTypeEnum.Normal;

        /// <summary>
        /// Флаги запрещенных операций (<c>a</c>, <c>e</c>, <c>d</c>).
        /// </summary>
        [XmlAttribute("prohibits")]
        public string? Prohibits { get; set; }

        /// <summary>
        /// Целевое представление после успешного добавления записи.
        /// </summary>
        [XmlAttribute("after-add")]
        public AfterAddEnum AfterAdd { get; set; } = AfterAddEnum.List;
    }



    /// <summary>
    /// Тип сущности в схеме данных.
    /// </summary>
    public enum EntityTypeEnum
    {
        /// <summary>
        /// Обычная плоская таблица.
        /// </summary>
        Normal,

        /// <summary>
        /// Иерархическая древовидная сущность.
        /// </summary>
        Tree,

        /// <summary>
        /// Сущность с поддержкой пользовательской сортировки.
        /// </summary>
        Ordered
    }



    /// <summary>
    /// Целевое представление после добавления новой записи.
    /// </summary>
    public enum AfterAddEnum
    {
        /// <summary>
        /// Переход к списку записей.
        /// </summary>
        List,

        /// <summary>
        /// Переход к редактированию созданной записи.
        /// </summary>
        Edit
    }



    /// <summary>
    /// Базовый класс для сущностей и расширенных связей многие-ко-многим.
    /// </summary>
    public abstract class _EntityXml_Base
    {
        /// <summary>
        /// Коллекция свойств (полей) сущности.
        /// </summary>
        [XmlElement("property")]
        public List<PropertyXml> Properties { get; set; } = [];

        /// <summary>
        /// Коллекция пользовательских расширений кода.
        /// </summary>
        [XmlElement("extention")]
        public List<ExtentionXml> Extentions { get; set; } = [];

        /// <summary>
        /// Признак генерации метаданных аудита создания и изменения записи.
        /// </summary>
        [XmlAttribute("useinfo")]
        public bool UseInfo { get; set; }

        /// <summary>
        /// Количество элементов на странице списка (0 — по умолчанию).
        /// </summary>
        [XmlAttribute("items-on-page")]
        public int ItemsOnPage { get; set; }

        /// <summary>
        /// Признак скрытия сущности из стандартной навигации.
        /// </summary>
        [XmlAttribute("hidden")]
        public bool Hidden { get; set; }

        /// <summary>
        /// Варианты названия сущности в падежах (формат <c>Ед|Множ|Род</c>).
        /// </summary>
        [XmlAttribute("headers")]
        public string? Headers { get; set; }

        /// <summary>
        /// Описание назначения сущности.
        /// </summary>
        [XmlAttribute("description")]
        public string? Description { get; set; }

        /// <summary>
        /// Правила сортировки по умолчанию.
        /// </summary>
        [XmlAttribute("sorting")]
        public string? Sorting { get; set; }

        /// <summary>
        /// Признак сущности, доступной только для чтения.
        /// </summary>
        [XmlAttribute("readonly")]
        public bool Readonly { get; set; }

        /// <summary>
        /// Флаг скрытия поля в Web API.
        /// </summary>
        [XmlAttribute("no-api")]
        public bool NoApi { get; set; }

        /// <summary>
        /// Правила сортировки для справочника <c>RegistryList</c>.
        /// </summary>
        [XmlAttribute("reg-sorting")]
        public string? RegSorting { get; set; }

        /// <summary>
        /// Имя пользовательского представления списка.
        /// </summary>
        [XmlAttribute("custom-view-list")]
        public string? CustomViewList { get; set; }

        /// <summary>
        /// Имя пользовательского представления добавления записи.
        /// </summary>
        [XmlAttribute("custom-view-add")]
        public string? CustomViewAdd { get; set; }

        /// <summary>
        /// Имя пользовательского представления редактирования записи.
        /// </summary>
        [XmlAttribute("custom-view-edit")]
        public string? CustomViewEdit { get; set; }

        /// <summary>
        /// Имя пользовательского представления удаления записи.
        /// </summary>
        [XmlAttribute("custom-view-delete")]
        public string? CustomViewDelete { get; set; }

        /// <summary>
        /// Выражение извлечения отображаемого заголовка элемента.
        /// </summary>
        [XmlAttribute("func-title")]
        public string? FuncTitle { get; set; }

        /// <summary>
        /// Выражение извлечения заголовка элемента для форм редактирования и удаления.
        /// </summary>
        [XmlAttribute("func-view-title")]
        public string? FuncViewTitle { get; set; }

        /// <summary>
        /// Имя дополнительного интерфейса, реализуемого моделью сущности.
        /// </summary>
        [XmlAttribute("interface")]
        public string? Interface { get; set; }

        /// <summary>
        /// Служебный комментарий разработчика.
        /// </summary>
        [XmlAttribute("rem")]
        public string? Rem { get; set; }
    }

}
