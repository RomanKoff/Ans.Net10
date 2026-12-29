// rev 2026-12-29

using Ans.Net10.Codegen.Xml;
using Ans.Net10.Common;

namespace Ans.Net10.Codegen.Models
{

    /// <summary>
    /// Построитель и семантический валидатор обогащенной модели схемы приложения.
    /// </summary>
    public static class SchemaModelBuilder
    {

        /* functions */


        /// <summary>
        /// Строит и проверяет семантическую модель <see cref="SchemaModel"/> из десериализованного <see cref="SchemaXml"/>.
        /// </summary>
        /// <param name="schemaXml">Десериализованная XML-схема данных.</param>
        /// <returns>Полностью разрешенная и провалидированная семантическая модель <see cref="SchemaModel"/>.</returns>
        /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="schemaXml"/> равен <see langword="null"/>.</exception>
        /// <exception cref="InvalidOperationException">Выбрасывается при обнаружении семантических ошибок или неразрешенных ссылок.</exception>
        public static SchemaModel Build(
            SchemaXml schemaXml)
        {
            ArgumentNullException.ThrowIfNull(schemaXml);

            var faces1 = _buildFaces(schemaXml.Faces);
            var enums1 = _buildEnums(schemaXml.Enums);

            List<CatalogModel> catalogs1 = [];
            Dictionary<string, EntityModel> allEntities1 = new(StringComparer.Ordinal);
            List<(EntityModel Entity, EntityXml Xml)> entityPairs1 = [];

            foreach (var catXml1 in schemaXml.Catalogs)
            {
                if (catalogs1.Any(x => x.Name == catXml1.Name))
                    throw new InvalidOperationException($"Duplicate catalog name '{catXml1.Name}'.");

                List<EntityModel> rootEntities1 = [];
                List<EntityModel> catAllEntities1 = [];
                var catalog1 = new CatalogModel
                {
                    Name = catXml1.Name,
                    Title = string.IsNullOrWhiteSpace(catXml1.Title) ? catXml1.Name : catXml1.Title,
                    IsApiExcluded = catXml1.NoApi,
                    RootEntities = rootEntities1,
                    AllEntities = catAllEntities1
                };

                foreach (var entXml1 in catXml1.Entities)
                {
                    var ent1 = _buildEntity(
                        entXml1, catalog1, parentEntity: null, faces1, enums1,
                        allEntities1, catAllEntities1, entityPairs1);
                    rootEntities1.Add(ent1);
                }

                catalogs1.Add(catalog1);
            }

            _resolveReferencesAndValidate(entityPairs1, allEntities1);

            var apiVersion1 = schemaXml.ApiVersion > 0
                ? schemaXml.ApiVersion
                : 1;

            return new SchemaModel
            {
                ApiVersion = apiVersion1,
                Catalogs = catalogs1,
                EntitiesByFullName = allEntities1,
                Faces = faces1,
                Enums = enums1
            };
        }


        /* privates */


        private static Dictionary<string, FaceModel> _buildFaces(
            IEnumerable<FaceXml> facesXml)
        {
            Dictionary<string, FaceModel> dict1 = new(StringComparer.Ordinal);
            foreach (var face1 in facesXml)
            {
                var title1 = string.IsNullOrWhiteSpace(face1.Title) ? face1.Name : face1.Title;
                var short1 = string.IsNullOrWhiteSpace(face1.Short) ? title1 : face1.Short;
                var model1 = new FaceModel(
                    face1.Name,
                    title1,
                    short1,
                    face1.Description,
                    face1.Sample,
                    face1.Link);
                if (!dict1.TryAdd(face1.Name, model1))
                    throw new InvalidOperationException($"Duplicate global face name '{face1.Name}'.");
            }
            return dict1;
        }


        private static Dictionary<string, EnumModel> _buildEnums(
            IEnumerable<EnumXml> enumsXml)
        {
            Dictionary<string, EnumModel> dict1 = new(StringComparer.Ordinal);
            foreach (var enum1 in enumsXml)
            {
                var model1 = _parseEnum(enum1.Name, enum1.Data, enum1.Localization, isFlags: false, isGlobal: true);
                if (!dict1.TryAdd(enum1.Name, model1))
                    throw new InvalidOperationException($"Duplicate global enum name '{enum1.Name}'.");
            }
            return dict1;
        }


