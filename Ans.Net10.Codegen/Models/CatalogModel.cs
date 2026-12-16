// rev 2026-12-09

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Семантическая модель логического каталога сущностей.
    /// </summary>
    public sealed class CatalogModel
    {
        /// <summary>
        /// Системное имя каталога.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Отображаемый заголовок каталога.
        /// </summary>
        public required string Title { get; init; }

        /// <summary>
        /// Корневые сущности каталога.
        /// </summary>
        public required IReadOnlyList<EntityModel> RootEntities { get; init; }

        /// <summary>
        /// Плоский список всех сущностей каталога (включая вложенные).
        /// </summary>
        public required IReadOnlyList<EntityModel> AllEntities { get; init; }
    }

}
