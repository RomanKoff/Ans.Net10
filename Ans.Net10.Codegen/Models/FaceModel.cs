// rev 2026-12-10

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Семантическая модель общего описания стандартного поля (<c>&lt;face /&gt;</c>).
    /// </summary>
    /// <param name="Name">Системное имя поля.</param>
    /// <param name="Title">Отображаемый заголовок поля.</param>
    /// <param name="Short">Сокращенный заголовок поля.</param>
    /// <param name="Description">Подробное описание или подсказка.</param>
    /// <param name="Sample">Пример заполнения.</param>
    /// <param name="Link">Ссылка на документацию.</param>
    public sealed record FaceModel(
        string Name,
        string Title,
        string Short,
        string? Description,
        string? Sample,
        string? Link);

}