        private static EntityModel _buildEntity(
            EntityXml xml,
            CatalogModel catalog,
            EntityModel? parentEntity,
            IReadOnlyDictionary<string, FaceModel> faces,
            IReadOnlyDictionary<string, EnumModel> globalEnums,
            Dictionary<string, EntityModel> allEntities,
            List<EntityModel> catAllEntities,
            List<(EntityModel Entity, EntityXml Xml)> entityPairs)
        {
            var prefix1 = parentEntity is not null ? parentEntity.FullName : catalog.Name;
            var fullName1 = $"{prefix1}{xml.Name}";
            if (allEntities.ContainsKey(fullName1))
                throw new InvalidOperationException($"Duplicate entity full name '{fullName1}'.");

            var props1 = _buildProperties(xml.Properties, fullName1, faces, globalEnums);
            var sorting1 = _resolveSorting(xml.Sorting, xml.Type);
            var regSorting1 = string.IsNullOrWhiteSpace(xml.RegSorting)
                ? sorting1
                : _parseSorting(xml.RegSorting);
            var funcTitle1 = _resolveFuncTitle(xml.FuncTitle, props1);
            var funcViewTitle1 = string.IsNullOrWhiteSpace(xml.FuncViewTitle)
                ? funcTitle1
                : xml.FuncViewTitle;

            List<EntityModel> children1 = [];
            List<ManyRefModel> manyRefs1 = [];

            var entity1 = new EntityModel
            {
                Name = xml.Name,
                PluralName = SuppLangEn.ToPluralStrict(xml.Name),
                FullName = fullName1,
                FullPluralName = SuppLangEn.ToPluralStrict(fullName1),
                Catalog = catalog,
                ParentEntity = parentEntity,
                ParentPtrName = parentEntity is not null ? "MasterPtr" : null,
                ParentRefName = parentEntity is not null ? "Ref_Master" : null,
                ChildEntities = children1,
                ManyRefs = manyRefs1,
                Type = xml.Type,
                Prohibits = _parseProhibits(xml.Prohibits),
                AfterAdd = xml.AfterAdd,
                Properties = props1,
                Extentions = _groupExtentions(xml.Extentions),
                UseInfo = xml.UseInfo,
                ItemsOnPage = xml.ItemsOnPage,
                IsHidden = xml.Hidden,
                Headers = _parseHeaders(xml.Headers, xml.Name, parentEntity?.Headers.Genitive),
                Description = xml.Description,
                Sorting = sorting1,
                IsReadonly = xml.Readonly,
                IsApiExcluded = xml.NoApi || catalog.IsApiExcluded || (parentEntity?.IsApiExcluded ?? false),
                RegSorting = regSorting1,
                CustomViewList = xml.CustomViewList,
                CustomViewAdd = xml.CustomViewAdd,
                CustomViewEdit = xml.CustomViewEdit,
                CustomViewDelete = xml.CustomViewDelete,
                FuncTitle = funcTitle1,
                FuncViewTitle = funcViewTitle1,
                Interface = xml.Interface
            };

            allEntities.Add(fullName1, entity1);
            catAllEntities.Add(entity1);
            entityPairs.Add((entity1, xml));

            foreach (var childXml1 in xml.Entities)
            {
                var child1 = _buildEntity(
                    childXml1, catalog, entity1, faces, globalEnums,
                    allEntities, catAllEntities, entityPairs);
                children1.Add(child1);
            }

            foreach (var mrXml1 in xml.ManyRefs)
                manyRefs1.Add(_buildManyRef(mrXml1, entity1, faces, globalEnums));

            return entity1;
        }


