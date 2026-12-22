# Ans.Net10.Images

Библиотека для безопасного анализа, масштабирования, кадрирования и поиска дубликатов изображений в **.NET 10** на базе движка **Magick.NET (Q16-AnyCPU)**.

## Зависимости
* `Magick.NET-Q16-AnyCPU` — кроссплатформенный движок обработки растровых изображений.
* `Ans.Net10.Common` — базовые хелперы геометрии (<xref:Ans.Net10.Common.ImageResizeHelper>) и типов контента (<xref:Ans.Net10.Common.SuppIO>).

## Основные компоненты

| Класс / Перечисление | Назначение |
| :--- | :--- |
| <xref:Ans.Net10.Images.MediaFileInfo> | Анализ файла на диске: определение MIME-типа, валидация заголовка изображения, расчет доступных адаптивных размеров и вычисление перцептивного хэша. |
| <xref:Ans.Net10.Images.ImageHelper> | Управляемая обертка (`IDisposable`) над `MagickImage`, инициализация глобальных лимитов безопасности (`ResourceLimits`) и чтение EXIF-метаданных. |
| <xref:Ans.Net10.Images.Exts> | Методы расширения для `MagickImage`: пропорциональный ресайз (`Inside`, `Around`, `Average`), кроп по координатам или смещениям (`ImageShiftEnum`), наложение подложки прозрачности и сравнение перцептивных хэшей. |
| <xref:Ans.Net10.Images.ImageSizeEnum> | Категории адаптивных размеров (`Extrasmall` до 256px, `Small` до 576px, `Medium` до 768px, `Large` до 992px, `Extralarge` от 1200px). |
