// rev 2026-12-10

using Ans.Net10.Codegen.Models;
using System.Text;

namespace Ans.Net10.Codegen.Generators
{

    /// <summary>
    /// Генератор единого фасада доступа к репозиториям и общим справочникам (<c>DbHub.cs</c>).
    /// </summary>
    public sealed class CommonDbHubGen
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

            var content1 = _renderDbHubFile(schema, options);
            await SuppCodegen.WriteFileAsync(
                Path.Combine(options.CommonPath, "DbHub.cs"),
                content1,
                options,
                cancellationToken);
        }


        /* privates */


        private static string _renderDbHubFile(
            SchemaModel schema,
            CodegenOptions options)
        {
            var reposSb1 = new StringBuilder();
            foreach (var cat1 in schema.Catalogs)
            {
                foreach (var ent1 in cat1.AllEntities)
                {
                    reposSb1.Append($$"""


                            /// <summary>
                            /// Репозиторий: {{ent1.Headers.Plural}}.
                            /// </summary>
                            public IRep_{{ent1.FullPluralName}} Rep_{{ent1.FullPluralName}}
                                => field ??= new Rep_{{ent1.FullPluralName}}(Db);

                    """);

                    foreach (var mr1 in ent1.ManyRefs)
                    {
                        reposSb1.Append($$"""


                                /// <summary>
                                /// Репозиторий связей: {{mr1.SourceEntity.Headers.Singular}} — {{mr1.TargetEntity.Headers.Singular}}.
                                /// </summary>
                                public IRep_{{mr1.FullPluralName}} Rep_{{mr1.FullPluralName}}
                                    => field ??= new Rep_{{mr1.FullPluralName}}(Db);

                        """);
                    }
                }
            }
            if (reposSb1.Length > 0)
                reposSb1.Insert(0, """



                            /* repositories */

                    """);


            var enumsSb1 = new StringBuilder();
            foreach (var enum1 in schema.Enums.Values.OrderBy(x => x.Name, StringComparer.Ordinal))
            {
                var itemsSb1 = new StringBuilder();
                foreach (var item1 in enum1.Items)
                {
                    var title1 = item1.Title.Replace("\"", "\\\"");
                    itemsSb1.Append($$"""

                                    reg1.Add("{{item1.Value}}", "{{title1}}", 0, false);
                    """);
                }

                enumsSb1.Append($$"""


                        /// <summary>
                        /// Справочник перечисления {{enum1.Name}}.
                        /// </summary>
                        public RegistryList Enum_{{enum1.Name}}
                        {
                            get
                            {
                                if (field is not null)
                                    return field;
                                var reg1 = new RegistryList();{{itemsSb1}}
                                return field = reg1;
                            }
                        }

                """);
            }
            if (enumsSb1.Length > 0)
                enumsSb1.Insert(0, """



                            /* enums */

                    """);

            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}

                using {{options.CommonNamespace}}.Repositories;
                using Ans.Net10.Common;

                namespace {{options.CommonNamespace}}
                {

                    /// <summary>
                    /// Единый фасад доступа к репозиториям и общим справочникам базы данных.
                    /// </summary>
                    public partial class DbHub(
                        {{options.DbContextName}} db)
                    {

                        /* readonly properties */


                        /// <summary>Экземпляр контекста базы данных.</summary>
                        public {{options.DbContextName}} Db { get; } = db;{{reposSb1}}{{enumsSb1}}

                        /* methods */


                        /// <summary>
                        /// Асинхронно сохраняет все накопленные изменения в базе данных.
                        /// </summary>
                        public Task<int> SaveChangesAsync(
                            CancellationToken cancellationToken = default)
                        {
                            return Db.SaveChangesAsync(cancellationToken);
                        }

                    }

                }
                """;
        }

    }

}