        private static ManyRefModel _buildManyRef(
            ManyRefXml xml,
            EntityModel sourceEntity,
            IReadOnlyDictionary<string, FaceModel> faces,
            IReadOnlyDictionary<string, EnumModel> globalEnums)
        {
            var fullName1 = $"{sourceEntity.FullName}To{xml.Target}Ref";
            var props1 = _buildProperties(xml.Properties, fullName1, faces, globalEnums);
            var sorting1 = _parseSorting(xml.Sorting);
            var regSorting1 = string.IsNullOrWhiteSpace(xml.RegSorting)
                ? sorting1
                : _parseSorting(xml.RegSorting);
            var funcTitle1 = _resolveFuncTitle(xml.FuncTitle, props1);
            var funcViewTitle1 = string.IsNullOrWhiteSpace(xml.FuncViewTitle)
                ? funcTitle1
                : xml.FuncViewTitle;

            return new ManyRefModel
            {
                SourceEntity = sourceEntity,
                TargetEntity = null!,
                FullName = fullName1,
                FullPluralName = SuppLangEn.ToPluralStrict(fullName1),
                IsExtended = xml.Ext,
                Properties = props1,
                Extentions = _groupExtentions(xml.Extentions),
                UseInfo = xml.UseInfo,
                ItemsOnPage = xml.ItemsOnPage,
                IsHidden = xml.Hidden,
                Headers = _parseHeaders(xml.Headers, xml.Target),
                Description = xml.Description,
                Sorting = sorting1,
                IsReadonly = xml.Readonly,
                IsApiExcluded = xml.NoApi || sourceEntity.IsApiExcluded,
                RegSorting = regSorting1,
                CustomViewList = xml.CustomViewList,
                CustomViewAdd = xml.CustomViewAdd,
                CustomViewEdit = xml.CustomViewEdit,
                CustomViewDelete = xml.CustomViewDelete,
                FuncTitle = funcTitle1,
                FuncViewTitle = funcViewTitle1,
                Interface = xml.Interface
            };
        }


        private static List<PropertyModel> _buildProperties(
            IEnumerable<PropertyXml> propsXml,
            string ownerFullName,
            IReadOnlyDictionary<string, FaceModel> faces,
            IReadOnlyDictionary<string, EnumModel> globalEnums)
        {
            List<PropertyModel> list1 = [];
            HashSet<string> names1 = new(StringComparer.Ordinal);
            foreach (var propXml1 in propsXml)
            {
                if (!names1.Add(propXml1.Name))
                    throw new InvalidOperationException(
                        $"Duplicate property '{propXml1.Name}' in '{ownerFullName}'.");
                list1.Add(_buildProperty(propXml1, ownerFullName, faces, globalEnums));
            }
            return list1;
        }


        private static PropertyModel _buildProperty(
            PropertyXml xml,
            string ownerFullName,
            IReadOnlyDictionary<string, FaceModel> faces,
            IReadOnlyDictionary<string, EnumModel> globalEnums)
        {
            faces.TryGetValue(xml.Name, out var face1);

            var title1 = xml.Title ?? face1?.Title ?? xml.Name;
            var short1 = xml.Short ?? face1?.Short ?? title1;
            var desc1 = xml.Description ?? face1?.Description;
            var sample1 = xml.Sample ?? face1?.Sample;
            var link1 = xml.Link ?? face1?.Link;

            var enum1 = _resolvePropertyEnum(xml, ownerFullName, globalEnums);
            var baseType1 = _mapCSharpBaseType(xml.Type, enum1);
            var isRequired1 = xml.Mode != PropertyModeEnum.Normal;
            var isNullable1 = _resolveIsNullable(xml, isRequired1);
            var csharpType1 = isNullable1 ? $"{baseType1}?" : baseType1;

            var isRef1 = xml.Type == PropertyTypeEnum.Reference;
            var columnName1 = isRef1 ? $"{xml.Name}Ptr" : xml.Name;
            var navName1 = isRef1 ? $"Ref_{xml.Name}" : null;

            return new PropertyModel
            {
                Name = xml.Name,
                ColumnName = columnName1,
                NavPropertyName = navName1,
                Title = title1,
                Short = short1,
                Description = desc1,
                Sample = sample1,
                Link = link1,
                Type = xml.Type,
                Mode = xml.Mode,
                CSharpBaseType = baseType1,
                CSharpType = csharpType1,
                IsNullable = isNullable1,
                IsRequired = isRequired1,
                IsUnique = xml.Mode == PropertyModeEnum.Unique,
                IsAbsoluteUnique = xml.Mode == PropertyModeEnum.AbsoluteUnique,
                LengthMin = xml.LengthMinSpecified ? xml.LengthMin : null,
                LengthMax = _resolveLengthMax(xml),
                Regex = xml.Regex,
                Hide = _parseHideFlags(xml.Hide),
                Readonly = _parseReadonlyFlags(xml.Readonly),
                IsApiExcluded = xml.NoApi,
                RefIncluding = xml.RefIncluding,
                Enum = enum1,
                ShowSlaves = _parseShowSlaves(xml.ShowSlaves, ownerFullName, xml.Name),
                FuncSql = xml.FuncSql,
                FuncInitAdd = xml.FuncInitAdd,
                FuncAdd = xml.FuncAdd,
                FuncEdit = xml.FuncEdit,
                FuncFix = xml.FuncFix,
                FuncDecodeEdit = xml.FuncDecodeEdit,
                FuncDecodeView = xml.FuncDecodeView,
                FuncEncodeSave = xml.FuncEncodeSave,
                Ctrl = xml.Ctrl,
                CtrlCell = xml.CtrlCell ?? xml.Ctrl,
                CtrlView = xml.CtrlView ?? xml.Ctrl,
                CtrlEdit = xml.CtrlEdit ?? xml.Ctrl,
                CtrlCellCss = xml.CtrlCellCss,
                CtrlViewCss = xml.CtrlViewCss,
                CtrlEditCss = xml.CtrlEditCss,
                CtrlTextMw = xml.CtrlTextMwSpecified ? xml.CtrlTextMw : null,
                CtrlReg = xml.CtrlReg,
                CtrlRegMode = xml.CtrlRegMode
            };
        }


