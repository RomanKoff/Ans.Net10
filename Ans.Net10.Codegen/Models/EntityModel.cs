// rev 2026-12-29

using Ans.Net10.Codegen.Xml;

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Обогащенная семантическая модель сущности (таблицы) приложения.
    /// </summary>
    public sealed class EntityModel
        : _EntityModel_Base
    {
        /// <summary>
        /// Короткое системное имя сущности из XML (например, <c>City</c>).
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Короткое системное имя сущности во множественном числе (например, <c>Cities</c>).
        /// </summary>
        public required string PluralName { get; init; }

        /// <summary>
        /// Полное иерархическое системное имя сущности (например, <c>IntCountryCity</c>).
        /// </summary>
        public required string FullName { get; init; }

        /// <summary>
        /// Полное иерархическое имя во множественном числе (например, <c>IntCountryCities</c>).
        /// </summary>
        public required string FullPluralName { get; init; }

        /// <summary>
        /// Логический каталог, которому принадлежит сущность.
        /// </summary>
        public required CatalogModel Catalog { get; init; }

        /// <summary>
        /// Родительская сущность для вложенных таблиц (Master-Detail), иначе <see langword="null"/>.
        /// </summary>
        public EntityModel? ParentEntity { get; init; }

        /// <summary>
        /// Имя колонки внешнего ключа на родительскую сущность (например, <c>MasterPtr</c>).
        /// </summary>
        public string? ParentPtrName { get; init; }

        /// <summary>
        /// Имя навигационного свойства на родительскую сущность (например, <c>Ref_Master</c>).
        /// </summary>
        public string? ParentRefName { get; init; }

        /// <summary>
        /// Вложенные дочерние сущности.
        /// </summary>
        public required IReadOnlyList<EntityModel> ChildEntities { get; init; }

        /// <summary>
        /// Связи многие-ко-многим, исходящие из текущей сущности.
        /// </summary>
        public required IReadOnlyList<ManyRefModel> ManyRefs { get; init; }

        /// <summary>
        /// Входящие ссылки (<see cref="PropertyTypeEnum.Reference"/>) от других сущностей на текущую.
        /// </summary>
        public List<PropertyModel> IncomingReferences { get; } = [];

        /// <summary>
        /// Тип организации записей сущности.
        /// </summary>
        public required EntityTypeEnum Type { get; init; }

        /// <summary>
        /// Флаги запрещенных операций над сущностью.
        /// </summary>
        public required ProhibitFlags Prohibits { get; init; }

        /// <summary>
        /// Целевое представление после успешного добавления записи.
        /// </summary>
        public required AfterAddEnum AfterAdd { get; init; }
    }



    /// <summary>
	/// Базовая семантическая модель для сущностей и расширенных связей многие-ко-многим.
	/// </summary>
	public abstract class _EntityModel_Base
    {
        /// <summary>
        /// Обогащенные свойства (поля) сущности.
        /// </summary>
        public required IReadOnlyList<PropertyModel> Properties { get; init; }

        /// <summary>
        /// Пользовательские вставки кода, сгруппированные по ключу <c>(Target, Key)</c>.
        /// </summary>
        public required IReadOnlyDictionary<(string Target, string Key), IReadOnlyList<string>> Extentions { get; init; }

        /// <summary>
        /// Признак генерации полей аудита (<c>DateCreate</c>, <c>UserCreate</c>, <c>DateUpdate</c>, <c>UserUpdate</c>).
        /// </summary>
        public required bool UseInfo { get; init; }

        /// <summary>
        /// Количество элементов на странице списка (0 — значение по умолчанию).
        /// </summary>
        public required int ItemsOnPage { get; init; }

        /// <summary>
        /// Признак скрытия сущности из стандартной навигации.
        /// </summary>
        public required bool IsHidden { get; init; }

        /// <summary>
        /// Варианты названия сущности в падежах.
        /// </summary>
        public required EntityHeaders Headers { get; init; }

        /// <summary>
        /// Признак исключения элемента из генерации Web API (<c>no-api="true"</c>).
        /// </summary>
        public required bool IsApiExcluded { get; init; }

        /// <summary>
        /// Описание назначения сущности.
        /// </summary>
        public string? Description { get; init; }

        /// <summary>
        /// Правила сортировки записей по умолчанию.
        /// </summary>
        public required IReadOnlyList<SortRule> Sorting { get; init; }

        /// <summary>
        /// Признак сущности, доступной только для чтения.
        /// </summary>
        public required bool IsReadonly { get; init; }

        /// <summary>
        /// Правила сортировки для справочника <c>RegistryList</c>.
        /// </summary>
        public required IReadOnlyList<SortRule> RegSorting { get; init; }

        /// <summary>
        /// Имя пользовательского представления списка.
        /// </summary>
        public string? CustomViewList { get; init; }

        /// <summary>
        /// Имя пользовательского представления добавления.
        /// </summary>
        public string? CustomViewAdd { get; init; }

        /// <summary>
        /// Имя пользовательского представления редактирования.
        /// </summary>
        public string? CustomViewEdit { get; init; }

        /// <summary>
        /// Имя пользовательского представления удаления.
        /// </summary>
        public string? CustomViewDelete { get; init; }

        /// <summary>
        /// Выражение извлечения отображаемого заголовка элемента.
        /// </summary>
        public required string FuncTitle { get; init; }

        /// <summary>
        /// Выражение извлечения заголовка для форм редактирования и удаления.
        /// </summary>
        public required string FuncViewTitle { get; init; }

        /// <summary>
        /// Имя дополнительного интерфейса, реализуемого моделью.
        /// </summary>
        public string? Interface { get; init; }
    }

}
