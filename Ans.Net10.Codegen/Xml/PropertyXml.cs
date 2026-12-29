// rev 2026-12-29

using System.Xml.Serialization;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Описание свойства (поля) сущности или расширенной связи в схеме данных.
    /// </summary>
    public class PropertyXml
        : _FaceXml_Base
    {
        /// <summary>
        /// Тип данных свойства.
        /// </summary>
        [XmlAttribute("type")]
        public PropertyTypeEnum Type { get; set; }

        /// <summary>
        /// Режим ограничения значения свойства.
        /// </summary>
        [XmlAttribute("mode")]
        public PropertyModeEnum Mode { get; set; } = PropertyModeEnum.Normal;

        /// <summary>
        /// Отображаемое поле из дочерней таблицы (только для мастер-таблиц).
        /// </summary>
        [XmlAttribute("show-slaves")]
        public string? ShowSlaves { get; set; }

        /// <summary>
        /// Флаги скрытия поля в представлениях (<c>l</c>, <c>a</c>, <c>e</c>, <c>d</c>).
        /// </summary>
        [XmlAttribute("hide")]
        public string? Hide { get; set; }

        /// <summary>
        /// Флаг скрытия поля в Web API.
        /// </summary>
        [XmlAttribute("no-api")]
        public bool NoApi { get; set; }

        /// <summary>
        /// Флаги режима только для чтения (<c>a</c>, <c>e</c>).
        /// </summary>
        [XmlAttribute("readonly")]
        public string? Readonly { get; set; }

        /// <summary>
        /// Признак автоматического включения связанной сущности при загрузке.
        /// </summary>
        [XmlAttribute("ref-including")]
        public bool RefIncluding { get; set; } = true;

        /// <summary>
        /// Явный признак допустимости значения <see langword="null"/>.
        /// </summary>
        [XmlAttribute("nullable")]
        public bool Nullable { get; set; }

        /// <summary>
        /// Указывает, был ли атрибут <c>nullable</c> явно задан в XML.
        /// </summary>
        [XmlIgnore]
        public bool NullableSpecified { get; set; }

        /// <summary>
        /// Минимальная длина строкового значения.
        /// </summary>
        [XmlAttribute("length-min")]
        public int LengthMin { get; set; }

        /// <summary>
        /// Указывает, был ли атрибут <c>length-min</c> явно задан в XML.
        /// </summary>
        [XmlIgnore]
        public bool LengthMinSpecified { get; set; }

        /// <summary>
        /// Максимальная длина строкового значения.
        /// </summary>
        [XmlAttribute("length-max")]
        public int LengthMax { get; set; }

        /// <summary>
        /// Указывает, был ли атрибут <c>length-max</c> явно задан в XML.
        /// </summary>
        [XmlIgnore]
        public bool LengthMaxSpecified { get; set; }

        /// <summary>
        /// Регулярное выражение для валидации значения.
        /// </summary>
        [XmlAttribute("regex")]
        public string? Regex { get; set; }

        /// <summary>
        /// Локальное определение элементов перечисления.
        /// </summary>
        [XmlAttribute("enum-data")]
        public string? EnumData { get; set; }

        /// <summary>
        /// Локальное определение локализованных названий элементов перечисления.
        /// </summary>
        [XmlAttribute("enum-localization")]
        public string? EnumLocalization { get; set; }

        /// <summary>
		/// Пользовательское SQL-выражение вычисления или значения по умолчанию.
		/// </summary>
		[XmlAttribute("func-sql")]
        public string? FuncSql { get; set; }

        /// <summary>
        /// Выражение инициализации поля при открытии формы добавления.
        /// </summary>
        [XmlAttribute("func-init-add")]
        public string? FuncInitAdd { get; set; }

        /// <summary>
        /// Выражение обработки значения при добавлении записи.
        /// </summary>
        [XmlAttribute("func-add")]
        public string? FuncAdd { get; set; }

        /// <summary>
        /// Выражение обработки значения при редактировании записи.
        /// </summary>
        [XmlAttribute("func-edit")]
        public string? FuncEdit { get; set; }

        /// <summary>
        /// Функция нормализации значения перед сохранением.
        /// </summary>
        [XmlAttribute("func-fix")]
        public string? FuncFix { get; set; }

        /// <summary>
        /// Функция декодирования значения перед отображением в форме редактирования.
        /// </summary>
        [XmlAttribute("func-decode-edit")]
        public string? FuncDecodeEdit { get; set; }

        /// <summary>
        /// Функция декодирования значения для представлений просмотра.
        /// </summary>
        [XmlAttribute("func-decode-view")]
        public string? FuncDecodeView { get; set; }

        /// <summary>
        /// Функция кодирования значения перед сохранением в хранилище.
        /// </summary>
        [XmlAttribute("func-encode-save")]
        public string? FuncEncodeSave { get; set; }

        /// <summary>
        /// Общий шаблон элемента управления для поля.
        /// </summary>
        [XmlAttribute("ctrl")]
        public string? Ctrl { get; set; }

        /// <summary>
        /// Шаблон отображения ячейки в таблице списка.
        /// </summary>
        [XmlAttribute("ctrl-cell")]
        public string? CtrlCell { get; set; }

        /// <summary>
        /// Шаблон отображения поля в режиме просмотра.
        /// </summary>
        [XmlAttribute("ctrl-view")]
        public string? CtrlView { get; set; }

        /// <summary>
        /// Шаблон элемента управления в форме редактирования.
        /// </summary>
        [XmlAttribute("ctrl-edit")]
        public string? CtrlEdit { get; set; }

        /// <summary>
        /// CSS-классы ячейки в таблице списка.
        /// </summary>
        [XmlAttribute("ctrl-cell-css")]
        public string? CtrlCellCss { get; set; }

        /// <summary>
        /// CSS-классы элемента в режиме просмотра.
        /// </summary>
        [XmlAttribute("ctrl-view-css")]
        public string? CtrlViewCss { get; set; }

        /// <summary>
        /// CSS-классы элемента управления в форме редактирования.
        /// </summary>
        [XmlAttribute("ctrl-edit-css")]
        public string? CtrlEditCss { get; set; }

        /// <summary>
        /// Максимальная ширина текстового блока в пикселях или условных единицах.
        /// </summary>
        [XmlAttribute("ctrl-text-mw")]
        public int CtrlTextMw { get; set; }

        /// <summary>
        /// Указывает, был ли атрибут <c>ctrl-text-mw</c> явно задан в XML.
        /// </summary>
        [XmlIgnore]
        public bool CtrlTextMwSpecified { get; set; }

        /// <summary>
        /// Имя пользовательского справочника <c>RegistryList</c> для поля.
        /// </summary>
        [XmlAttribute("ctrl-reg")]
        public string? CtrlReg { get; set; }

        /// <summary>
        /// Режим отображения элементов выбора из справочника.
        /// </summary>
        [XmlAttribute("ctrl-reg-mode")]
        public CtrlRegModeEnum CtrlRegMode { get; set; } = CtrlRegModeEnum.Auto;

        /// <summary>
        /// Служебный комментарий разработчика.
        /// </summary>
        [XmlAttribute("rem")]
        public string? Rem { get; set; }
    }



    /// <summary>
    /// Тип данных свойства в схеме.
    /// </summary>
    public enum PropertyTypeEnum
    {
        /// <summary>
        /// Строка длиной до 50 символов.
        /// </summary>
        Text50,

        /// <summary>
        /// Строка длиной до 100 символов.
        /// </summary>
        Text100,

        /// <summary>
        /// Строка длиной до 250 символов.
        /// </summary>
        Text250,

        /// <summary>
        /// Строка длиной до 400 символов.
        /// </summary>
        Text400,

        /// <summary>
        /// Текстовое поле произвольной длины.
        /// </summary>
        Text,

        /// <summary>
        /// Многострочный текст неограниченной длины.
        /// </summary>
        Memo,

        /// <summary>
        /// Строка имени или наименования.
        /// </summary>
        Name,

        /// <summary>
        /// Системный идентификатор в стиле PascalCase/snake_case.
        /// </summary>
        Varname,

        /// <summary>
        /// Адрес электронной почты.
        /// </summary>
        Email,

        /// <summary>
        /// 32-битное целое число.
        /// </summary>
        Int,

        /// <summary>
        /// 64-битное целое число.
        /// </summary>
        Long,

        /// <summary>
        /// Число с плавающей точкой одинарной точности.
        /// </summary>
        Float,

        /// <summary>
        /// Число с плавающей точкой двойной точности.
        /// </summary>
        Double,

        /// <summary>
        /// Десятичное число повышенной точности.
        /// </summary>
        Decimal,

        /// <summary>
        /// Локальные дата и время.
        /// </summary>
        DateTimeLocal,

        /// <summary>
        /// Дата и время в формате UTC.
        /// </summary>
        DateTimeUtc,

        /// <summary>
        /// Дата без времени.
        /// </summary>
        DateOnly,

        /// <summary>
        /// Время без даты.
        /// </summary>
        TimeOnly,

        /// <summary>
        /// Логическое значение.
        /// </summary>
        Bool,

        /// <summary>
        /// Перечисление.
        /// </summary>
        Enum,

        /// <summary>
        /// Битовый набор флагов.
        /// </summary>
        Set,

        /// <summary>
        /// Ссылка на другую сущность (внешний ключ).
        /// </summary>
        Reference,

        /// <summary>
        /// Глобальный уникальный идентификатор GUID.
        /// </summary>
        Guid,

        /// <summary>
        /// Строка в формате JSON.
        /// </summary>
        Json,
    }



    /// <summary>
    /// Режим ограничения значения свойства.
    /// </summary>
    public enum PropertyModeEnum
    {
        /// <summary>
        /// Обычное необязательное или стандартное поле.
        /// </summary>
        Normal,

        /// <summary>
        /// Обязательное для заполнения поле.
        /// </summary>
        Required,

        /// <summary>
        /// Уникальное значение в пределах родительской области.
        /// </summary>
        Unique,

        /// <summary>
        /// Глобально уникальное значение по всей таблице.
        /// </summary>
        AbsoluteUnique
    }



    /// <summary>
    /// Режим отображения элемента управления выбора из справочника.
    /// </summary>
    public enum CtrlRegModeEnum
    {
        /// <summary>
        /// Автоматический выбор компонента в зависимости от размера справочника.
        /// </summary>
        Auto,

        /// <summary>
        /// Отображение в виде списка радиокнопок или чекбоксов.
        /// </summary>
        Inputs,

        /// <summary>
        /// Отображение в виде выпадающего списка.
        /// </summary>
        Select
    }

}