        private static EnumModel? _resolvePropertyEnum(
            PropertyXml xml,
            string ownerFullName,
            IReadOnlyDictionary<string, EnumModel> globalEnums)
        {
            if (xml.Type is not (PropertyTypeEnum.Enum or PropertyTypeEnum.Set))
                return null;

            var isFlags1 = xml.Type == PropertyTypeEnum.Set;
            if (!string.IsNullOrWhiteSpace(xml.EnumData))
            {
                var enumName1 = $"{ownerFullName}{xml.Name}";
                return _parseEnum(enumName1, xml.EnumData, xml.EnumLocalization, isFlags1, isGlobal: false);
            }

            if (globalEnums.TryGetValue(xml.Name, out var global1))
                return global1 with { IsFlags = isFlags1 };

            throw new InvalidOperationException(
                $"Enum definition not found for property '{ownerFullName}.{xml.Name}'.");
        }


        private static EnumModel _parseEnum(
            string name,
            string? data,
            string? localization,
            bool isFlags,
            bool isGlobal)
        {
            if (string.IsNullOrWhiteSpace(data))
                throw new InvalidOperationException($"Enum '{name}' has empty data definition.");

            var locMap1 = _parseKeyValuePairs(localization, name);
            var dataMap1 = _parseKeyValuePairs(data, name);
            List<EnumItemModel> items1 = [];

            foreach (var kv1 in dataMap1)
            {
                if (!int.TryParse(kv1.Key, out var val1))
                    throw new InvalidOperationException(
                        $"Invalid integer value '{kv1.Key}' in enum '{name}'.");

                var title1 = locMap1.TryGetValue(kv1.Key, out var locTitle1)
                    ? locTitle1
                    : kv1.Value;
                items1.Add(new EnumItemModel(val1, kv1.Value, title1));
            }

            return new EnumModel(name, $"{name}Enum", isFlags, isGlobal, items1);
        }


        private static Dictionary<string, string> _parseKeyValuePairs(
            string? raw,
            string contextName)
        {
            Dictionary<string, string> dict1 = new(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(raw))
                return dict1;

            var parts1 = raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part1 in parts1)
            {
                var eqIdx1 = part1.IndexOf('=');
                if (eqIdx1 <= 0 || eqIdx1 == part1.Length - 1)
                    throw new InvalidOperationException(
                        $"Invalid key=value item '{part1}' in '{contextName}'.");

                var key1 = part1[..eqIdx1].Trim();
                var val1 = part1[(eqIdx1 + 1)..].Trim();
                if (!dict1.TryAdd(key1, val1))
                    throw new InvalidOperationException(
                        $"Duplicate key '{key1}' in '{contextName}'.");
            }
            return dict1;
        }


