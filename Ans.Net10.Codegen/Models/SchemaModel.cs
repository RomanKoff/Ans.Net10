// rev 2026-12-29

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
        /// Общие описания стандартных полей схемы по системному имени.
        /// </summary>
        public required IReadOnlyDictionary<string, FaceModel> Faces { get; init; }

        /// <summary>
        /// Глобальные перечисления схемы по системному имени.
        /// </summary>
        public required IReadOnlyDictionary<string, EnumModel> Enums { get; init; }

        /// <summary>
        /// Номер версии генерируемого Web API.
        /// </summary>
        public required int ApiVersion { get; init; }
    }

}
