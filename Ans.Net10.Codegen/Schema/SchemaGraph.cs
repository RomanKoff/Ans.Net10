namespace Ans.Net10.Codegen.Schema
{

    /// <summary>
    /// Представляет корневой семантический граф разобранной схемы генерации.
    /// </summary>
    public sealed class SchemaGraph
    {

        /* readonly properties */


        /// <summary>
        /// Словарь глобальных описаний полей (метаданных отображения).
        /// </summary>
        public Dictionary<string, FaceNode> CommonFaces { get; } = new(StringComparer.Ordinal);


        /// <summary>
        /// Словарь глобальных перечислений схемы.
        /// </summary>
        public Dictionary<string, EnumNode> CommonEnums { get; } = new(StringComparer.Ordinal);


        /// <summary>
        /// Коллекция предметных каталогов схемы.
        /// </summary>
        public List<CatalogNode> Catalogs { get; } = [];


        /// <summary>
        /// Возвращает плоскую последовательность всех сущностей во всех каталогах.
        /// </summary>
        public IEnumerable<EntityNode> AllEntities
            => Catalogs.SelectMany(c => c.Entities);


        /* functions */


        /// <summary>
        /// Выполняет поиск сущности по её полному имени (включая префикс каталога).
        /// </summary>
        /// <param name="fullName">Полное программное имя сущности.</param>
        /// <returns>Найденный узел сущности <see cref="EntityNode"/>.</returns>
        public EntityNode FindEntity(
            string fullName)
        {
            var matches1 = AllEntities
                .Where(x => x.Name == fullName)
                .ToList();
            return matches1.Count switch
            {
                1 => matches1[0],
                0 => throw new InvalidOperationException(
                    $"Referenced entity '{fullName}' was not found in schema."),
                _ => throw new InvalidOperationException(
                    $"Multiple entities named '{fullName}' were found in schema.")
            };
        }


        /* methods */


        /// <summary>
        /// Связывает все внешние ключи (<see cref="SchemaPropertyType.Reference"/>) с целевыми сущностями графа.
        /// </summary>
        public void ResolveReferences()
        {
            foreach (var entity1 in AllEntities)
            {
                foreach (var prop1 in entity1.Properties)
                {
                    if (prop1.PropertyType != SchemaPropertyType.Reference || string.IsNullOrEmpty(prop1.ReferenceTarget))
                        continue;

                    var targetEntity1 = FindEntity(prop1.ReferenceTarget);
                    prop1.ReferenceEntity = targetEntity1;

                    entity1.ReferencesTo.Add(new ReferenceLink(entity1, targetEntity1, prop1));
                    targetEntity1.ReferencesFrom.Add(new ReferenceLink(entity1, targetEntity1, prop1));
                }
            }
        }

    }



    /// <summary>
    /// Представляет метаданные визуального отображения поля в интерфейсе.
    /// </summary>
    /// <param name="Name">Программное имя поля.</param>
    /// <param name="Title">Полный заголовок поля.</param>
    /// <param name="ShortTitle">Краткий заголовок для колонок таблиц.</param>
    /// <param name="Description">Подробное описание или подсказка.</param>
    /// <param name="Sample">Пример заполнения значения.</param>
    /// <param name="HelpLink">Ссылка на справочную документацию.</param>
    /// <param name="Remark">Внутреннее примечание разработчика.</param>
    public sealed record FaceNode(
        string Name,
        string? Title,
        string? ShortTitle,
        string? Description,
        string? Sample,
        string? HelpLink,
        string? Remark);



    /// <summary>
    /// Представляет описание перечисления в схеме.
    /// </summary>
    /// <param name="Name">Имя перечисления.</param>
    /// <param name="Data">Сериализованная строка пар <c>код=имя</c>.</param>
    /// <param name="Localization">Сериализованная строка пар <c>код=перевод</c>.</param>
    /// <param name="Remark">Внутреннее примечание разработчика.</param>
    public sealed record EnumNode(
        string Name,
        string Data,
        string? Localization,
        string? Remark);



    /// <summary>
    /// Описывает направленную связь внешнего ключа между исходной и целевой сущностями.
    /// </summary>
    /// <param name="SourceEntity">Сущность, содержащая внешний ключ.</param>
    /// <param name="TargetEntity">Целевая справочная или родительская сущность.</param>
    /// <param name="Property">Свойство внешнего ключа.</param>
    public sealed record ReferenceLink(
        EntityNode SourceEntity,
        EntityNode TargetEntity,
        PropertyNode Property);



    /// <summary>
    /// Представляет предметный каталог (модуль) схемы генерации.
    /// </summary>
    /// <param name="Name">Программный префикс каталога.</param>
    /// <param name="Title">Отображаемый заголовок каталога.</param>
    /// <param name="Remark">Внутреннее примечание разработчика.</param>
    public sealed record CatalogNode(
        string Name,
        string Title,
        string? Remark)
    {
        /// <summary>
        /// Коллекция всех сущностей, входящих в каталог.
        /// </summary>
        public List<EntityNode> Entities { get; } = [];

        /// <summary>
        /// Возвращает только корневые (верхнеуровневые) сущности каталога.
        /// </summary>
        public IEnumerable<EntityNode> TopEntities
            => Entities.Where(e => e.Level == 0);
    }

}
