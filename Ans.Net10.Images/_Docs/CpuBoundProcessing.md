# Обработка CPU-bound операций (pHash и ресайз) в веб-приложениях

Вычисление перцептивного хэша (<xref:Ans.Net10.Images.MediaFileInfo.PerceptualHash>) и масштабирование изображений большого разрешения — ресурсоёмкие операции (CPU-bound). Вызов этих методов напрямую в синхронном потоке обработки запроса ASP.NET Core или Minimal API может на сотни миллисекунд занять поток из пула.

Чтобы математика **Magick.NET** не вызывала задержек при обработке параллельных HTTP-запросов, на уровне прикладного сервиса или контроллера вычисления выносят в фоновый поток через `Task.Run`:

```csharp
public async Task<IActionResult> UploadPhoto(IFormFile file)
{
    var tempPath1 = Path.GetTempFileName();
    await using (var stream1 = File.Create(tempPath1))
    {
        await file.CopyToAsync(stream1);
    }

    var mediaInfo1 = new MediaFileInfo(tempPath1);

    // Выносим CPU-bound вычисления (pHash и ресайз) в фоновый поток
    var hash1 = await Task.Run(async () =>
    {
        using var helper1 = new ImageHelper(mediaInfo1);
        using var thumb1 = helper1.Image!.GetResizeInside(300, 300, noIncrease: true, useMaskBackground: false);

        await thumb1.WriteAsync("thumb.jpg");
        return mediaInfo1.PerceptualHash;
    });

    return Ok(hash1);
}
```
