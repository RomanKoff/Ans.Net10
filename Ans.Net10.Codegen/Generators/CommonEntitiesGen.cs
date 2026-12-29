// rev 2026-12-29

using Ans.Net10.Codegen.Models;
using Ans.Net10.Codegen.Xml;
using System.Text;

namespace Ans.Net10.Codegen.Generators
{

    /// <summary>
    /// Генератор общих перечислений (<c>Entities/~enums.cs</c>) и классов сущностей (<c>Entities/*.cs</c>).
    /// </summary>
    public sealed class CommonEntitiesGen
        : ICodeGenerator
    {

        /* methods */


        /// <inheritdoc />
        public async Task GenerateAsync(
            SchemaModel schema,
            CodegenOptions options,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(schema);
            ArgumentNullException.ThrowIfNull(options);

            if (!options.IsCommonEnabled)
                return;

            var entitiesDir1 = Path.Combine(options.CommonPath, "Entities");

            if (schema.Enums.Count > 0)
            {
                var enumsContent1 = _renderGlobalEnumsFile(schema.Enums.Values, options);
                await SuppCodegen.WriteFileAsync(
                    Path.Combine(entitiesDir1, "~enums.cs"),
                    enumsContent1,
                    options,
                    cancellationToken);
            }

            foreach (var cat1 in schema.Catalogs)
            {
                foreach (var ent1 in cat1.AllEntities)
                {
                    var entContent1 = _renderEntityFile(ent1, options);
                    await SuppCodegen.WriteFileAsync(
                        Path.Combine(entitiesDir1, $"{ent1.FullName}.cs"),
                        entContent1,
                        options,
                        cancellationToken);

                    foreach (var mr1 in ent1.ManyRefs)
                    {
                        var mrContent1 = _renderManyRefFile(mr1, options);
                        await SuppCodegen.WriteFileAsync(
                            Path.Combine(entitiesDir1, $"{mr1.FullName}.cs"),
                            mrContent1,
                            options,
                            cancellationToken);
                    }
                }
            }
        }


        /* privates */


        private static string _addUsing(
            CodegenOptions options,
            bool includeResources)
        {
            var resUsing1 = includeResources && options.GenerateResources
                ? $"\nusing {options.CommonNamespace}.Resources;"
                : string.Empty;

            return $$"""

                using Ans.Net10.Common.Crud;{{resUsing1}}
                using Microsoft.EntityFrameworkCore;
                using System.ComponentModel.DataAnnotations;
                using System.ComponentModel.DataAnnotations.Schema;
                using System.Text.Json.Serialization;
                using System.Xml.Serialization;

                """;
        }


        private static string _renderGlobalEnumsFile(
            IEnumerable<EnumModel> enums,
            CodegenOptions options)
        {
            var sb1 = new StringBuilder();
            foreach (var enum1 in enums.OrderBy(x => x.CSharpTypeName, StringComparer.Ordinal))
                sb1.AppendLine(_renderEnumDeclaration(enum1));

            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}

                using System.ComponentModel.DataAnnotations;

                namespace {{options.CommonNamespace}}.Entities
                {
                {{sb1}}}
                """;
        }


        private static string _renderEnumDeclaration(
            EnumModel enumModel)
        {
            var flagsAttr1 = enumModel.IsFlags
                ? "\n\t[Flags]"
                : string.Empty;
            var sb1 = new StringBuilder();
            foreach (var item1 in enumModel.Items)
                sb1.Append($$"""

                        /// <summary>
                        /// {{item1.Title}}
                        /// </summary>
                        [Display(Name = "{{item1.Title.Replace("\"", "\\\"")}}")]
                        {{item1.Name}} = {{item1.Value}},

                """);
            return $$"""

                    /// <summary>
                    /// Перечисление {{enumModel.Name}}.
                    /// </summary>{{flagsAttr1}}
                    public enum {{enumModel.CSharpTypeName}}
                        : int
                    {{{sb1}}    }

