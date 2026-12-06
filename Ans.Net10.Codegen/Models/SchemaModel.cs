namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Корневая семантическая модель схемы данных приложения.
    /// </summary>
    public sealed class SchemaModel
    {
        /// <summary>
        /// Каталоги сущностей приложения.
        /// </summary>
        public required IReadOnlyList<CatalogModel> Catalogs { get; init; }

        /// <summary>
        /// Словарь всех сущностей схемы по их полному иерархическому имени.
        /// </summary>
        public required IReadOnlyDictionary<string, EntityModel> EntitiesByFullName { get; init; }

        /// <summary>
        /// Глобальные перечисления схемы по системному имени.
        /// </summary>
        public required IReadOnlyDictionary<string, EnumModel> Enums { get; init; }
    }

}
