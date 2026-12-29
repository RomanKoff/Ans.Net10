// rev 2026-12-29

using Ans.Net10.Codegen.Models;
using Ans.Net10.Codegen.Xml;
using System.Text;

namespace Ans.Net10.Codegen.Generators
{

    /// <summary>
    /// Генератор единого контекста БД (<c>AppDbContext.cs</c>) и инициализатора (<c>AppDbContext_Init.cs</c>) для PostgreSQL.
    /// </summary>
    public sealed class CommonDbContextGen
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

            var allEntities1 = schema.Catalogs.SelectMany(x => x.AllEntities).ToList();
            var allManyRefs1 = allEntities1.SelectMany(x => x.ManyRefs).ToList();

            var dbContextContent1 = _renderDbContextFile(allEntities1, allManyRefs1, options);
            await SuppCodegen.WriteFileAsync(
                Path.Combine(options.CommonPath, $"{options.DbContextName}.cs"),
                dbContextContent1,
                options,
                cancellationToken);

            var dbInitContent1 = _renderDbInitFile(options);
            await SuppCodegen.WriteFileAsync(
                Path.Combine(options.CommonPath, $"{options.DbContextName}_Init.cs"),
                dbInitContent1,
                options,
                cancellationToken);
        }


        /* privates */


        private static string _renderDbInitFile(
            CodegenOptions options)
        {
            var ctx1 = options.DbContextName;
            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}

                using Microsoft.Extensions.Configuration;
                using Microsoft.Extensions.DependencyInjection;
                using Microsoft.Extensions.Hosting;
                using System.Diagnostics;

                namespace {{options.CommonNamespace}}
                {

                    /// <summary>
                    /// Методы расширения для инициализации базы данных <see cref="{{ctx1}}"/>.
                    /// </summary>
                    public static class {{ctx1}}_Init
                    {
                        /// <summary>
                        /// Проверяет создание базы данных и выполняет начальное заполнение при старте приложения.
                        /// </summary>
                        public static void {{ctx1}}_Prepare(
                            this IHost host,
                            Action<IConfiguration, {{ctx1}}>? initData = null)
                        {
                            using var scope1 = host.Services.CreateScope();
                            var provider1 = scope1.ServiceProvider;
                            var config1 = provider1.GetRequiredService<IConfiguration>();
                            var context1 = provider1.GetRequiredService<{{ctx1}}>();
                            _ = context1.{{ctx1}}_EnsureCreated(config1, initData);
                        }

                        /// <summary>
                        /// Создает схему базы данных, если она еще не создана, и вызывает делегат начальной инициализации.
                        /// </summary>
                        public static bool {{ctx1}}_EnsureCreated(
                            this {{ctx1}} context,
                            IConfiguration configuration,
                            Action<IConfiguration, {{ctx1}}>? initData = null)
                        {
                            if (!context.Database.EnsureCreated())
                                return false;
                            Debug.WriteLine("[{{options.CommonNamespace}}.{{ctx1}}_Init] Prepare Db");
                            initData?.Invoke(configuration, context);
                            return true;
                        }
                    }

                }
                """;
        }


        private static string _renderDbContextFile(
            List<EntityModel> entities,
            List<ManyRefModel> manyRefs,
            CodegenOptions options)
        {
            var dbSetsSb1 = new StringBuilder("""


                        /* sets */


                """);
            foreach (var ent1 in entities)
            {
                dbSetsSb1.Append($$"""

                        /// <summary>
                        /// Набор данных: {{ent1.Headers.Plural}}.
                        /// </summary>
                        public DbSet<{{ent1.FullName}}> {{ent1.FullPluralName}} { get; set; } = null!;

                """);
            }
            foreach (var mr1 in manyRefs)
            {
                dbSetsSb1.Append($$"""

                        /// <summary>
                        /// Набор данных связей: {{mr1.SourceEntity.Headers.Singular}} — {{mr1.TargetEntity.Headers.Singular}}.
                        /// </summary>
                        public DbSet<{{mr1.FullName}}> {{mr1.FullPluralName}} { get; set; } = null!;

                """);
            }

            var configsSb1 = new StringBuilder();
            foreach (var ent1 in entities)
                configsSb1.AppendLine(_renderEntityConfig(ent1));
            foreach (var mr1 in manyRefs)
                configsSb1.AppendLine(_renderManyRefConfig(mr1));

            var ctx1 = options.DbContextName;
            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}

                using {{options.CommonNamespace}}.Entities;
                using Microsoft.EntityFrameworkCore;

                namespace {{options.CommonNamespace}}
                {

                    /// <summary>
                    /// Единый контекст базы данных приложения Entity Framework Core.
                    /// </summary>
                    public partial class {{ctx1}}(
                        DbContextOptions<{{ctx1}}> options)
                        : DbContext(options)
                    {{{dbSetsSb1}}

                        /* methods */


                        /// <inheritdoc />
                        protected override void OnModelCreating(
                            ModelBuilder modelBuilder)
                        {
                            base.OnModelCreating(modelBuilder);
                            {{configsSb1}}
                            OnModelCreatingPartial(modelBuilder);
                        }


                        partial void OnModelCreatingPartial(
                            ModelBuilder modelBuilder);

                    }

                }
                """;
        }


        private static string _renderEntityConfig(
            EntityModel entity)
        {
            var sb1 = new StringBuilder();
            sb1.Append($$"""

                            modelBuilder.Entity<{{entity.FullName}}>(b =>
                            {
                                b.ToTable("{{entity.FullPluralName}}");
                                b.HasKey(x => x.Id);
                """);

            if (entity.ParentEntity is not null)
            {
                sb1.Append($$"""

                                b.HasOne(x => x.Ref_Master).WithMany(x => x.List_{{entity.FullPluralName}}).HasForeignKey(x => x.MasterPtr).OnDelete(DeleteBehavior.Cascade);
                """);
            }

            if (entity.Type == EntityTypeEnum.Tree)
            {
                sb1.Append("""

                                b.HasOne(x => x.Ref_Parent).WithMany(x => x.List_Childs).HasForeignKey(x => x.ParentPtr).OnDelete(DeleteBehavior.Restrict);
                """);
            }

            if (entity.UseInfo)
            {
                sb1.Append("""

                                b.Property(x => x.DateCreate).HasColumnType("timestamp with time zone");
                                b.Property(x => x.DateUpdate).HasColumnType("timestamp with time zone");
                """);
            }

            sb1.Append(_renderPropertiesConfig(entity.Properties, hasMaster: entity.ParentEntity is not null));
            sb1.Append(SuppCodegen.RenderExtentions(entity.Extentions, "DbContext", "ModelBuilder", "\t\t\t"));
            sb1.Append("""

                            });
                """);

            return sb1.ToString();
        }


        private static string _renderManyRefConfig(
            ManyRefModel manyRef)
        {
            var targetPtr1 = $"{manyRef.TargetEntity.FullName}Ptr";
            var targetRef1 = $"Ref_{manyRef.TargetEntity.FullName}";

            var sb1 = new StringBuilder();
            sb1.Append($$"""

                            modelBuilder.Entity<{{manyRef.FullName}}>(b =>
                            {
                                b.ToTable("{{manyRef.FullPluralName}}");
                                b.HasKey(x => x.Id);
                                b.HasIndex(x => new { x.MasterPtr, x.{{targetPtr1}} }){{(manyRef.IsExtended ? "" : ".IsUnique()")}};
                                b.HasOne(x => x.Ref_Master).WithMany(x => x.List_{{manyRef.FullPluralName}}).HasForeignKey(x => x.MasterPtr).OnDelete(DeleteBehavior.Cascade);
                                b.HasOne(x => x.{{targetRef1}}).WithMany().HasForeignKey(x => x.{{targetPtr1}}).OnDelete(DeleteBehavior.Restrict);
                """);

            if (manyRef.UseInfo)
            {
                sb1.Append("""

                                b.Property(x => x.DateCreate).HasColumnType("timestamp with time zone");
                                b.Property(x => x.DateUpdate).HasColumnType("timestamp with time zone");
                """);
            }

            sb1.Append(_renderPropertiesConfig(manyRef.Properties, hasMaster: true));
            sb1.Append(SuppCodegen.RenderExtentions(manyRef.Extentions, "DbContext", "ModelBuilder", "\t\t\t"));
            sb1.Append("""

                            });
                """);

            return sb1.ToString();
        }


        private static string _renderPropertiesConfig(
            IReadOnlyList<PropertyModel> properties,
            bool hasMaster)
        {
            var sb1 = new StringBuilder();
            foreach (var prop1 in properties)
            {
                if (prop1.Type == PropertyTypeEnum.Reference && prop1.TargetEntity is not null)
                {
                    sb1.Append($$"""

                                    b.HasOne(x => x.{{prop1.NavPropertyName}}).WithMany().HasForeignKey(x => x.{{prop1.ColumnName}}).OnDelete(DeleteBehavior.Restrict);
                    """);
                }

                List<string> chain1 = [];
                if (prop1.IsRequired)
                    chain1.Add(".IsRequired()");
                if (prop1.LengthMax is not null)
                    chain1.Add($".HasMaxLength({prop1.LengthMax})");


                var colType1 = _getPostgresColumnType(prop1.Type);
                if (colType1 is not null)
                    chain1.Add($".HasColumnType(\"{colType1}\")");

                if (!string.IsNullOrWhiteSpace(prop1.FuncSql))
                    chain1.Add($".HasDefaultValueSql(\"{prop1.FuncSql.Replace("\"", "\\\"")}\")");

                if (chain1.Count > 0)
                    sb1.Append($$"""

                                    b.Property(x => x.{{prop1.ColumnName}}){{string.Concat(chain1)}};
                    """);

                if (prop1.IsAbsoluteUnique || (prop1.IsUnique && !hasMaster))
                    sb1.Append($$"""

                                    b.HasIndex(x => x.{{prop1.ColumnName}}).IsUnique();
                    """);

                else if (prop1.IsUnique && hasMaster)
                    sb1.Append($$"""

                                    b.HasIndex(x => new { x.MasterPtr, x.{{prop1.ColumnName}} }).IsUnique();
                    """);

            }
            return sb1.ToString();
        }


        private static string? _getPostgresColumnType(
            PropertyTypeEnum type)
        {
            return type switch
            {
                PropertyTypeEnum.DateTimeLocal => "timestamp without time zone",
                PropertyTypeEnum.DateTimeUtc => "timestamp with time zone",
                PropertyTypeEnum.Json => "jsonb",
                _ => null
            };
        }

    }

}
