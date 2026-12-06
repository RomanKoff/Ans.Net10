using Ans.Net10.Common;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;

namespace Ans.Net10.Codegen.Xml
{

    /// <summary>
    /// Загрузчик и валидатор XML-файлов описания схемы приложения.
    /// </summary>
    public static class SchemaXmlLoader
    {

        /* functions */


        /// <summary>
        /// Асинхронно загружает, валидирует по XSD и десериализует XML-файл схемы данных.
        /// </summary>
        /// <param name="xmlPath">Путь к XML-файлу данных схемы.</param>
        /// <param name="xsdPath">Путь к XSD-файлу проверки схемы.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Результат загрузки, содержащий модель <see cref="SchemaXml"/> и исходный <see cref="XDocument"/>.</returns>
        /// <exception cref="ArgumentException">Выбрасывается, если путь к файлу пуст.</exception>
        /// <exception cref="FileNotFoundException">Выбрасывается, если XML- или XSD-файл не найден.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается при ошибках XSD-валидации или десериализации.</exception>
        public static async Task<SchemaXmlLoadResult> LoadFromFileAsync(
            string xmlPath,
            string xsdPath,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(xmlPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(xsdPath);

            if (!File.Exists(xmlPath))
                throw new FileNotFoundException(
                    $"Schema XML file not found: '{xmlPath}'.", xmlPath);

            if (!File.Exists(xsdPath))
                throw new FileNotFoundException(
                    $"Schema XSD file not found: '{xsdPath}'.", xsdPath);

            var schemas1 = await _loadSchemaSetAsync(xsdPath, cancellationToken);
            var doc1 = await _loadXDocumentAsync(xmlPath, cancellationToken);
            _validateDocument(doc1, schemas1, xmlPath);

            var schema1 = SuppXml.GetObjectFromXDocument<SchemaXml>(doc1, SchemaXml.XmlNamespace)
                ?? throw new InvalidOperationException(
                    $"Failed to deserialize schema from '{xmlPath}'.");

            return new SchemaXmlLoadResult(schema1, doc1);
        }


        /* privates */


        private static async Task<XmlSchemaSet> _loadSchemaSetAsync(
            string xsdPath,
            CancellationToken cancellationToken)
        {
            await using var stream1 = new FileStream(
                xsdPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            using var reader1 = XmlReader.Create(stream1, new XmlReaderSettings { Async = true });
            var schemas1 = new XmlSchemaSet();
            schemas1.Add(SchemaXml.XmlNamespace, reader1);
            schemas1.Compile();
            cancellationToken.ThrowIfCancellationRequested();
            return schemas1;
        }


        private static async Task<XDocument> _loadXDocumentAsync(
            string xmlPath,
            CancellationToken cancellationToken)
        {
            await using var stream1 = new FileStream(
                xmlPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            return await XDocument.LoadAsync(
                stream1, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace, cancellationToken);
        }


        private static void _validateDocument(
            XDocument document,
            XmlSchemaSet schemas,
            string xmlPath)
        {
            List<string> errors1 = [];
            document.Validate(schemas, (_, e) =>
            {
                var line1 = e.Exception?.LineNumber ?? 0;
                var pos1 = e.Exception?.LinePosition ?? 0;
                errors1.Add($"[{e.Severity}] Line {line1}, Pos {pos1}: {e.Message}");
            });
            if (errors1.Count > 0)
            {
                var details1 = string.Join(Environment.NewLine, errors1);
                throw new InvalidOperationException(
                    $"Schema validation failed for '{xmlPath}':{Environment.NewLine}{details1}");
            }
        }

    }



    /// <summary>
    /// Результат загрузки и валидации XML-схемы данных.
    /// </summary>
    /// <param name="Schema">Десериализованная модель XML-схемы.</param>
    /// <param name="Document">Исходный XML-документ с информацией о строках.</param>
    public sealed record SchemaXmlLoadResult(
        SchemaXml Schema,
        XDocument Document);

}
