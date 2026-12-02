// rev 2026-12-02

using Ans.Net10.Common;
using ImageMagick;
using System.Collections.Frozen;

namespace Ans.Net10.Images
{

    /// <summary>
    /// Предоставляет механизмы для управления жизненным циклом графического объекта Magick.NET, 
    /// чтения его EXIF-метаданных и подготовки к операциям модификации.
    /// </summary>
    public class ImageHelper
        : IDisposable
    {

        private static int _limitsInitialized;
        private bool _disposedValue;


        /* consts */


        /// <summary>
        /// Белый список безопасных графических форматов ImageMagick, разрешенных для декодирования.
        /// </summary>
        public static readonly FrozenSet<MagickFormat> ALLOWED_WEB_FORMATS = new[]
        {
            MagickFormat.Jpeg,
            MagickFormat.Jpg,
            MagickFormat.Pjpeg,
            MagickFormat.Png,
            MagickFormat.Png8,
            MagickFormat.Png24,
            MagickFormat.Png32,
            MagickFormat.Png48,
            MagickFormat.Png64,
            MagickFormat.WebP,
            MagickFormat.Gif,
            MagickFormat.Gif87,
            MagickFormat.Bmp,
            MagickFormat.Bmp2,
            MagickFormat.Bmp3,
            MagickFormat.Tiff,
            MagickFormat.Tiff64,
            MagickFormat.Tif,
            MagickFormat.Avif,
            MagickFormat.Heic,
            MagickFormat.Heif,
            MagickFormat.Ico,
            MagickFormat.Icon
        }.ToFrozenSet();


        /// <summary>
        /// Максимально допустимый размер EXIF/ICC-профиля в байтах (4 МБ).
        /// </summary>
        public const ulong MAX_PROFILE_SIZE = 4UL * 1024 * 1024;


        /// <summary>
        /// Максимально допустимая ширина изображения в пикселях (16 384 px).
        /// </summary>
        public const ulong MAX_IMAGE_WIDTH = 16_384;


        /// <summary>
        /// Максимально допустимая высота изображения в пикселях (16 384 px).
        /// </summary>
        public const ulong MAX_IMAGE_HEIGHT = 16_384;


        /// <summary>
        /// Максимальный объем оперативной памяти для буферов ImageMagick в байтах (512 МБ).
        /// </summary>
        public const ulong MAX_MEMORY_BYTES = 512UL * 1024 * 1024;


        /// <summary>
        /// Максимальный объем дискового кэша для временных пиксельных буферов ImageMagick в байтах (1 ГБ).
        /// </summary>
        public const ulong MAX_DISK_BYTES = 1024UL * 1024 * 1024;


        /* ctor */


        /// <summary>
        /// Инициализирует новый экземпляр класса <see cref="ImageHelper"/> на основе 
        /// метаданных переданного объекта информации о файле.
        /// </summary>
        /// <param name="info">
        /// Объект информации о медиафайле <see cref="MediaFileInfo"/>.
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// Вызывается, если параметр <paramref name="info"/> равен <see langword="null"/>.
        /// </exception>
        public ImageHelper(
            MediaFileInfo info)
        {
            ArgumentNullException.ThrowIfNull(info);
            EnsureResourceLimits();
            Info = info;
            if (Info.IsWebImage
                && Info.MagickImageInfo is { } magickInfo1
                && ALLOWED_WEB_FORMATS.Contains(magickInfo1.Format))
            {
                var settings1 = new MagickReadSettings
                {
                    Format = magickInfo1.Format
                };
                Image = new MagickImage(info.FileInfo.FullName, settings1);
                if (Info.IsJpeg)
                    Exif = Image.GetExifProfile();
            }
        }


        /* readonly properties */


        /// <summary>
        /// Возвращает метаданные и физические характеристики анализируемого файла.
        /// </summary>
        public MediaFileInfo Info { get; }


        /// <summary>
        /// Возвращает живой графический объект движка ImageMagick. 
        /// Равен <see langword="null"/>, если файл не является валидным веб-изображением.
        /// </summary>
        public MagickImage? Image { get; }


        /// <summary>
        /// Возвращает профиль EXIF-метаданных изображения. 
        /// Равен <see langword="null"/>, если у изображения отсутствуют метаданные или формат их не поддерживает.
        /// </summary>
        /// <remarks>
        /// Внимание: обращение к профилю после вызова метода Dispose() вызовет ObjectDisposedException.
        /// </remarks>
        public IExifProfile? Exif { get; private set; }


        /// <summary>
        /// Возвращает строковое представление тега пространственной ориентации из EXIF-метаданных файла.
        /// </summary>
        public string? ExifOrientation
            => _disposedValue
                ? throw new ObjectDisposedException(nameof(ImageHelper))
                : (Exif?.GetValue(ExifTag.Orientation)?.ToString());


        /// <summary>
        /// Получает или задает строку параметров или инструкций для динамической модификации изображения.
        /// </summary>
        public string? Modify { get; set; }


        /// <summary>
        /// Получает или задает режим фиксированного смещения рамки кадрирования, 
        /// применяемый по умолчанию при автоматическом кропе.
        /// </summary>
        public ImageShiftEnum ShiftDefault { get; set; }


        /* methods */


        /// <summary>
        /// Устанавливает безопасные глобальные лимиты потребления памяти, диска и геометрических размеров для движка ImageMagick.
        /// </summary>
        public static void EnsureResourceLimits()
        {
            if (Interlocked.Exchange(ref _limitsInitialized, 1) != 0)
                return;

            ResourceLimits.MaxProfileSize = MAX_PROFILE_SIZE;
            ResourceLimits.Width = MAX_IMAGE_WIDTH;
            ResourceLimits.Height = MAX_IMAGE_HEIGHT;
            ResourceLimits.Memory = MAX_MEMORY_BYTES;
            ResourceLimits.Disk = MAX_DISK_BYTES;
        }


        /// <summary>
        /// Освобождает управляемые (и при необходимости неуправляемые) ресурсы, используемые объектом.
        /// </summary>
        /// <param name="disposing">
        /// Значение <see langword="true"/> для освобождения как управляемых, так и неуправляемых ресурсов; 
        /// значение <see langword="false"/> для освобождения только неуправляемых ресурсов.
        /// </param>
        protected virtual void Dispose(
            bool disposing)
        {
            if (!_disposedValue)
            {
                if (disposing)
                {
                    Exif = null;
                    Image?.Dispose();
                }
                _disposedValue = true;
            }
        }


        /// <summary>
        /// Выполняет очистку ресурсов, закрытие графических контекстов движка и деаллокацию памяти.
        /// </summary>
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

    }

}
