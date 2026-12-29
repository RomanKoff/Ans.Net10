// rev 2026-12-29

using Ans.Net10.Codegen.Xml;

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Обогащенная семантическая модель свойства (поля) сущности.
    /// </summary>
    public partial class PropertyModel
    {
        /// <summary>
        /// Системное имя свойства в схеме.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Имя колонки в базе данных (для ссылок содержит суффикс <c>Ptr</c>).
        /// </summary>
        public required string ColumnName { get; init; }

        /// <summary>
        /// Признак исключения элемента из генерации Web API (<c>no-api="true"</c>).
        /// </summary>
        public required bool IsApiExcluded { get; init; }

        /// <summary>
        /// Имя навигационного свойства (для ссылок содержит префикс <c>Ref_</c>, иначе <see langword="null"/>).
        /// </summary>
        public string? NavPropertyName { get; init; }

        /// <summary>
        /// Отображаемый заголовок поля.
        /// </summary>
        public required string Title { get; init; }

        /// <summary>
        /// Сокращенный заголовок поля.
        /// </summary>
        public required string Short { get; init; }

        /// <summary>
        /// Подробное описание или подсказка поля.
        /// </summary>
        public string? Description { get; init; }

        /// <summary>
        /// Пример заполнения значения.
        /// </summary>
        public string? Sample { get; init; }

        /// <summary>
        /// Ссылка на документацию или внешний ресурс.
        /// </summary>
        public string? Link { get; init; }

        /// <summary>
        /// Тип данных свойства в схеме.
        /// </summary>
        public required PropertyTypeEnum Type { get; init; }

        /// <summary>
        /// Режим ограничения значения свойства.
        /// </summary>
        public required PropertyModeEnum Mode { get; init; }

        /// <summary>
        /// Базовый тип C# без учета nullability (например, <c>string</c>, <c>int</c>, <c>DateOnly</c>).
        /// </summary>
        public required string CSharpBaseType { get; init; }

        /// <summary>
        /// Итоговый тип C# с учетом nullability (например, <c>string?</c>, <c>int</c>).
        /// </summary>
        public required string CSharpType { get; init; }

        /// <summary>
        /// Признак допустимости значения <see langword="null"/>.
        /// </summary>
        public required bool IsNullable { get; init; }

        /// <summary>
        /// Признак обязательного поля (<c>Required</c>, <c>Unique</c> или <c>AbsoluteUnique</c>).
        /// </summary>
        public required bool IsRequired { get; init; }

        /// <summary>
        /// Признак уникальности значения в пределах родительской области (<c>Unique</c>).
        /// </summary>
        public required bool IsUnique { get; init; }

        /// <summary>
        /// Признак глобальной уникальности значения по всей таблице (<c>AbsoluteUnique</c>).
        /// </summary>
        public required bool IsAbsoluteUnique { get; init; }

        /// <summary>
		/// Минимальная длина строкового значения.
		/// </summary>
		public int? LengthMin { get; init; }

        /// <summary>
        /// Максимальная длина строкового значения (вычисленная из типа или заданная явно).
        /// </summary>
        public int? LengthMax { get; init; }

        /// <summary>
        /// Регулярное выражение для валидации.
        /// </summary>
        public string? Regex { get; init; }

        /// <summary>
        /// Флаги скрытия поля в представлениях.
        /// </summary>
        public required PropertyHideFlags Hide { get; init; }

        /// <summary>
        /// Флаги режима только для чтения в формах ввода.
        /// </summary>
        public required PropertyReadonlyFlags Readonly { get; init; }

        /// <summary>
        /// Признак автоматического включения связанной сущности (<c>Include</c>).
        /// </summary>
        public required bool RefIncluding { get; init; }

        /// <summary>
        /// Целевая сущность для свойств типа <see cref="PropertyTypeEnum.Reference"/>.
        /// </summary>
        public EntityModel? TargetEntity { get; set; }

        /// <summary>
        /// Модель перечисления для свойств типа <see cref="PropertyTypeEnum.Enum"/> и <see cref="PropertyTypeEnum.Set"/>.
        /// </summary>
        public EnumModel? Enum { get; init; }

        /// <summary>
        /// Описание отображаемого поля дочерней сущности для мастер-таблиц.
        /// </summary>
        public ShowSlavesInfo? ShowSlaves { get; init; }

        /// <summary>
        /// Пользовательское SQL-выражение значения по умолчанию или вычисления.
        /// </summary>
        public string? FuncSql { get; init; }

        /// <summary>
        /// Выражение инициализации при открытии формы добавления.
        /// </summary>
        public string? FuncInitAdd { get; init; }

        /// <summary>
        /// Выражение обработки при добавлении записи.
        /// </summary>
        public string? FuncAdd { get; init; }

        /// <summary>
        /// Выражение обработки при редактировании записи.
        /// </summary>
        public string? FuncEdit { get; init; }

        /// <summary>
        /// Функция нормализации значения перед сохранением.
        /// </summary>
        public string? FuncFix { get; init; }

        /// <summary>
        /// Функция декодирования перед отображением в форме редактирования.
        /// </summary>
        public string? FuncDecodeEdit { get; init; }

        /// <summary>
        /// Функция декодирования для представлений просмотра.
        /// </summary>
        public string? FuncDecodeView { get; init; }

        /// <summary>
        /// Функция кодирования перед сохранением в хранилище.
        /// </summary>
        public string? FuncEncodeSave { get; init; }

        /// <summary>
        /// Общий шаблон элемента управления.
        /// </summary>
        public string? Ctrl { get; init; }

        /// <summary>
        /// Шаблон ячейки таблицы списка (с учетом фолбэка на <see cref="Ctrl"/>).
        /// </summary>
        public string? CtrlCell { get; init; }

        /// <summary>
        /// Шаблон отображения в режиме просмотра (с учетом фолбэка на <see cref="Ctrl"/>).
        /// </summary>
        public string? CtrlView { get; init; }

        /// <summary>
        /// Шаблон элемента в форме редактирования (с учетом фолбэка на <see cref="Ctrl"/>).
        /// </summary>
        public string? CtrlEdit { get; init; }

        /// <summary>
        /// CSS-классы ячейки списка.
        /// </summary>
        public string? CtrlCellCss { get; init; }

        /// <summary>
        /// CSS-классы элемента просмотра.
        /// </summary>
        public string? CtrlViewCss { get; init; }

        /// <summary>
        /// CSS-классы элемента редактирования.
        /// </summary>
        public string? CtrlEditCss { get; init; }

        /// <summary>
        /// Максимальная ширина текстового блока.
        /// </summary>
        public int? CtrlTextMw { get; init; }

        /// <summary>
        /// Имя пользовательского справочника <c>RegistryList</c>.
        /// </summary>
        public string? CtrlReg { get; init; }

        /// <summary>
        /// Режим отображения элементов справочника.
        /// </summary>
        public required CtrlRegModeEnum CtrlRegMode { get; init; }
    }

}