        private static string _mapCSharpBaseType(
            PropertyTypeEnum type,
            EnumModel? enumModel)
        {
            return type switch
            {
                PropertyTypeEnum.Text50 or PropertyTypeEnum.Text100 or PropertyTypeEnum.Text250
                    or PropertyTypeEnum.Text400 or PropertyTypeEnum.Text or PropertyTypeEnum.Memo
                    or PropertyTypeEnum.Name or PropertyTypeEnum.Varname or PropertyTypeEnum.Email
                    or PropertyTypeEnum.Json => "string",
                PropertyTypeEnum.Int or PropertyTypeEnum.Reference => "int",
                PropertyTypeEnum.Long => "long",
                PropertyTypeEnum.Float => "float",
                PropertyTypeEnum.Double => "double",
                PropertyTypeEnum.Decimal => "decimal",
                PropertyTypeEnum.DateTimeLocal or PropertyTypeEnum.DateTimeUtc => "DateTime",
                PropertyTypeEnum.DateOnly => "DateOnly",
                PropertyTypeEnum.TimeOnly => "TimeOnly",
                PropertyTypeEnum.Bool => "bool",
                PropertyTypeEnum.Guid => "Guid",
                PropertyTypeEnum.Enum or PropertyTypeEnum.Set => enumModel!.CSharpTypeName,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }


        private static bool _resolveIsNullable(
            PropertyXml xml,
            bool isRequired)
        {
            if (xml.NullableSpecified)
                return xml.Nullable;
            if (isRequired)
                return false;

            return xml.Type is PropertyTypeEnum.Text50 or PropertyTypeEnum.Text100
                or PropertyTypeEnum.Text250 or PropertyTypeEnum.Text400 or PropertyTypeEnum.Text
                or PropertyTypeEnum.Memo or PropertyTypeEnum.Name or PropertyTypeEnum.Varname
                or PropertyTypeEnum.Email or PropertyTypeEnum.Json or PropertyTypeEnum.Reference;
        }


        private static int? _resolveLengthMax(
            PropertyXml xml)
        {
            if (xml.LengthMaxSpecified)
                return xml.LengthMax;

            return xml.Type switch
            {
                PropertyTypeEnum.Text50 or PropertyTypeEnum.Varname => 50,
                PropertyTypeEnum.Text100 or PropertyTypeEnum.Name or PropertyTypeEnum.Email => 100,
                PropertyTypeEnum.Text250 => 250,
                PropertyTypeEnum.Text400 => 400,
                _ => null
            };
        }


        private static ProhibitFlags _parseProhibits(
            string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return ProhibitFlags.None;

            var flags1 = ProhibitFlags.None;
            foreach (var ch1 in raw)
            {
                flags1 |= ch1 switch
                {
                    'a' => ProhibitFlags.Add,
                    'e' => ProhibitFlags.Edit,
                    'd' => ProhibitFlags.Delete,
                    _ => throw new InvalidOperationException($"Unknown prohibit flag '{ch1}'.")
                };
            }
            return flags1;
        }


        private static PropertyHideFlags _parseHideFlags(
            string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return PropertyHideFlags.None;

            var flags1 = PropertyHideFlags.None;
            foreach (var ch1 in raw)
            {
                flags1 |= ch1 switch
                {
                    'l' => PropertyHideFlags.List,
                    'a' => PropertyHideFlags.Add,
                    'e' => PropertyHideFlags.Edit,
                    'd' => PropertyHideFlags.Delete,
                    _ => throw new InvalidOperationException($"Unknown hide flag '{ch1}'.")
                };
            }
            return flags1;
        }


        private static PropertyReadonlyFlags _parseReadonlyFlags(
            string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return PropertyReadonlyFlags.None;

            var flags1 = PropertyReadonlyFlags.None;
            foreach (var ch1 in raw)
            {
                flags1 |= ch1 switch
                {
                    'a' => PropertyReadonlyFlags.Add,
                    'e' => PropertyReadonlyFlags.Edit,
                    _ => throw new InvalidOperationException($"Unknown readonly flag '{ch1}'.")
                };
            }
            return flags1;
        }


        private static EntityHeaders _parseHeaders(
            string? raw,
            string fallbackName,
            string? parentGenitive = null)
        {
            var suffix1 = string.IsNullOrWhiteSpace(parentGenitive)
                ? string.Empty
                : $" {parentGenitive}";

            if (string.IsNullOrWhiteSpace(raw))
            {
                var base1 = $"{fallbackName}{suffix1}";
                return new EntityHeaders(base1, base1, base1);
            }

            var parts1 = raw.Split('|', StringSplitOptions.TrimEntries);
            var singular1 = parts1.Length > 0 && !string.IsNullOrEmpty(parts1[0]) ? parts1[0] : fallbackName;
            var plural1 = parts1.Length > 1 && !string.IsNullOrEmpty(parts1[1]) ? parts1[1] : singular1;
            var genitive1 = parts1.Length > 2 && !string.IsNullOrEmpty(parts1[2]) ? parts1[2] : singular1;

            return new EntityHeaders(
                $"{singular1}{suffix1}",
                $"{plural1}{suffix1}",
                $"{genitive1}{suffix1}");
        }


        private static List<SortRule> _resolveSorting(
            string? rawSorting,
            EntityTypeEnum entityType)
        {
            if (!string.IsNullOrWhiteSpace(rawSorting))
                return _parseSorting(rawSorting);

            return entityType == EntityTypeEnum.Ordered
                ? [new SortRule("Order", false)]
                : [];
        }


        private static List<SortRule> _parseSorting(
            string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return [];

            List<SortRule> list1 = [];
            var parts1 = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part1 in parts1)
            {
                var isDesc1 = part1.StartsWith('-');
                var propName1 = isDesc1 ? part1[1..].Trim() : part1;
                if (string.IsNullOrEmpty(propName1))
                    throw new InvalidOperationException($"Invalid sorting token '{part1}'.");
                list1.Add(new SortRule(propName1, isDesc1));
            }
            return list1;
        }


