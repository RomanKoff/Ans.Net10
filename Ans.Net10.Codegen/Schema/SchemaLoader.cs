using Microsoft.Extensions.Logging;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;

namespace Ans.Net10.Codegen.Schema
{

    /// <summary>
    /// Выполняет асинхронную загрузку, XSD-валидацию и построение семантического графа схемы генерации.
    /// </summary>
    /// <param name="logger">Экземпляр логгера для записи диагностических событий.</param>
    public sealed partial class SchemaLoader(
        ILogger<SchemaLoader> logger)
    {

        private static readonly XNamespace _ns = _Consts.TARGET_NAMESPACE;


        /* functions */


        /// <summary>
        /// Асинхронно считывает XML-файл описания схемы, проверяет его по XSD и формирует граф метаданных.
        /// </summary>
        /// <param name="xmlPath">Путь к XML-файлу описания схемы.</param>
        /// <param name="xsdPath">Путь к файлу XSD-схемы валидации.</param>
        /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
        /// <returns>Построенный и разрешенный граф схемы <see cref="SchemaGraph"/>.</returns>
        public async ValueTask<SchemaGraph> LoadAsync(
            string xmlPath,
            string xsdPath,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(xmlPath);
            ArgumentException.ThrowIfNullOrWhiteSpace(xsdPath);

            _log.LoadingSchema(logger, xmlPath, xsdPath);

            var schemas1 = new XmlSchemaSet();
            await using (var xsdStream1 = File.OpenRead(xsdPath))
            {
                using var xsdReader1 = XmlReader.Create(xsdStream1, new XmlReaderSettings { Async = true });
                schemas1.Add(_Consts.TARGET_NAMESPACE, xsdReader1);
            }

            var validationErrors1 = new List<string>();
            var readerSettings1 = new XmlReaderSettings
            {
                Async = true,
                ValidationType = ValidationType.Schema,
                Schemas = schemas1,
                IgnoreWhitespace = true,
                IgnoreComments = true
            };

            readerSettings1.ValidationEventHandler += (_, e) =>
            {
                var line1 = e.Exception?.LineNumber ?? 0;
                var pos1 = e.Exception?.LinePosition ?? 0;
                _log.ValidationError(logger, line1, pos1, e.Message);
                validationErrors1.Add($"Line {line1}, Pos {pos1}: {e.Message}");
            };

            XDocument doc1;
            await using (var xmlStream1 = File.OpenRead(xmlPath))
            {
                using var xmlReader1 = XmlReader.Create(xmlStream1, readerSettings1);
                doc1 = await XDocument.LoadAsync(xmlReader1, LoadOptions.SetLineInfo, cancellationToken);
            }

            if (validationErrors1.Count > 0)
                throw new InvalidOperationException(
                    $"Schema XML validation failed with {validationErrors1.Count} error(s):{Environment.NewLine}{string.Join(Environment.NewLine, validationErrors1)}");

            var root1 = doc1.Root ?? throw new InvalidOperationException("Schema XML document has no root element.");
            var graph1 = _buildGraph(root1);

            _log.SchemaLoaded(logger, graph1.Catalogs.Count, graph1.AllEntities.Count());
            return graph1;
        }


        /* privates */


        private static SchemaGraph _buildGraph(
            XElement root)
        {
            var graph1 = new SchemaGraph();

            foreach (var faceEl1 in root.Elements(_ns + "face"))
            {
                var face1 = _parseFace(faceEl1);
                graph1.CommonFaces[face1.Name] = face1;
            }

            foreach (var enumEl1 in root.Elements(_ns + "enum"))
            {
                var enumItem1 = _parseEnum(enumEl1);
                graph1.CommonEnums[enumItem1.Name] = enumItem1;
            }

            foreach (var catalogEl1 in root.Elements(_ns + "catalog"))
            {
                var name1 = _requireAttr(catalogEl1, "name");
                var catalog1 = new CatalogNode(
                    Name: name1,
                    Title: (string?)catalogEl1.Attribute("title") ?? name1,
                    Remark: (string?)catalogEl1.Attribute("rem"));
                _parseEntitiesRecursive(
                    catalogEl1.Elements(_ns + "entity"),
                    catalog1,
                    master: null,
                    level: 0, graph1);
                graph1.Catalogs.Add(catalog1);
            }

            graph1.ResolveReferences();
            return graph1;
        }


        private static void _parseEntitiesRecursive(
            IEnumerable<XElement> entityElements,
            CatalogNode catalog,
            EntityNode? master,
            int level,
            SchemaGraph graph)
        {
            foreach (var el1 in entityElements)
            {
                var rawName1 = _requireAttr(el1, "name");
                var fullName1 = $"{master?.Name ?? catalog.Name}{rawName1}";

                var entity1 = _createEntityNode(
                    el1,
                    catalog,
                    master,
                    rawName1,
                    fullName1,
                    level,
                    isManyref: false,
                    isExtManyref: false,
                    manyrefTarget: null);
                entity1.InitializeSystemFields();
                _parsePropertiesAndExtensions(
                    el1, entity1, graph);

                catalog.Entities.Add(entity1);
                master?.Slaves.Add(entity1);

                foreach (var manyrefEl1 in el1.Elements(_ns + "manyref"))
                {
                    var target1 = _requireAttr(manyrefEl1, "target");
                    var isExt1 = (bool?)manyrefEl1.Attribute("ext") ?? false;
                    var manyrefName1 = $"{entity1.Name}To{target1}Ref";

                    var manyrefEntity1 = _createEntityNode(
                        manyrefEl1,
                        catalog,
                        entity1,
                        $"To{target1}Ref",
                        manyrefName1,
                        level + 1,
                        isManyref: true,
                        isExtManyref: isExt1,
                        manyrefTarget: target1);
                    manyrefEntity1.InitializeSystemFields();
                    _parsePropertiesAndExtensions(
                        manyrefEl1, manyrefEntity1, graph);

                    catalog.Entities.Add(manyrefEntity1);
                    entity1.Slaves.Add(manyrefEntity1);
                }

                _parseEntitiesRecursive(
                    el1.Elements(_ns + "entity"),
                    catalog,
                    entity1,
                    level + 1,
                    graph);
            }
        }


        private static EntityNode _createEntityNode(
            XElement el, CatalogNode catalog, EntityNode? master,
            string rawName, string fullName, int level,
            bool isManyref, bool isExtManyref, string? manyrefTarget)
            => new(
                Catalog: catalog,
                Master: master,
                RawName: rawName,
                Name: fullName,
                Level: level,
                EntityType: isManyref ? SchemaEntityType.Normal : _parseEnumAttr(el, "type", SchemaEntityType.Normal),
                AfterAdd: isManyref ? SchemaAfterAddAction.List : _parseEnumAttr(el, "after-add", SchemaAfterAddAction.List),
                Prohibits: isManyref ? null : (string?)el.Attribute("prohibits"),
                AddUseinfo: (bool?)el.Attribute("useinfo") ?? false,
                ItemsOnPage: (int?)el.Attribute("items-on-page") ?? 50,
                IsHidden: (bool?)el.Attribute("hidden") ?? (isManyref && !isExtManyref),
                Headers: (string?)el.Attribute("headers"),
                Description: (string?)el.Attribute("description"),
                Sorting: (string?)el.Attribute("sorting"),
                IsReadonly: (bool?)el.Attribute("readonly") ?? false,
                RegistrySorting: (string?)el.Attribute("reg-sorting"),
                CustomListView: (string?)el.Attribute("custom-view-list"),
                CustomAddView: (string?)el.Attribute("custom-view-add"),
                CustomEditView: (string?)el.Attribute("custom-view-edit"),
                CustomDeleteView: (string?)el.Attribute("custom-view-delete"),
                FuncTitle: (string?)el.Attribute("func-title"),
                FuncViewTitle: (string?)el.Attribute("func-view-title"),
                AdditionalInterface: (string?)el.Attribute("interface"),
                Remark: (string?)el.Attribute("rem"),
                IsManyref: isManyref,
                IsExtendedManyref: isExtManyref,
                ManyrefTarget: manyrefTarget);


        private static void _parsePropertiesAndExtensions(
            XElement parentEl,
            EntityNode entity,
            SchemaGraph graph)
        {
            foreach (var propEl1 in parentEl.Elements(_ns + "property"))
            {
                var propName1 = _requireAttr(propEl1, "name");
                graph.CommonFaces.TryGetValue(propName1, out var face);
                entity.Properties.Add(PropertyNode.FromXml(propEl1, propName1, face));
            }

            entity.InitializeUseinfoFields();

            foreach (var extEl1 in parentEl.Elements(_ns + "extention"))
            {
                var target1 = _requireAttr(extEl1, "target");
                var key1 = _requireAttr(extEl1, "key");
                if (!entity.Extensions.TryGetValue(target1, out var dict1))
                {
                    dict1 = new Dictionary<string, string>(StringComparer.Ordinal);
                    entity.Extensions[target1] = dict1;
                }
                dict1[key1] = extEl1.Value.Trim();
            }
        }


        private static FaceNode _parseFace(
            XElement el)
            => new(
                _requireAttr(el, "name"),
                (string?)el.Attribute("title"),
                (string?)el.Attribute("short"),
                (string?)el.Attribute("description"),
                (string?)el.Attribute("sample"),
                (string?)el.Attribute("link"),
                (string?)el.Attribute("rem"));


        private static EnumNode _parseEnum(
            XElement el)
            => new(
                _requireAttr(el, "name"),
                (string?)el.Attribute("data") ?? string.Empty,
                (string?)el.Attribute("localization"),
                (string?)el.Attribute("rem"));


        private static string _requireAttr(
            XElement el,
            string attrName)
        {
            var val1 = (string?)el.Attribute(attrName);
            if (string.IsNullOrWhiteSpace(val1))
            {
                var line1 = (el as IXmlLineInfo)?.LineNumber ?? 0;
                throw new InvalidOperationException(
                    $"Missing required attribute '{attrName}' on <{el.Name.LocalName}> at line {line1}.");
            }
            return val1;
        }


        private static TEnum _parseEnumAttr<TEnum>(
            XElement el,
            string attrName,
            TEnum defaultValue = default)
            where TEnum
            : struct, Enum
        {
            var raw1 = (string?)el.Attribute(attrName);
            if (string.IsNullOrWhiteSpace(raw1))
                return defaultValue;
            if (Enum.TryParse<TEnum>(raw1, ignoreCase: false, out var parsed1))
                return parsed1;
            var line1 = (el as IXmlLineInfo)?.LineNumber ?? 0;
            throw new InvalidOperationException(
                $"Invalid enum value '{raw1}' for attribute '{attrName}' on <{el.Name.LocalName}> at line {line1}.");
        }


        /* logs */


        private static partial class _log
        {
            [LoggerMessage(
                Level = LogLevel.Information,
                Message = "Loading schema from '{XmlPath}' with XSD '{XsdPath}'")]
            public static partial void LoadingSchema(
                ILogger logger, string xmlPath, string xsdPath);

            [LoggerMessage(
                Level = LogLevel.Error,
                Message = "XSD validation error at line {Line}, pos {Position}: {Message}")]
            public static partial void ValidationError(
                ILogger logger, int line, int position, string message);

            [LoggerMessage(
                Level = LogLevel.Information,
                Message = "Schema loaded successfully: {CatalogCount} catalogs, {EntityCount} entities")]
            public static partial void SchemaLoaded(
                ILogger logger, int catalogCount, int entityCount);
        }

    }

}
