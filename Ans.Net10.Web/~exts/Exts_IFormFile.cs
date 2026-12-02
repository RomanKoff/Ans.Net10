// rev 2026-12-02

using Ans.Net10.Common;
using Microsoft.AspNetCore.Http;

namespace Ans.Net10.Web
{

    /// <summary>
    /// Методы расширения для <see cref="IFormFile"/>, обеспечивающие асинхронную загрузку файлов на диск, 
    /// в том числе с поддержкой поблочной (чанковой) передачи данных.
    /// </summary>
    public static partial class Exts_IFormFile
    {

        /* methods */


        /// <summary>
        /// Асинхронно загружает содержимое файла или его текущего блока (чанка) в целевую директорию на диске посредством ядра <see cref="SuppIO"/>.
        /// </summary>
        /// <param name="file">Объект загружаемого файла <see cref="IFormFile"/>.</param>
        /// <param name="filename">Имя, под которым файл будет сохранен на диске (автоматически очищается от небезопасных символов и переходов каталогов).</param>
        /// <param name="chunk">Порядковый номер текущего блока (индексация с 0). Если равен 0, файл перезаписывается; если больше 0 — данные дописываются в конец.</param>
        /// <param name="path">Абсолютный или относительный путь к целевой директории сохранения.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Поток-задача, представляющая асинхронную операцию записи файла на диск.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="file"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Вызывается, если параметры <paramref name="filename"/> или <paramref name="path"/> пусты, невалидны или выходят за пределы целевого каталога.</exception>
        public static async Task UploadSmallFileAsync(
            this IFormFile file,
            string filename,
            int chunk,
            string path,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);
            var filepath1 = _resolveSafeUploadPath(path, filename);
            var mode1 = chunk == 0
                ? FileMode.Create
                : FileMode.Append;
            var bytes1 = await file.GetContentInBytesAsync().ConfigureAwait(false);
            await SuppIO.FileWriteAsync(filepath1, bytes1, mode1, cancellationToken)
                .ConfigureAwait(false);
        }


        /// <summary>
        /// Асинхронно и безопасно стримит содержимое крупного файла напрямую на диск без выделения памяти в куче под весь объем данных.
        /// </summary>
        /// <param name="file">Объект загружаемого файла <see cref="IFormFile"/>.</param>
        /// <param name="filename">Имя, под которым файл будет сохранен на диске (автоматически очищается от небезопасных символов и переходов каталогов).</param>
        /// <param name="chunk">Порядковый номер текущего блока (индексация с 0). Если равен 0, файл перезаписывается; если больше 0 — данные дописываются в конец.</param>
        /// <param name="path">Абсолютный или относительный путь к целевой директории сохранения.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Поток-задача, представляющая асинхронную операцию потоковой записи файла на диск.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="file"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Вызывается, если параметры <paramref name="filename"/> или <paramref name="path"/> пусты, невалидны или выходят за пределы целевого каталога.</exception>
        public static async Task UploadLargeFileAsync(
            this IFormFile file,
            string filename,
            int chunk,
            string path,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);
            var filepath1 = _resolveSafeUploadPath(path, filename);
            var mode1 = chunk == 0
                ? FileMode.Create
                : FileMode.Append;
            using var fs1 = new FileStream(
                filepath1, mode1, FileAccess.Write, FileShare.None, bufferSize: 4096, useAsync: true);
            using var ns1 = file.OpenReadStream();
            await ns1.CopyToAsync(fs1, cancellationToken)
                .ConfigureAwait(false);
        }


        /* functions */


        /// <summary>
        /// Асинхронно считывает входящий поток файла посредством буферизации в памяти и возвращает его содержимое в виде массива байт.
        /// </summary>
        /// <param name="file">Объект загружаемого файла <see cref="IFormFile"/>.</param>
        /// <returns>Поток-задача, возвращающая массив байт, который представляет полное содержимое файла.</returns>
        /// <exception cref="ArgumentNullException">Вызывается, если <paramref name="file"/> равен <see langword="null"/>.</exception>
        public static async Task<byte[]> GetContentInBytesAsync(
            this IFormFile file)
        {
            ArgumentNullException.ThrowIfNull(file);
            using var ms1 = new MemoryStream((int)file.Length);
            using var fs1 = file.OpenReadStream();
            await fs1.CopyToAsync(ms1).ConfigureAwait(false);
            return ms1.ToArray();
        }


        /* privates */


        private static string _resolveSafeUploadPath(
            string path,
            string filename)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            ArgumentException.ThrowIfNullOrWhiteSpace(filename);

            var safeFilename1 = SuppIO.GetSafeFilename(filename);
            if (string.IsNullOrWhiteSpace(safeFilename1) || safeFilename1 is "." or "..")
                throw new ArgumentException(
                    $"Invalid or unsafe upload file name: '{filename}'.",
                    nameof(filename));

            var fullBaseDir1 = Path.GetFullPath(path);
            if (!fullBaseDir1.EndsWith(Path.DirectorySeparatorChar))
                fullBaseDir1 += Path.DirectorySeparatorChar;

            var fullTargetPath1 = Path.GetFullPath(Path.Combine(fullBaseDir1, safeFilename1));
            var comparison1 = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            if (!fullTargetPath1.StartsWith(fullBaseDir1, comparison1))
                throw new ArgumentException(
                    $"Resolved upload path escapes the target directory: '{filename}'.",
                    nameof(filename));

            return fullTargetPath1;
        }

    }

}