        private static string _resolveFuncTitle(
            string? rawFuncTitle,
            IReadOnlyList<PropertyModel> properties)
        {
            if (!string.IsNullOrWhiteSpace(rawFuncTitle))
                return rawFuncTitle;

            if (properties.Any(x => x.Name == "Title"))
                return "x.Title";
            if (properties.Any(x => x.Name == "Name"))
                return "x.Name";
            if (properties.Any(x => x.Name == "Code"))
                return "x.Code";
            return "x.Id.ToString()";
        }


        private static ShowSlavesInfo? _parseShowSlaves(
            string? raw,
            string entityName,
            string propName)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return null;

            var idx1 = raw.IndexOf(':');
            if (idx1 <= 0 || idx1 == raw.Length - 1)
                throw new InvalidOperationException(
                    $"Invalid show-slaves format '{raw}' on '{entityName}.{propName}'. Expected 'ChildEntity:Property'.");

            return new ShowSlavesInfo(raw[..idx1].Trim(), raw[(idx1 + 1)..].Trim());
        }


        private static Dictionary<(string Target, string Key), IReadOnlyList<string>> _groupExtentions(
            IEnumerable<ExtentionXml> extentions)
        {
            var temp1 = new Dictionary<(string Target, string Key), List<string>>();
            foreach (var ext1 in extentions)
            {
                var key1 = (ext1.Target, ext1.Key);
                if (!temp1.TryGetValue(key1, out var list1))
                {
                    list1 = [];
                    temp1.Add(key1, list1);
                }
                if (!string.IsNullOrEmpty(ext1.Value))
                    list1.Add(ext1.Value);
            }
            return temp1.ToDictionary(
                x => x.Key,
                x => (IReadOnlyList<string>)x.Value);
        }


        private static void _resolveReferencesAndValidate(
            List<(EntityModel Entity, EntityXml Xml)> entityPairs,
            Dictionary<string, EntityModel> allEntities)
        {
            foreach (var (entity1, xml1) in entityPairs)
            {
                foreach (var prop1 in entity1.Properties)
                {
                    if (prop1.Type == PropertyTypeEnum.Reference)
                    {
                        if (!allEntities.TryGetValue(prop1.Name, out var target1))
                            throw new InvalidOperationException(
                                $"Reference property '{entity1.FullName}.{prop1.Name}' targets unknown entity '{prop1.Name}'.");

                        prop1.TargetEntity = target1;
                        target1.IncomingReferences.Add(prop1);
                    }

                    if (prop1.ShowSlaves is not null)
                    {
                        var slave1 = entity1.ChildEntities
                            .FirstOrDefault(x => x.Name == prop1.ShowSlaves.SlaveEntityName)
                            ?? throw new InvalidOperationException(
                                $"Attribute show-slaves on '{entity1.FullName}.{prop1.Name}' references unknown child entity '{prop1.ShowSlaves.SlaveEntityName}'.");

                        if (!slave1.Properties.Any(x => x.Name == prop1.ShowSlaves.SlavePropertyName))
                            throw new InvalidOperationException(
                                $"Attribute show-slaves on '{entity1.FullName}.{prop1.Name}' references unknown property '{prop1.ShowSlaves.SlavePropertyName}' on '{slave1.FullName}'.");
                    }
                }

                for (int i = 0; i < entity1.ManyRefs.Count; i++)
                {
                    var targetName1 = xml1.ManyRefs[i].Target;
                    if (!allEntities.TryGetValue(targetName1, out var targetEnt1))
                        throw new InvalidOperationException(
                            $"ManyRef on '{entity1.FullName}' targets unknown entity '{targetName1}'.");

                    entity1.ManyRefs[i].TargetEntity = targetEnt1;
                }
            }
        }

    }

}
