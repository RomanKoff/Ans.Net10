// rev 2026-12-09

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
	/// Флаги запрещенных операций над сущностью.
	/// </summary>
	[Flags]
    public enum ProhibitFlags
    {
        /// <summary>
        /// Ограничения отсутствуют.
        /// </summary>
        None = 0,

        /// <summary>
        /// Запрещено добавление записей (<c>a</c>).
        /// </summary>
        Add = 1 << 0,

        /// <summary>
        /// Запрещено редактирование записей (<c>e</c>).
        /// </summary>
        Edit = 1 << 1,

        /// <summary>
        /// Запрещено удаление записей (<c>d</c>).
        /// </summary>
        Delete = 1 << 2
    }



    /// <summary>
    /// Флаги скрытия свойства в различных представлениях.
    /// </summary>
    [Flags]
    public enum PropertyHideFlags
    {
        /// <summary>
        /// Свойство отображается во всех представлениях.
        /// </summary>
        None = 0,

        /// <summary>
        /// Скрыто в списке записей (<c>l</c>).
        /// </summary>
        List = 1 << 0,

        /// <summary>
        /// Скрыто в форме добавления (<c>a</c>).
        /// </summary>
        Add = 1 << 1,

        /// <summary>
        /// Скрыто в форме редактирования (<c>e</c>).
        /// </summary>
        Edit = 1 << 2,

        /// <summary>
        /// Скрыто в формах просмотра и удаления (<c>d</c>).
        /// </summary>
        Delete = 1 << 3
    }



    /// <summary>
    /// Флаги режима только для чтения свойства в формах ввода.
    /// </summary>
    [Flags]
    public enum PropertyReadonlyFlags
    {
        /// <summary>
        /// Свойство доступно для редактирования во всех формах.
        /// </summary>
        None = 0,

        /// <summary>
        /// Только для чтения в форме добавления (<c>a</c>).
        /// </summary>
        Add = 1 << 0,

        /// <summary>
        /// Только для чтения в форме редактирования (<c>e</c>).
        /// </summary>
        Edit = 1 << 1
    }

}