                """;
        }


        private static string _renderEntityFile(
    EntityModel entity,
    CodegenOptions options)
        {
            var localEnumsSb1 = new StringBuilder();
            foreach (var prop1 in entity.Properties)
            {
                if (prop1.Enum is { IsGlobal: false })
                {
                    localEnumsSb1.AppendLine();
                    localEnumsSb1.AppendLine(_renderEnumDeclaration(prop1.Enum));
                }
            }

            List<string> interfaces1 = [entity.ParentEntity is not null ? "ISlaveEntity" : "IMasterEntity"];
            if (!string.IsNullOrWhiteSpace(entity.Interface))
                interfaces1.Add(entity.Interface);

            var resClass1 = options.GenerateResources
                ? $"Res_{entity.FullName}"
                : null;
            var indexAttrs1 = _renderIndexAttributes(entity.Properties, hasMaster: entity.ParentEntity is not null);
            var sysProps1 = _renderEntitySystemProperties(entity);
            var userProps1 = _renderUserProperties(entity.Properties, resClass1);
            var navCols1 = _renderEntityNavigations(entity);
            var extBody1 = SuppCodegen.RenderExtentions(entity.Extentions, "Entity", "Body");

            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}
                {{_addUsing(options, includeResources: true)}}
                namespace {{options.CommonNamespace}}.Entities
                {{{localEnumsSb1}}

                    /// <summary>
                    /// {{entity.Description ?? entity.Headers.Singular}}
                    /// </summary>{{indexAttrs1}}
                    public partial class {{entity.FullName}}
                        : {{string.Join(", ", interfaces1)}}
                    {{{sysProps1}}{{userProps1}}{{navCols1}}{{extBody1}}
                    }

                }
                """;
        }


        private static string _renderPropertyAttributes(
            PropertyModel prop,
            string? resourceClassName)
        {
            var sb1 = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(resourceClassName))
            {
                sb1.Append($"\n\t\t[Display(Name = \"{prop.ColumnName}\", ResourceType = typeof({resourceClassName}))]");
            }
            else
            {
                var title1 = prop.Title.Replace("\"", "\\\"");
                sb1.Append($"\n\t\t[Display(Name = \"{title1}\")]");
            }

            if (prop.IsRequired && prop.CSharpType == "string")
                sb1.Append("\n\t\t[Required]");

            if (prop.LengthMin is not null && prop.LengthMax is not null)
                sb1.Append($"\n\t\t[StringLength({prop.LengthMax}, MinimumLength = {prop.LengthMin})]");
            else if (prop.LengthMax is not null)
                sb1.Append($"\n\t\t[MaxLength({prop.LengthMax})]");
            else if (prop.LengthMin is not null)
                sb1.Append($"\n\t\t[MinLength({prop.LengthMin})]");

            if (prop.Type == PropertyTypeEnum.Email)
                sb1.Append("\n\t\t[EmailAddress]");

            if (!string.IsNullOrWhiteSpace(prop.Regex))
                sb1.Append($"\n\t\t[RegularExpression(@\"{prop.Regex.Replace("\"", "\"\"")}\")]");

            return sb1.ToString();
        }


        private static string _renderIndexAttributes(
            IReadOnlyList<PropertyModel> properties,
            bool hasMaster)
        {
            var sb1 = new StringBuilder();
            foreach (var prop1 in properties.Where(x => x.IsUnique || x.IsAbsoluteUnique))
            {
                if (hasMaster && !prop1.IsAbsoluteUnique)
                    sb1.Append($"\n\t[Index(nameof(MasterPtr), nameof({prop1.ColumnName}), IsUnique = true)]");
                else
                    sb1.Append($"\n\t[Index(nameof({prop1.ColumnName}), IsUnique = true)]");
            }
            return sb1.ToString();
        }


        private static string _renderEntitySystemProperties(
            EntityModel entity)
        {
            var sb1 = new StringBuilder();
            sb1.Append("""


                        /* system properties */


                        /// <summary>
                        /// Уникальный идентификатор сущности.
                        /// </summary>
                        public int Id { get; set; }

                """);

            if (entity.ParentEntity is not null)
            {
                var parentGen1 = entity.ParentEntity.Headers.Genitive;
                sb1.Append($$"""

                        /// <summary>
                        /// Идентификатор родительской сущности ({{parentGen1}}).
                        /// </summary>
                        public int MasterPtr { get; set; }

                        /// <summary>
                        /// Навигационное свойство родительской сущности ({{parentGen1}}).
                        /// </summary>
                        [JsonIgnore, XmlIgnore]
                        public virtual {{entity.ParentEntity.FullName}}? Ref_Master { get; set; }

                """);
            }

            if (entity.Type == EntityTypeEnum.Ordered)
            {
                sb1.Append("""

                        /// <summary>
                        /// Порядок сортировки записи.
                        /// </summary>
                        public int Order { get; set; }

                """);
            }

            if (entity.Type == EntityTypeEnum.Tree)
            {
                sb1.Append($$"""

                        /// <summary>
                        /// Идентификатор родительского узла иерархии.
                        /// </summary>
                        public int? ParentPtr { get; set; }

                        /// <summary>
                        /// Навигационное свойство родительского узла иерархии.
                        /// </summary>
                        [JsonIgnore, XmlIgnore]
                        public virtual {{entity.FullName}}? Ref_Parent { get; set; }

                """);
            }

            if (entity.UseInfo)
                sb1.Append(_renderUseInfoProperties());

            return sb1.ToString();
        }


        private static string _renderUseInfoProperties()
        {
            return """

                    /// <summary>
                    /// Дата и время создания записи (UTC).
                    /// </summary>
                    public DateTime DateCreate { get; set; }

                    /// <summary>
                    /// Пользователь, создавший запись.
                    /// </summary>
                    public string? UserCreate { get; set; }

                    /// <summary>
                    /// Дата и время последнего изменения записи (UTC).
                    /// </summary>
                    public DateTime? DateUpdate { get; set; }

                    /// <summary>
                    /// Пользователь, последним изменивший запись.
                    /// </summary>
                    public string? UserUpdate { get; set; }

            """;
        }


        private static string _renderUserProperties(
            IReadOnlyList<PropertyModel> properties,
            string? resourceClassName)
        {
            if (properties.Count == 0)
                return string.Empty;
            var sb1 = new StringBuilder();
            sb1.Append("""


                        /* properties */


                """);
            foreach (var prop1 in properties)
            {
                var attrs1 = _renderPropertyAttributes(prop1, resourceClassName);
                var summary1 = prop1.Description ?? prop1.Title;
                if (prop1.Type == PropertyTypeEnum.Reference && prop1.TargetEntity is not null)
                {
                    sb1.Append($$"""

                            /// <summary>
                            /// {{summary1}}
                            /// </summary>{{attrs1}}
                            public {{prop1.CSharpType}} {{prop1.ColumnName}} { get; set; }

                            /// <summary>
                            /// Навигационное свойство ({{prop1.Title}}).
                            /// </summary>
                            [JsonIgnore, XmlIgnore]
                            public virtual {{prop1.TargetEntity.FullName}}? {{prop1.NavPropertyName}} { get; set; }

                    """);
                }
                else
                {
                    var init1 = prop1.CSharpType == "string" ? " = string.Empty;" : string.Empty;
                    sb1.Append($$"""

                            /// <summary>
                            /// {{summary1}}
                            /// </summary>{{attrs1}}
                            public {{prop1.CSharpType}} {{prop1.Name}} { get; set; }{{init1}}

                    """);
                }
            }
            return sb1.ToString();
        }


        private static string _renderEntityNavigations(
            EntityModel entity)
        {
            var sb1 = new StringBuilder();

            if (entity.Type == EntityTypeEnum.Tree)
            {
                sb1.Append($$"""

                        /// <summary>
                        /// Дочерние узлы иерархии.
                        /// </summary>
                        [JsonIgnore, XmlIgnore]
                        public virtual ICollection<{{entity.FullName}}> List_Childs { get; set; } = [];

                """);
            }

            foreach (var child1 in entity.ChildEntities)
            {
                sb1.Append($$"""

                        /// <summary>
                        /// Подчиненные записи ({{child1.Headers.Plural}}).
                        /// </summary>
                        [JsonIgnore, XmlIgnore]
                        public virtual ICollection<{{child1.FullName}}> List_{{child1.FullPluralName}} { get; set; } = [];

                """);
            }

            foreach (var mr1 in entity.ManyRefs)
            {
                sb1.Append($$"""

                        /// <summary>
                        /// Связи многие-ко-многим ({{mr1.TargetEntity.Headers.Plural}}).
                        /// </summary>
                        [JsonIgnore, XmlIgnore]
                        public virtual ICollection<{{mr1.FullName}}> List_{{mr1.FullPluralName}} { get; set; } = [];

                """);

                if (!mr1.IsExtended && mr1.Properties.Count == 0)
                {
                    sb1.Append($$"""

                            /// <summary>
                            /// Массив идентификаторов связанных записей ({{mr1.TargetEntity.Headers.Plural}}).
                            /// </summary>
                            [NotMapped, JsonIgnore, XmlIgnore]
                            public virtual int[] DataSM_{{mr1.TargetEntity.FullPluralName}} { get; set; } = [];

                    """);
                }
            }

            if (sb1.Length > 0)
                sb1.Insert(0, """


                            /* navigation properties */


                    """);

            return sb1.ToString();
        }


        private static string _renderManyRefFile(
            ManyRefModel manyRef,
            CodegenOptions options)
        {
            List<string> interfaces1 = ["ISlaveEntity"];
            if (!string.IsNullOrWhiteSpace(manyRef.Interface))
                interfaces1.Add(manyRef.Interface);

            var ifaceLine1 = $"\n\t\t: {string.Join(", ", interfaces1)}";
            var srcGen1 = manyRef.SourceEntity.Headers.Genitive;
            var trgGen1 = manyRef.TargetEntity.Headers.Genitive;
            var targetName1 = manyRef.TargetEntity.FullName;
            var useInfo1 = manyRef.UseInfo ? _renderUseInfoProperties() : string.Empty;
            var userProps1 = _renderUserProperties(manyRef.Properties, resourceClassName: null);
            var extBody1 = SuppCodegen.RenderExtentions(manyRef.Extentions, "Entity", "Body");

            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}
                {{_addUsing(options, includeResources: false)}}
                namespace {{options.CommonNamespace}}.Entities
                {

                    /// <summary>
                    /// {{manyRef.Description ?? $"Связь многие-ко-многим: {manyRef.SourceEntity.Headers.Singular} — {manyRef.TargetEntity.Headers.Singular}."}}
                    /// </summary>
                    public partial class {{manyRef.FullName}}{{ifaceLine1}}
                    {

                        /* system properties */


                        /// <summary>
                        /// Уникальный идентификатор записи связи.
                        /// </summary>
                        public int Id { get; set; }

                        /// <summary>
                        /// Идентификатор исходной сущности ({{srcGen1}}).
                        /// </summary>
                        public int MasterPtr { get; set; }

                        /// <summary>
                        /// Навигационное свойство исходной сущности ({{srcGen1}}).
                        /// </summary>
                        [JsonIgnore, XmlIgnore]
                        public virtual {{manyRef.SourceEntity.FullName}}? Ref_Master { get; set; }

                        /// <summary>
                        /// Идентификатор целевой сущности ({{trgGen1}}).
                        /// </summary>
                        public int {{targetName1}}Ptr { get; set; }

                        /// <summary>
                        /// Навигационное свойство целевой сущности ({{trgGen1}}).
                        /// </summary>
                        [JsonIgnore, XmlIgnore]
                        public virtual {{targetName1}}? Ref_{{targetName1}} { get; set; }{{useInfo1}}{{userProps1}}{{extBody1}}

                    }

                }
                """;
        }

    }

}
