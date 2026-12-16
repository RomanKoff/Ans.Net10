// rev 2026-12-09

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Семантическая модель перечисления (глобального или локального для свойства).
    /// </summary>
    /// <param name="Name">Системное имя перечисления (без суффикса <c>Enum</c>).</param>
    /// <param name="CSharpTypeName">Итоговое имя типа C# (с суффиксом <c>Enum</c>).</param>
    /// <param name="IsFlags">Признак битового набора флагов (<c>[Flags]</c>).</param>
    /// <param name="IsGlobal">Признак глобального перечисления схемы.</param>
    /// <param name="Items">Упорядоченный список элементов перечисления.</param>
    public sealed record EnumModel(
        string Name,
        string CSharpTypeName,
        bool IsFlags,
        bool IsGlobal,
        IReadOnlyList<EnumItemModel> Items);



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

}
