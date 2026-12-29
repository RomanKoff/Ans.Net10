// rev 2026-12-29

using Ans.Net10.Codegen.Models;
using Ans.Net10.Codegen.Xml;
using System.Security;
using System.Text;

namespace Ans.Net10.Codegen.Generators
{

    /// <summary>
    /// Генератор версионированных DTO-моделей для проекта Web API (<c>Models/V{N}</c>).
    /// </summary>
    public sealed class ApiModelsGen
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

            if (!options.IsApiEnabled || !options.GenerateApiModels)
                return;

            var apiVersion1 = options.ApiVersion ?? schema.ApiVersion;
            var modelsDir1 = Path.Combine(options.ApiWebAppPath, "Models", $"V{apiVersion1}");

            await SuppCodegen.WriteFileAsync(
                Path.Combine(modelsDir1, "~common.cs"),
                _renderCommonFile(options, apiVersion1),
                options,
                cancellationToken);

            foreach (var catalog1 in schema.Catalogs)
            {
                foreach (var entity1 in catalog1.AllEntities)
                {
                    if (!SuppCodegen.ShouldGenerateApi(entity1, options))
                        continue;

                    cancellationToken.ThrowIfCancellationRequested();

                    await SuppCodegen.WriteFileAsync(
                        Path.Combine(modelsDir1, $"{entity1.FullName}Dto.cs"),
                        _renderEntityDtoFile(entity1, options, apiVersion1),
                        options,
                        cancellationToken);

                    foreach (var mr1 in entity1.ManyRefs.Where(
                        x => !x.IsApiExcluded
                        && !x.TargetEntity.IsApiExcluded
                        && x.IsExtended))
                    {
                        await SuppCodegen.WriteFileAsync(
                            Path.Combine(modelsDir1, $"{mr1.FullName}Dto.cs"),
                            _renderManyRefDtoFile(mr1, options, apiVersion1),
                            options,
                            cancellationToken);
                    }
                }
            }
        }


        /* privates */


        private static string _renderCommonFile(
            CodegenOptions options,
            int apiVersion)
        {
            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}

                namespace {{options.ApiWebAppNamespace}}.Models.V{{apiVersion}}
                {

                    /// <summary>
                    /// Постраничный ответ API со списком элементов.
                    /// </summary>
                    /// <typeparam name="T">Тип элемента выборки.</typeparam>
                    /// <param name="Items">Элементы текущей страницы.</param>
                    /// <param name="Page">Номер текущей страницы (начиная с 1).</param>
                    /// <param name="ItemsOnPage">Размер страницы.</param>
                    /// <param name="TotalItems">Общее количество элементов.</param>
                    /// <param name="TotalPages">Общее количество страниц.</param>
                    public sealed record PagedResponse<T>(
                        IReadOnlyList<T> Items,
                        int Page,
                        int ItemsOnPage,
                        int TotalItems,
                        int TotalPages);

                }
                """;
        }


        private static string _renderEntityDtoFile(
            EntityModel entity,
            CodegenOptions options,
            int apiVersion)
        {
            var fields1 = _collectEntityFields(entity);
            var summary1 = _escapeXml(
                string.IsNullOrWhiteSpace(entity.Description)
                    ? $"DTO-модель сущности «{entity.Headers.Singular}»."
                    : entity.Description);

            return _renderDtoCore(
                options,
                apiVersion,
                $"{entity.FullName}Dto",
                summary1,
                fields1);
        }


        private static string _renderManyRefDtoFile(
            ManyRefModel manyRef,
            CodegenOptions options,
            int apiVersion)
        {
            var fields1 = _collectManyRefFields(manyRef);
            var singular1 = $"{manyRef.SourceEntity.Headers.Singular} — {manyRef.TargetEntity.Headers.Singular}";
            var summary1 = _escapeXml(
                string.IsNullOrWhiteSpace(manyRef.Description)
                    ? $"DTO-модель расширенной связи «{singular1}»."
                    : manyRef.Description);

            return _renderDtoCore(
                options,
                apiVersion,
                $"{manyRef.FullName}Dto",
                summary1,
                fields1);
        }


        private static List<(string Type, string Name, string Doc, bool NeedsEntitiesUsing)> _collectEntityFields(
            EntityModel entity)
        {
            List<(string Type, string Name, string Doc, bool NeedsEntitiesUsing)> list1 =
            [
                ("int", "Id", "Уникальный идентификатор записи.", false)
            ];

            if (entity.ParentEntity is not null)
                list1.Add(("int", "MasterPtr", $"Идентификатор родительской сущности «{entity.ParentEntity.Headers.Singular}».", false));

            if (entity.Type == EntityTypeEnum.Tree)
                list1.Add(("int?", "ParentPtr", "Идентификатор родительского узла дерева.", false));

            if (entity.Type == EntityTypeEnum.Ordered)
                list1.Add(("int", "Order", "Порядковый номер сортировки.", false));

            _appendVisibleProperties(list1, entity.Properties);

            foreach (var mr1 in entity.ManyRefs.Where(
                x => !x.IsApiExcluded
                && !x.TargetEntity.IsApiExcluded
                && !x.IsExtended
                && x.Properties.Count == 0))
            {
                list1.Add((
                    "int[]",
                    $"{mr1.TargetEntity.FullPluralName}Ids",
                    $"Идентификаторы связанных записей сущности «{mr1.TargetEntity.Headers.Singular}».",
                    false));
            }

            if (entity.UseInfo)
            {
                list1.Add(("DateTime", "DateCreate", "Дата и время создания записи.", false));
                list1.Add(("DateTime?", "DateUpdate", "Дата и время последнего обновления записи.", false));
            }

            return list1;
        }


        private static List<(string Type, string Name, string Doc, bool NeedsEntitiesUsing)> _collectManyRefFields(
            ManyRefModel manyRef)
        {
            var targetPtr1 = $"{manyRef.TargetEntity.FullName}Ptr";
            List<(string Type, string Name, string Doc, bool NeedsEntitiesUsing)> list1 =
            [
                ("int", "Id", "Уникальный идентификатор записи.", false),
                ("int", "MasterPtr", $"Идентификатор сущности «{manyRef.SourceEntity.Headers.Singular}».", false),
                ("int", targetPtr1, $"Идентификатор связанной сущности «{manyRef.TargetEntity.Headers.Singular}».", false)
            ];

            _appendVisibleProperties(list1, manyRef.Properties);

            if (manyRef.UseInfo)
            {
                list1.Add(("DateTime", "DateCreate", "Дата и время создания записи.", false));
                list1.Add(("DateTime?", "DateUpdate", "Дата и время последнего обновления записи.", false));
            }

            return list1;
        }


        private static void _appendVisibleProperties(
            List<(string Type, string Name, string Doc, bool NeedsEntitiesUsing)> list,
            IReadOnlyList<PropertyModel> properties)
        {
            foreach (var prop1 in properties)
            {
                if (prop1.IsApiExcluded)
                    continue;

                var doc1 = string.IsNullOrWhiteSpace(prop1.Description)
                    ? prop1.Title
                    : $"{prop1.Title}. {prop1.Description}";
                var needsUsing1 = prop1.Enum is not null;

                list.Add((prop1.CSharpType, prop1.ColumnName, doc1, needsUsing1));
            }
        }


        private static string _renderDtoCore(
            CodegenOptions options,
            int apiVersion,
            string dtoName,
            string summary,
            List<(string Type, string Name, string Doc, bool NeedsEntitiesUsing)> fields)
        {
            var usingEntities1 = fields.Any(x => x.NeedsEntitiesUsing)
                ? $"\r\nusing {options.CommonNamespace}.Entities;"
                : string.Empty;

            var paramDocsSb1 = new StringBuilder();
            var paramsSb1 = new StringBuilder();

            for (int i1 = 0; i1 != fields.Count; i1++)
            {
                var f1 = fields[i1];
                var escapedDoc1 = _escapeXml(f1.Doc);
                paramDocsSb1.Append($"\r\n    /// <param name=\"{f1.Name}\">{escapedDoc1}</param>");

                var comma1 = i1 < fields.Count - 1 ? "," : string.Empty;
                paramsSb1.Append($"\r\n        {f1.Type} {f1.Name}{comma1}");
            }

            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}{{usingEntities1}}

                namespace {{options.ApiWebAppNamespace}}.Models.V{{apiVersion}}
                {

                    /// <summary>
                    /// {{summary}}
                    /// </summary>{{paramDocsSb1}}
                    public sealed partial record {{dtoName}}({{paramsSb1}});

                }
                """;
        }


        private static string _escapeXml(
            string value)
            => SecurityElement.Escape(value) ?? value;

    }

}
