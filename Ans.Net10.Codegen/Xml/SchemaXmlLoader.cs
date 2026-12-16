// rev 2026-12-09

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

        /* Consts */


        /// <summary>
		/// Публичный URL эталонной XSD-схемы данных.
		/// </summary>
		public const string DEFAULT_SCHEMA_XSD_URL
            = "https://raw.githubusercontent.com/RomanKoff/Ans.Net10/refs/heads/main/Ans.Net10.Codegen/_Docs/Schema.xsd";


        /* functions */


        /// <summary>
		/// Асинхронно загружает и валидирует XML-файл схемы с использованием встроенной XSD-схемы библиотеки.
		/// </summary>
		/// <param name="xmlPath">Путь к файлу XML-схемы данных.</param>
		/// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
		/// <returns>Результат загрузки и десериализации XML-схемы.</returns>
		public static async Task<SchemaXmlLoadResult> LoadFromFileAsync(
            string xmlPath,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(xmlPath);

            if (!File.Exists(xmlPath))
                throw new FileNotFoundException(
                    $"Schema XML file not found: '{xmlPath}'.", xmlPath);

            var asm1 = typeof(SchemaXmlLoader).Assembly;
            var resName1 = asm1.GetManifestResourceNames()
                .FirstOrDefault(x => x.EndsWith("Schema.xsd", StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("Embedded resource 'Schema.xsd' was not found in assembly.");

            await using var xsdStream1 = asm1.GetManifestResourceStream(resName1)!;
            var schemas1 = await _loadSchemaSetFromStreamAsync(xsdStream1, cancellationToken);
            return await _loadAndValidateCoreAsync(xmlPath, schemas1, cancellationToken);
        }


        /* privates */


        private static async Task<SchemaXmlLoadResult> _loadAndValidateCoreAsync(
            string xmlPath,
            XmlSchemaSet schemas,
            CancellationToken cancellationToken)
        {
            var doc1 = await _loadXDocumentAsync(xmlPath, cancellationToken);
            _validateDocument(doc1, schemas, xmlPath);

            var schema1 = SuppXml.GetObjectFromXDocument<SchemaXml>(doc1, SchemaXml.XmlNamespace)
                ?? throw new InvalidOperationException(
                    $"Failed to deserialize schema from '{xmlPath}'.");

            return new SchemaXmlLoadResult(schema1, doc1);
        }


        private static Task<XmlSchemaSet> _loadSchemaSetFromStreamAsync(
            Stream xsdStream,
            CancellationToken cancellationToken)
        {
            using var reader1 = XmlReader.Create(xsdStream, new XmlReaderSettings { Async = true });
            var schemas1 = new XmlSchemaSet();
            schemas1.Add(SchemaXml.XmlNamespace, reader1);
            schemas1.Compile();
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(schemas1);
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
