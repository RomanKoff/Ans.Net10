// rev 2026-12-22

using Ans.Net10.Common;

namespace Ans.Net10.Images
{

    /// <summary>
    /// Предоставляет метаданные текущей сборки библиотеки <c>Ans.Net10.Images</c>.
    /// </summary>
    public static class LibImagesInfo
    {

        private static readonly System.Reflection.Assembly _assembly = typeof(LibImagesInfo).Assembly;


        /// <summary>
        /// Возвращает имя сборки библиотеки.
        /// </summary>
        public static string Name
            => _assembly.Name;


        /// <summary>
        /// Возвращает версию сборки без метаданных коммита.
        /// </summary>
        public static string Version
            => _assembly.Version;


        /// <summary>
        /// Возвращает полную информационную версию сборки.
        /// </summary>
        public static string FullVersion
            => _assembly.FullVersion;


        /// <summary>
        /// Возвращает описание сборки из атрибута <see cref="System.Reflection.AssemblyDescriptionAttribute"/>.
        /// </summary>
        public static string? Description
            => _assembly.Description;

    }

}
