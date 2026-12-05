using Ans.Net10.Common;

namespace Ans.Net10.Codegen.Schema
{

    /// <summary>
    /// Представляет метаданные сущности (таблицы) в графе схемы генерации.
    /// </summary>
    public sealed class EntityNode(
        CatalogNode Catalog,
        EntityNode? Master,
        string RawName,
        string Name,
        int Level,
        SchemaEntityType EntityType,
        SchemaAfterAddAction AfterAdd,
        string? Prohibits,
        bool AddUseinfo,
        int ItemsOnPage,
        bool IsHidden,
        string? Headers,
        string? Description,
        string? Sorting,
        bool IsReadonly,
        string? RegistrySorting,
        string? CustomListView,
        string? CustomAddView,
        string? CustomEditView,
        string? CustomDeleteView,
        string? FuncTitle,
        string? FuncViewTitle,
        string? AdditionalInterface,
        string? Remark,
        bool IsManyref,
        bool IsExtendedManyref,
        string? ManyrefTarget)
    {

        /* readonly properties */


        /// <summary>
        /// Родительский каталог сущности.
        /// </summary>
        public CatalogNode Catalog { get; } = Catalog;


        /// <summary>
        /// Главная сущность (владелец), если данная сущность является подчиненной.
        /// </summary>
        public EntityNode? Master { get; } = Master;


        /// <summary>
        /// Исходное короткое имя сущности без префикса каталога.
        /// </summary>
        public string RawName { get; } = RawName;


        /// <summary>
        /// Полное программное имя сущности с учетом префикса каталога или владельца.
        /// </summary>
        public string Name { get; } = Name;


        /// <summary>
        /// Имя сущности во множественном числе на английском языке.
        /// </summary>
        public string NamePluralize
            => field ??= SuppLangEn.ToPlural(Name);


        /// <summary>
        /// Уровень вложенности сущности в иерархии подчинения.
        /// </summary>
        public int Level { get; } = Level;


        /// <summary>
        /// Структурный тип сущности (обычная, дерево, сортируемая).
        /// </summary>
        public SchemaEntityType EntityType { get; } = EntityType;


        /// <summary>
        /// Действие перехода после создания записи.
        /// </summary>
        public SchemaAfterAddAction AfterAdd { get; } = AfterAdd;


        /// <summary>
        /// Строка флагов запрещенных операций (<c>a</c>, <c>e</c>, <c>d</c>).
        /// </summary>
        public string? Prohibits { get; } = Prohibits;


        /// <summary>
        /// Признак генерации системных полей аудита создания и изменения записи.
        /// </summary>
        public bool AddUseinfo { get; } = AddUseinfo;


        /// <summary>
        /// Количество элементов на странице по умолчанию.
        /// </summary>
        public int ItemsOnPage { get; } = ItemsOnPage;


        /// <summary>
        /// Признак скрытия сущности из стандартной навигации.
        /// </summary>
        public bool IsHidden { get; } = IsHidden;


        /// <summary>
        /// Локализованные формы заголовков сущности.
        /// </summary>
        public string? Headers { get; } = Headers;


        /// <summary>
        /// Описание сущности.
        /// </summary>
        public string? Description { get; } = Description;


        /// <summary>
        /// Строка сортировки списка по умолчанию.
        /// </summary>
        public string? Sorting { get; } = Sorting;


        /// <summary>
        /// Признак режима «только для чтения».
        /// </summary>
        public bool IsReadonly { get; } = IsReadonly;


        /// <summary>
        /// Строка сортировки элементов при формировании реестра.
        /// </summary>
        public string? RegistrySorting { get; } = RegistrySorting;


        /// <summary>
        /// Имя пользовательского представления для списка.
        /// </summary>
        public string? CustomListView { get; } = CustomListView;


        /// <summary>
        /// Имя пользовательского представления для добавления.
        /// </summary>
        public string? CustomAddView { get; } = CustomAddView;


        /// <summary>
        /// Имя пользовательского представления для редактирования.
        /// </summary>
        public string? CustomEditView { get; } = CustomEditView;


        /// <summary>
        /// Имя пользовательского представления для удаления.
        /// </summary>
        public string? CustomDeleteView { get; } = CustomDeleteView;


        /// <summary>
        /// Выражение вычисления отображаемого заголовка записи.
        /// </summary>
        public string? FuncTitle { get; } = FuncTitle;


        /// <summary>
        /// Выражение вычисления заголовка записи на формах просмотра и удаления.
        /// </summary>
        public string? FuncViewTitle { get; } = FuncViewTitle;


        /// <summary>
        /// Имя дополнительного интерфейса, реализуемого сущностью.
        /// </summary>
        public string? AdditionalInterface { get; } = AdditionalInterface;


        /// <summary>
        /// Внутреннее примечание разработчика.
        /// </summary>
        public string? Remark { get; } = Remark;


        /// <summary>
        /// Признак служебной таблицы связи «многие ко многим».
        /// </summary>
        public bool IsManyref { get; } = IsManyref;


        /// <summary>
        /// Признак расширенной связи «многие ко многим».
        /// </summary>
        public bool IsExtendedManyref { get; } = IsExtendedManyref;


        /// <summary>
        /// Имя целевой сущности для связи «многие ко многим».
        /// </summary>
        public string? ManyrefTarget { get; } = ManyrefTarget;


        /// <summary>
        /// Признак иерархической древовидной структуры.
        /// </summary>
        public bool IsTree
            => EntityType == SchemaEntityType.Tree;


        /// <summary>
        /// Признак наличия поля ручной сортировки (<c>Order</c>).
        /// </summary>
        public bool IsOrdered
            => EntityType != SchemaEntityType.Normal;


        /// <summary>
        /// Признак наличия главной (родительской) сущности.
        /// </summary>
        public bool HasMaster
            => Master is not null;


        /// <summary>
        /// Признак запрета создания новых записей.
        /// </summary>
        public bool NotAdd
            => IsReadonly || (Prohibits?.Contains('a') ?? false);


        /// <summary>
        /// Признак запрета редактирования существующих записей.
        /// </summary>
        public bool NotEdit
            => Prohibits?.Contains('e') ?? false;


        /// <summary>
        /// Признак запрета удаления записей.
        /// </summary>
        public bool NotDelete
            => IsReadonly || (Prohibits?.Contains('d') ?? false);


        /// <summary>
        /// Коллекция всех свойств (полей) сущности.
        /// </summary>
        public List<PropertyNode> Properties { get; } = [];


        /// <summary>
        /// Коллекция подчиненных сущностей и связей «многие ко многим».
        /// </summary>
        public List<EntityNode> Slaves { get; } = [];


        /// <summary>
        /// Исходящие ссылки внешнего ключа из данной сущности.
        /// </summary>
        public List<ReferenceLink> ReferencesTo { get; } = [];


        /// <summary>
        /// Входящие ссылки внешнего ключа на данную сущность.
        /// </summary>
        public List<ReferenceLink> ReferencesFrom { get; } = [];


        /// <summary>
        /// Словарь пользовательских расширений кода (<c>target -> key -> code</c>).
        /// </summary>
        public Dictionary<string, Dictionary<string, string>> Extensions { get; } = new(StringComparer.Ordinal);


        /// <summary>
        /// Свойство внешнего ключа на целевую сущность (для таблиц <c>ManyRef</c>).
        /// </summary>
        public PropertyNode? ManyrefProperty { get; private set; }


        /// <summary>
        /// Возвращает простые связи «многие ко многим» без дополнительных пользовательских полей.
        /// </summary>
        public IEnumerable<EntityNode> SimpleManyrefs
            => Slaves.Where(
                s => s.IsManyref && !s.IsExtendedManyref && s.Properties.All(p => p.IsSystem || p == s.ManyrefProperty));


        /// <summary>
        /// Возвращает полноценные подчиненные сущности и расширенные связи «многие ко многим».
        /// </summary>
        public IEnumerable<EntityNode> AdvancedSlaves
            => Slaves.Where(
                s => !s.IsManyref || s.IsExtendedManyref || s.Properties.Any(p => !p.IsSystem && p != s.ManyrefProperty));


        /* methods */


        /// <summary>
        /// Инициализирует системные поля сущности (<c>MasterPtr</c>, <c>ParentPtr</c>, <c>Order</c> и целевой ключ <c>ManyRef</c>).
        /// </summary>
        public void InitializeSystemFields()
        {
            if (Master is not null)
                Properties.Add(PropertyNode.CreateSystemReference("Master", Master.Name, isRequired: true));

            if (IsManyref && !string.IsNullOrEmpty(ManyrefTarget))
            {
                ManyrefProperty = PropertyNode.CreateSystemReference(ManyrefTarget, ManyrefTarget, isRequired: true);
                Properties.Add(ManyrefProperty);
            }

            if (IsTree)
                Properties.Add(PropertyNode.CreateSystemReference("Parent", Name, isRequired: false));

            if (IsOrdered)
                Properties.Add(PropertyNode.CreateSystemInt("Order"));
        }


        /// <summary>
        /// Инициализирует системные поля аудита (<c>DateCreate</c>, <c>CreateUser</c>, <c>DateUpdate</c>, <c>UpdateUser</c>), если включен флаг <see cref="AddUseinfo"/>.
        /// </summary>
        public void InitializeUseinfoFields()
        {
            if (!AddUseinfo)
                return;

            Properties.Add(PropertyNode.CreateSystemAuditDateTime("DateCreate"));
            Properties.Add(PropertyNode.CreateSystemAuditUser("CreateUser", isRequired: true));
            Properties.Add(PropertyNode.CreateSystemAuditDateTime("DateUpdate"));
            Properties.Add(PropertyNode.CreateSystemAuditUser("UpdateUser", isRequired: false));
        }

    }

}
