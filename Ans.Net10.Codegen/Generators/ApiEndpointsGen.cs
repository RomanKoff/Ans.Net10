// rev 2026-12-29

using Ans.Net10.Codegen.Models;
using Ans.Net10.Common;
using System.Text;

namespace Ans.Net10.Codegen.Generators
{

    /// <summary>
    /// Генератор конечных точек Minimal API с поддержкой OpenAPI/Scalar (<c>Endpoints/V{N}</c>).
    /// </summary>
    public sealed class ApiEndpointsGen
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

            if (!options.IsApiEnabled || !options.GenerateApiEndpoints)
                return;

            var apiVersion1 = options.ApiVersion ?? schema.ApiVersion;
            var endpointsDir1 = Path.Combine(options.ApiWebAppPath, "Endpoints", $"V{apiVersion1}");

            await SuppCodegen.WriteFileAsync(
                Path.Combine(endpointsDir1, "ApiEndpoints.cs"),
                _renderEndpointsFile(schema, options, apiVersion1),
                options,
                cancellationToken);
        }


        /* privates */


        private static string _renderEndpointsFile(
            SchemaModel schema,
            CodegenOptions options,
            int apiVersion)
        {
            var catalogsSb1 = new StringBuilder();

            foreach (var catalog1 in schema.Catalogs)
            {
                var apiEntities1 = catalog1.AllEntities
                    .Where(x => SuppCodegen.ShouldGenerateApi(x, options))
                    .ToList();
                if (apiEntities1.Count == 0)
                    continue;

                var catSlug1 = SuppLangEn.ToKebabCase(catalog1.Name);
                var catVar1 = $"cat_{catalog1.Name}";
                var routesSb1 = new StringBuilder();

                foreach (var entity1 in apiEntities1)
                {
                    routesSb1.Append(_renderEntityRoutes(entity1, catVar1, apiVersion));

                    foreach (var mr1 in entity1.ManyRefs.Where(
                        x => !x.IsApiExcluded
                        && !x.TargetEntity.IsApiExcluded
                        && x.IsExtended))
                        routesSb1.Append(_renderManyRefRoutes(mr1, catVar1, apiVersion));
                }

                catalogsSb1.Append($$"""

                            var {{catVar1}} = root1
                                .MapGroup("/{{catSlug1}}")
                                .WithTags("{{_escapeString(catalog1.Title)}} (V{{apiVersion}})");{{routesSb1}}
                """);
            }

            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}

                using Ans.Net10.Common;
                using {{options.ApiWebAppNamespace}}.Models.V{{apiVersion}};
                using {{options.ApiWebAppNamespace}}.Services.V{{apiVersion}};
                using Microsoft.AspNetCore.Http.HttpResults;
                using System.ComponentModel;

                namespace {{options.ApiWebAppNamespace}}.Endpoints.V{{apiVersion}}
                {

                    /// <summary>
                    /// Автоматически сгенерированные конечные точки Minimal API версии {{apiVersion}}.
                    /// </summary>
                    public static partial class ApiEndpoints
                    {

                        /// <summary>
                        /// Регистрирует группу маршрутов <c>/v{{apiVersion}}</c> с аутентификацией по API-ключу.
                        /// </summary>
                        /// <param name="endpoints">Построитель маршрутов приложения.</param>
                        /// <returns>Корневая группа маршрутов <see cref="RouteGroupBuilder"/>.</returns>
                        public static RouteGroupBuilder MapApiV{{apiVersion}}(
                            this IEndpointRouteBuilder endpoints)
                        {
                            var root1 = endpoints
                                .MapGroup("/v{{apiVersion}}")
                                .RequireAuthorization();
                {{catalogsSb1}}

                            root1.MapPost("/cache/clear", Ok (
                                ApiDataService service) =>
                            {
                                service.ClearCache();
                                return TypedResults.Ok();
                            })
                                .WithTags("System (V{{apiVersion}})")
                                .WithName("ClearApiV{{apiVersion}}Cache")
                                .WithSummary("Принудительно сбрасывает гибридный кэш данных API V{{apiVersion}}.");

                            return root1;
                        }

                    }

                }
                """;
        }


        private static string _renderEntityRoutes(
            EntityModel entity,
            string groupVar,
            int apiVersion)
        {
            var routeSlug1 = SuppLangEn.ToKebabCase(entity.FullPluralName);
            var isSlave1 = entity.ParentEntity is not null;

            var listEndpoint1 = isSlave1
                ? $$"""

                            {{groupVar}}.MapGet("/{{routeSlug1}}", async Task<Ok<PagedResponse<{{entity.FullName}}Dto>>> (
                                ApiDataService service,
                                [Description("Идентификатор родительской записи ({{_escapeString(entity.ParentEntity!.Headers.Singular)}}).")] int? masterPtr,
                                [Description("Номер страницы (начиная с 1).")] int page = 1,
                                [Description("Количество элементов на странице.")] int itemsOnPage = 0,
                                CancellationToken ct = default) =>
                            {
                                var result1 = await service.Get{{entity.FullPluralName}}Async(masterPtr, page, itemsOnPage, ct);
                                return TypedResults.Ok(result1);
                            })
                                .WithName("GetV{{apiVersion}}_{{entity.FullPluralName}}")
                                .WithSummary("Возвращает постраничный список сущности «{{_escapeString(entity.Headers.Singular)}}».");
                """
                : $$"""

                            {{groupVar}}.MapGet("/{{routeSlug1}}", async Task<Ok<PagedResponse<{{entity.FullName}}Dto>>> (
                                ApiDataService service,
                                [Description("Номер страницы (начиная с 1).")] int page = 1,
                                [Description("Количество элементов на странице.")] int itemsOnPage = 0,
                                CancellationToken ct = default) =>
                            {
                                var result1 = await service.Get{{entity.FullPluralName}}Async(page, itemsOnPage, ct);
                                return TypedResults.Ok(result1);
                            })
                                .WithName("GetV{{apiVersion}}_{{entity.FullPluralName}}")
                                .WithSummary("Возвращает постраничный список сущности «{{_escapeString(entity.Headers.Singular)}}».");
                """;

            return $$"""

                            {{groupVar}}.MapGet("/{{routeSlug1}}/registry", async Task<Ok<RegistryList>> (
                                ApiDataService service,
                                CancellationToken ct) =>
                            {
                                var result1 = await service.Get{{entity.FullPluralName}}RegistryAsync(ct);
                                return TypedResults.Ok(result1);
                            })
                                .WithName("GetV{{apiVersion}}_{{entity.FullPluralName}}Registry")
                                .WithSummary("Возвращает справочник элементов сущности «{{_escapeString(entity.Headers.Singular)}}».");
                {{listEndpoint1}}

                            {{groupVar}}.MapGet("/{{routeSlug1}}/{id:int}", async Task<Results<Ok<{{entity.FullName}}Dto>, NotFound>> (
                                ApiDataService service,
                                [Description("Уникальный идентификатор записи.")] int id,
                                CancellationToken ct) =>
                            {
                                var item1 = await service.Get{{entity.FullName}}ByIdAsync(id, ct);
                                return item1 is null ? TypedResults.NotFound() : TypedResults.Ok(item1);
                            })
                                .WithName("GetV{{apiVersion}}_{{entity.FullName}}ById")
                                .WithSummary("Возвращает карточку сущности «{{_escapeString(entity.Headers.Singular)}}» по идентификатору.");
                """;
        }


        private static string _renderManyRefRoutes(
            ManyRefModel manyRef,
            string groupVar,
            int apiVersion)
        {
            var routeSlug1 = SuppLangEn.ToKebabCase(manyRef.FullPluralName);
            var title1 = $"{manyRef.SourceEntity.Headers.Singular} — {manyRef.TargetEntity.Headers.Singular}";

            return $$"""

                            {{groupVar}}.MapGet("/{{routeSlug1}}", async Task<Ok<PagedResponse<{{manyRef.FullName}}Dto>>> (
                                ApiDataService service,
                                [Description("Идентификатор родительской записи ({{_escapeString(manyRef.SourceEntity.Headers.Singular)}}).")] int? masterPtr,
                                [Description("Номер страницы (начиная с 1).")] int page = 1,
                                [Description("Количество элементов на странице.")] int itemsOnPage = 0,
                                CancellationToken ct = default) =>
                            {
                                var result1 = await service.Get{{manyRef.FullPluralName}}Async(masterPtr, page, itemsOnPage, ct);
                                return TypedResults.Ok(result1);
                            })
                                .WithName("GetV{{apiVersion}}_{{manyRef.FullPluralName}}")
                                .WithSummary("Возвращает постраничный список связей «{{_escapeString(title1)}}».");

                            {{groupVar}}.MapGet("/{{routeSlug1}}/{id:int}", async Task<Results<Ok<{{manyRef.FullName}}Dto>, NotFound>> (
                                ApiDataService service,
                                [Description("Уникальный идентификатор записи.")] int id,
                                CancellationToken ct) =>
                            {
                                var item1 = await service.Get{{manyRef.FullName}}ByIdAsync(id, ct);
                                return item1 is null ? TypedResults.NotFound() : TypedResults.Ok(item1);
                            })
                                .WithName("GetV{{apiVersion}}_{{manyRef.FullName}}ById")
                                .WithSummary("Возвращает запись связи «{{_escapeString(title1)}}» по идентификатору.");
                """;
        }


        private static string _escapeString(
            string value)
            => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    }

}
