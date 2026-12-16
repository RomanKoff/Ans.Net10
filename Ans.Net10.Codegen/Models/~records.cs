// rev 2026-12-09

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Варианты названия сущности в различных грамматических формах.
    /// </summary>
    /// <param name="Singular">Единственное число именительного падежа (кто, что).</param>
    /// <param name="Plural">Множественное число именительного падежа (кто, что).</param>
    /// <param name="Genitive">Единственное число родительного падежа (кого, чего).</param>
    public sealed record EntityHeaders(
        string Singular,
        string Plural,
        string Genitive);



    /// <summary>
    /// Правило сортировки записей сущности по конкретному свойству.
    /// </summary>
    /// <param name="PropertyName">Имя свойства или колонки для сортировки.</param>
    /// <param name="IsDescending">Признак сортировки по убыванию.</param>
    public sealed record SortRule(
        string PropertyName,
        bool IsDescending);



    /// <summary>
    /// Описание отображаемого поля из дочерней сущности для мастер-таблицы.
    /// </summary>
    /// <param name="SlaveEntityName">Короткое имя дочерней сущности.</param>
    /// <param name="SlavePropertyName">Имя отображаемого свойства дочерней сущности.</param>
    public sealed record ShowSlavesInfo(
        string SlaveEntityName,
        string SlavePropertyName);

}
