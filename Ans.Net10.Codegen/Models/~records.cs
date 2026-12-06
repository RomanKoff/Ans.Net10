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



    /// <summary>
    /// Элемент перечисления в семантической модели.
    /// </summary>
    /// <param name="Value">Числовое значение элемента перечисления.</param>
    /// <param name="Name">Системное C#-имя элемента перечисления.</param>
    /// <param name="Title">Локализованный отображаемый заголовок элемента.</param>
    public sealed record EnumItemModel(
        int Value,
        string Name,
        string Title);



    /// <summary>
    /// Семантическая модель перечисления (глобального или локального для свойства).
    /// </summary>
    /// <param name="Name">Системное имя перечисления (без суффикса <c>Enum</c>).</param>
    /// <param name="CSharpTypeName">Итоговое имя типа C# (с суффиксом <c>Enum</c>).</param>
    /// <param name="IsFlags">Признак битового набора флагов (<c>[Flags]</c>).</param>
    /// <param name="Items">Упорядоченный список элементов перечисления.</param>
    public sealed record EnumModel(
        string Name,
        string CSharpTypeName,
        bool IsFlags,
        IReadOnlyList<EnumItemModel> Items);

}
