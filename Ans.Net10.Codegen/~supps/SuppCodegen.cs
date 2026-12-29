// rev 2026-12-29

using Ans.Net10.Codegen.Models;
using Ans.Net10.Common;
using System.Text;

namespace Ans.Net10.Codegen
{

    /// <summary>
    /// Универсальные вспомогательные методы для генерации файлов различных форматов.
    /// </summary>
    public static class SuppCodegen
    {

        /* functions */


        /// <summary>
        /// Возвращает стандартный заголовок предупреждения для автоматически сгенерированного файла C#.
        /// </summary>
        /// <returns>Текст многострочного комментария C#.</returns>
        public static string GetCSharpHeader()
        {
            return $$"""
                /*
                    Внимание!
                    Этот код сгенерирован автоматически {{DateTime.Now:dd.MM.yyyy HH:mm:ss}}.
                    Внесенные изменения будут утеряны при следующей генерации.
                */
                """;
        }


        /// <summary>
        /// Возвращает стандартный заголовок предупреждения для автоматически сгенерированного файла Razor.
        /// </summary>
        /// <returns>Текст комментария Razor.</returns>
        public static string GetRazorHeader()
        {
            return $$"""
                @*
                    Внимание!
                    Этот код сгенерирован автоматически {{DateTime.Now:dd.MM.yyyy HH:mm:ss}}.
                    Внесенные изменения будут утеряны при следующей генерации.
                *@
                """;
        }


        /// <summary>
        /// Возвращает стандартный заголовок предупреждения для автоматически сгенерированного файла XML / RESX.
        /// </summary>
        /// <returns>Текст XML-комментария.</returns>
        public static string GetXmlHeader()
        {
            return $$"""
                <!--
                    Внимание!
                    Этот код сгенерирован автоматически {{DateTime.Now:dd.MM.yyyy HH:mm:ss}}.
                    Внесенные изменения будут утеряны при следующей генерации.
                -->
                """;
        }


        public static bool ShouldGenerateApi(
            EntityModel entity,
            CodegenOptions options)
        {
            if (entity.IsApiExcluded || entity.Catalog.IsApiExcluded)
                return false;
            if (options.IncludeCatalogs is { Count: > 0 } && !options.IncludeCatalogs.Contains(entity.Catalog.Name))
                return false;
            if (options.ExcludeCatalogs is not null && options.ExcludeCatalogs.Contains(entity.Catalog.Name))
                return false;
            if (options.ExcludeEntities is not null && options.ExcludeEntities.Contains(entity.FullName))
                return false;
            return true;
        }


        /// <summary>
        /// Извлекает и объединяет блоки пользовательских расширений для заданных <paramref name="target"/> и <paramref name="key"/>.
        /// </summary>
        /// <param name="extentions">Словарь расширений сущности.</param>
        /// <param name="target">Целевой слой генерации.</param>
        /// <param name="key">Ключ точки вставки.</param>
        /// <param name="indent">Строка отступа для каждой непустой строки расширения.</param>
        /// <returns>Отформатированный блок кода или пустая строка.</returns>
        public static string RenderExtentions(
            IReadOnlyDictionary<(string Target, string Key), IReadOnlyList<string>> extentions,
            string target,
            string key,
            string indent = "\t\t")
        {
            if (!extentions.TryGetValue((target, key), out var items1) || items1.Count == 0)
                return string.Empty;

            var sb1 = new StringBuilder();
            sb1.AppendLine();
            sb1.AppendLine($"{indent}// extention: {target}.{key}");
            foreach (var block1 in items1)
            {
                foreach (var line1 in block1.Split(["\r\n", "\n"], StringSplitOptions.None))
                    sb1.AppendLine(string.IsNullOrWhiteSpace(line1) ? string.Empty : $"{indent}{line1}");
            }
            return sb1.ToString();
        }


        /* methods */


        /// <summary>
        /// Асинхронно записывает текст в файл, нормализуя переводы строк (CRLF) и отступы (4 пробела),
        /// создавая каталоги при необходимости и выводя лог в консоль.
        /// </summary>
        /// <param name="filePath">Полный путь к целевому файлу.</param>
        /// <param name="content">Содержимое файла.</param>
        /// <param name="options">Параметры конфигурации кодогенерации.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Задача, представляющая асинхронную операцию записи.</returns>
        public static async Task WriteFileAsync(
            string filePath,
            string content,
            CodegenOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            ArgumentNullException.ThrowIfNull(options);

            var dir1 = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir1))
                SuppIO.CreateDirectoryIfNotExists(dir1);

            var normalized1 = content
                .Replace("\t", "    ")
                .ReplaceLineEndings("\r\n");

            await File.WriteAllTextAsync(
                filePath,
                normalized1,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
                cancellationToken);

            var relPath1 = Path.GetRelativePath(options.SolutionDirectory, filePath);
            SuppConsole.WriteLineParam("Add file", relPath1);
        }

    }

}
