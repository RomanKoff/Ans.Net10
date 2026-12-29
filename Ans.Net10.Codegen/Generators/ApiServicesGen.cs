// rev 2026-12-29

using Ans.Net10.Codegen.Models;
using Ans.Net10.Codegen.Xml;
using System.Text;

namespace Ans.Net10.Codegen.Generators
{

    /// <summary>
    /// Генератор кэшируемого сервисного слоя чтения и маппинга для Web API (<c>Services/V{N}</c>).
    /// </summary>
    public sealed class ApiServicesGen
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

            if (!options.IsApiEnabled || !options.GenerateApiServices)
                return;

            var apiVersion1 = options.ApiVersion ?? schema.ApiVersion;
            var servicesDir1 = Path.Combine(options.ApiWebAppPath, "Services", $"V{apiVersion1}");

            await SuppCodegen.WriteFileAsync(
                Path.Combine(servicesDir1, "ApiDataService.cs"),
                _renderServiceFile(schema, options, apiVersion1),
                options,
                cancellationToken);
        }


        /* privates */


        private static string _renderServiceFile(
            SchemaModel schema,
            CodegenOptions options,
            int apiVersion)
        {
            var methodsSb1 = new StringBuilder();
            var projectionsSb1 = new StringBuilder();

            foreach (var catalog1 in schema.Catalogs)
            {
                foreach (var entity1 in catalog1.AllEntities)
                {
                    if (!SuppCodegen.ShouldGenerateApi(entity1, options))
                        continue;

                    methodsSb1.Append(_renderEntityMethods(entity1, apiVersion));
                    projectionsSb1.Append(_renderEntityProjection(entity1));

                    foreach (var mr1 in entity1.ManyRefs.Where(
                        x => !x.IsApiExcluded
                        && !x.TargetEntity.IsApiExcluded
                        && x.IsExtended))
                    {
                        methodsSb1.Append(_renderManyRefMethods(mr1, apiVersion));
                        projectionsSb1.Append(_renderManyRefProjection(mr1));
                    }
                }
            }

            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}

                using Ans.Net10.Common;
                using {{options.CommonNamespace}};
                using {{options.CommonNamespace}}.Entities;
                using {{options.ApiWebAppNamespace}}.Models.V{{apiVersion}};
                using Microsoft.EntityFrameworkCore;
                using System.Linq.Expressions;

                namespace {{options.ApiWebAppNamespace}}.Services.V{{apiVersion}}
                {

                    /// <summary>
                    /// Автоматически сгенерированный сервис кэшируемой выборки данных для Web API версии {{apiVersion}}.
                    /// </summary>
                    /// <param name="db">Контекст базы данных EF Core.</param>
                    /// <param name="hub">Единый хаб репозиториев.</param>
                    /// <param name="cache">Помощник гибридного кэша.</param>
                    /// <param name="logger">Логгер сервиса.</param>
                    public sealed partial class ApiDataService(
                        {{options.DbContextName}} db,
                        DbHub hub,
                        HybridCacheHelper cache,
                        ILogger<ApiDataService> logger)
                    {

                        private static int _cacheGeneration = 1;


                        /* methods */


                        /// <summary>
                        /// Мгновенно инвалидирует все закэшированные выборки и справочники API путем смены поколения кэша.
                        /// </summary>
                        public void ClearCache()
                        {
                            var newGen1 = Interlocked.Increment(ref _cacheGeneration);
                            _log.ApiCacheCleared(logger, newGen1);
                        }


                        /* functions */{{methodsSb1}}


                        /* projections */{{projectionsSb1}}


                        /* logs */


                        private static partial class _log
                        {
                            [LoggerMessage(
                                Level = LogLevel.Information,
                                Message = "API V{{apiVersion}} cache invalidated. New generation: {Generation}.")]
                            public static partial void ApiCacheCleared(
                                ILogger logger, int generation);
                        }

                    }

                }
                """;
        }


        private static string _renderEntityMethods(
            EntityModel entity,
            int apiVersion)
        {
            var isSlave1 = entity.ParentEntity is not null;
            var defaultPageSize1 = entity.ItemsOnPage > 0 ? entity.ItemsOnPage : 50;
            var orderExpr1 = _buildOrderByChain(entity.Sorting);

            var regCall1 = entity.Type == EntityTypeEnum.Tree
                ? $"hub.Rep_{entity.FullPluralName}.GetRegistryTreeAsync(cancellationToken: ct)"
                : $"hub.Rep_{entity.FullPluralName}.GetRegistryAsync(cancellationToken: ct)";

            var listParams1 = isSlave1
                ? """
                            int? masterPtr = null,
                            int page = 1,
                            int itemsOnPage = 0,
                            CancellationToken cancellationToken = default)
                """
                : """
                            int page = 1,
                            int itemsOnPage = 0,
                            CancellationToken cancellationToken = default)
                """;

            var cacheKeyList1 = isSlave1
                ? $"$\"api:v{apiVersion}:g{{gen1}}:{entity.FullPluralName}:list:m={{masterPtr1}}:p={{page1}}:s={{size1}}\""
                : $"$\"api:v{apiVersion}:g{{gen1}}:{entity.FullPluralName}:list:p={{page1}}:s={{size1}}\"";

            var masterFilter1 = isSlave1
                ? """

                                    var masterPtr1 = masterPtr is > 0 ? masterPtr : null;
                """
                : string.Empty;

            var whereSlave1 = isSlave1
                ? """

                                        if (masterPtr1.HasValue)
                                            query1 = query1.Where(x => x.MasterPtr == masterPtr1.Value);
                """
                : string.Empty;

            return $$"""


                        /// <summary>
                        /// Асинхронно возвращает справочник элементов сущности «{{entity.Headers.Singular}}».
                        /// </summary>
                        public ValueTask<RegistryList> Get{{entity.FullPluralName}}RegistryAsync(
                            CancellationToken cancellationToken = default)
                        {
                            var gen1 = Volatile.Read(ref _cacheGeneration);
                            var key1 = $"api:v{{apiVersion}}:g{gen1}:{{entity.FullPluralName}}:reg";
                            return cache.GetAsync(
                                key1,
                                async ct => await {{regCall1}},
                                SuppCache.HYBRID_CACHE_10MIN,
                                cancellationToken);
                        }


                        /// <summary>
                        /// Асинхронно возвращает постраничный список сущности «{{entity.Headers.Singular}}».
                        /// </summary>
                        public ValueTask<PagedResponse<{{entity.FullName}}Dto>> Get{{entity.FullPluralName}}Async(
                {{listParams1}}
                        {
                            var page1 = page < 1 ? 1 : page;
                            var size1 = itemsOnPage is > 0 and <= 1000 ? itemsOnPage : {{defaultPageSize1}};{{masterFilter1}}
                            var gen1 = Volatile.Read(ref _cacheGeneration);
                            var key1 = {{cacheKeyList1}};

                            return cache.GetAsync(
                                key1,
                                async ct =>
                                {
                                    IQueryable<{{entity.FullName}}> query1 = db.{{entity.FullPluralName}}.AsNoTracking();{{whereSlave1}}
                                    var total1 = await query1.CountAsync(ct);
                                    var totalPages1 = total1 == 0 ? 0 : (int)Math.Ceiling(total1 / (double)size1);
                                    var items1 = await query1{{orderExpr1}}
                                        .Skip((page1 - 1) * size1)
                                        .Take(size1)
                                        .Select(_proj_{{entity.FullName}})
                                        .ToListAsync(ct);
                                    return new PagedResponse<{{entity.FullName}}Dto>(items1, page1, size1, total1, totalPages1);
                                },
                                SuppCache.HYBRID_CACHE_5MIN,
                                cancellationToken);
                        }


                        /// <summary>
                        /// Асинхронно возвращает карточку сущности «{{entity.Headers.Singular}}» по идентификатору.
                        /// </summary>
                        public ValueTask<{{entity.FullName}}Dto?> Get{{entity.FullName}}ByIdAsync(
                            int id,
                            CancellationToken cancellationToken = default)
                        {
                            var gen1 = Volatile.Read(ref _cacheGeneration);
                            var key1 = $"api:v{{apiVersion}}:g{gen1}:{{entity.FullPluralName}}:id={id}";

                            return cache.GetAsync(
                                key1,
                                async ct => await db.{{entity.FullPluralName}}
                                    .AsNoTracking()
                                    .Where(x => x.Id == id)
                                    .Select(_proj_{{entity.FullName}})
                                    .FirstOrDefaultAsync(ct),
                                SuppCache.HYBRID_CACHE_5MIN,
                                cancellationToken);
                        }
                """;
        }


        private static string _renderManyRefMethods(
            ManyRefModel manyRef,
            int apiVersion)
        {
            var defaultPageSize1 = manyRef.ItemsOnPage > 0 ? manyRef.ItemsOnPage : 50;
            var orderExpr1 = _buildOrderByChain(manyRef.Sorting);

            return $$"""


                        /// <summary>
                        /// Асинхронно возвращает постраничный список связей «{{manyRef.SourceEntity.Headers.Singular}} — {{manyRef.TargetEntity.Headers.Singular}}».
                        /// </summary>
                        public ValueTask<PagedResponse<{{manyRef.FullName}}Dto>> Get{{manyRef.FullPluralName}}Async(
                            int? masterPtr = null,
                            int page = 1,
                            int itemsOnPage = 0,
                            CancellationToken cancellationToken = default)
                        {
                            var page1 = page < 1 ? 1 : page;
                            var size1 = itemsOnPage is > 0 and <= 1000 ? itemsOnPage : {{defaultPageSize1}};
                            var masterPtr1 = masterPtr is > 0 ? masterPtr : null;
                            var gen1 = Volatile.Read(ref _cacheGeneration);
                            var key1 = $"api:v{{apiVersion}}:g{gen1}:{{manyRef.FullPluralName}}:list:m={masterPtr1}:p={page1}:s={size1}";

                            return cache.GetAsync(
                                key1,
                                async ct =>
                                {
                                    IQueryable<{{manyRef.FullName}}> query1 = db.{{manyRef.FullPluralName}}.AsNoTracking();
                                    if (masterPtr1.HasValue)
                                        query1 = query1.Where(x => x.MasterPtr == masterPtr1.Value);
                                    var total1 = await query1.CountAsync(ct);
                                    var totalPages1 = total1 == 0 ? 0 : (int)Math.Ceiling(total1 / (double)size1);
                                    var items1 = await query1{{orderExpr1}}
                                        .Skip((page1 - 1) * size1)
                                        .Take(size1)
                                        .Select(_proj_{{manyRef.FullName}})
                                        .ToListAsync(ct);
                                    return new PagedResponse<{{manyRef.FullName}}Dto>(items1, page1, size1, total1, totalPages1);
                                },
                                SuppCache.HYBRID_CACHE_5MIN,
                                cancellationToken);
                        }


                        /// <summary>
                        /// Асинхронно возвращает запись связи «{{manyRef.SourceEntity.Headers.Singular}} — {{manyRef.TargetEntity.Headers.Singular}}» по идентификатору.
                        /// </summary>
                        public ValueTask<{{manyRef.FullName}}Dto?> Get{{manyRef.FullName}}ByIdAsync(
                            int id,
                            CancellationToken cancellationToken = default)
                        {
                            var gen1 = Volatile.Read(ref _cacheGeneration);
                            var key1 = $"api:v{{apiVersion}}:g{gen1}:{{manyRef.FullPluralName}}:id={id}";

                            return cache.GetAsync(
                                key1,
                                async ct => await db.{{manyRef.FullPluralName}}
                                    .AsNoTracking()
                                    .Where(x => x.Id == id)
                                    .Select(_proj_{{manyRef.FullName}})
                                    .FirstOrDefaultAsync(ct),
                                SuppCache.HYBRID_CACHE_5MIN,
                                cancellationToken);
                        }
                """;
        }


        private static string _renderEntityProjection(
            EntityModel entity)
        {
            List<string> args1 = ["x.Id"];

            if (entity.ParentEntity is not null)
                args1.Add("x.MasterPtr");

            if (entity.Type == EntityTypeEnum.Tree)
                args1.Add("x.ParentPtr");

            if (entity.Type == EntityTypeEnum.Ordered)
                args1.Add("x.Order");

            foreach (var prop1 in entity.Properties)
            {
                if (prop1.IsApiExcluded)
                    continue;
                args1.Add($"x.{prop1.ColumnName}");
            }

            foreach (var mr1 in entity.ManyRefs.Where(
                x => !x.IsApiExcluded
                && !x.TargetEntity.IsApiExcluded
                && !x.IsExtended
                && x.Properties.Count == 0))
            {
                var targetPtr1 = $"{mr1.TargetEntity.FullName}Ptr";
                args1.Add($"x.List_{mr1.FullPluralName}.Select(r => r.{targetPtr1}).ToArray()");
            }

            if (entity.UseInfo)
            {
                args1.Add("x.DateCreate");
                args1.Add("x.DateUpdate");
            }

            var joinedArgs1 = string.Join(",\r\n                ", args1);

            return $$"""


                        private static readonly Expression<Func<{{entity.FullName}}, {{entity.FullName}}Dto>> _proj_{{entity.FullName}}
                            = x => new {{entity.FullName}}Dto(
                                {{joinedArgs1}});
                """;
        }


        private static string _renderManyRefProjection(
            ManyRefModel manyRef)
        {
            var targetPtr1 = $"{manyRef.TargetEntity.FullName}Ptr";
            List<string> args1 = ["x.Id", "x.MasterPtr", $"x.{targetPtr1}"];

            foreach (var prop1 in manyRef.Properties)
            {
                if (prop1.IsApiExcluded)
                    continue;
                args1.Add($"x.{prop1.ColumnName}");
            }

            if (manyRef.UseInfo)
            {
                args1.Add("x.DateCreate");
                args1.Add("x.DateUpdate");
            }

            var joinedArgs1 = string.Join(",\r\n                ", args1);

            return $$"""


                        private static readonly Expression<Func<{{manyRef.FullName}}, {{manyRef.FullName}}Dto>> _proj_{{manyRef.FullName}}
                            = x => new {{manyRef.FullName}}Dto(
                                {{joinedArgs1}});
                """;
        }


        private static string _buildOrderByChain(
            IReadOnlyList<SortRule> sorting)
        {
            if (sorting.Count == 0)
                return "\r\n                        .OrderBy(x => x.Id)";

            var sb1 = new StringBuilder();
            for (int i1 = 0; i1 != sorting.Count; i1++)
            {
                var rule1 = sorting[i1];
                var method1 = i1 == 0
                    ? (rule1.IsDescending ? "OrderByDescending" : "OrderBy")
                    : (rule1.IsDescending ? "ThenByDescending" : "ThenBy");
                sb1.Append($"\r\n                        .{method1}(x => x.{rule1.PropertyName})");
            }
            return sb1.ToString();
        }

    }

}
