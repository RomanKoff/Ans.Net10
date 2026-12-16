// rev 2026-12-09

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Семантическая модель связи многие-ко-многим между двумя сущностями.
    /// </summary>
    public sealed class ManyRefModel
        : _EntityModel_Base
    {
        /// <summary>
        /// Исходная (владеющая) сущность связи.
        /// </summary>
        public required EntityModel SourceEntity { get; set; }

        /// <summary>
        /// Целевая связываемая сущность.
        /// </summary>
        public required EntityModel TargetEntity { get; set; }

        /// <summary>
        /// Системное имя промежуточной сущности связки (например, <c>IntCooperationIntDoctype</c>).
        /// </summary>
        public required string FullName { get; init; }

        /// <summary>
        /// Системное имя промежуточной сущности во множественном числе.
        /// </summary>
        public required string FullPluralName { get; init; }

        /// <summary>
        /// Признак расширенной связи, обрабатываемой как полноценная подчиненная сущность.
        /// </summary>
        public required bool IsExtended { get; init; }
    }

}
