// rev 2026-12-29

using Ans.Net10.Codegen.Models;
using Ans.Net10.Codegen.Xml;
using System.Text;
using System.Text.RegularExpressions;

namespace Ans.Net10.Codegen.Generators
{

    /// <summary>
    /// Генератор CRUD-репозиториев сущностей и связей (<c>Repositories/Rep_*.cs</c>).
    /// </summary>
    public sealed partial class CommonRepositoriesGen
        : ICodeGenerator
    {

        [GeneratedRegex(@"\bx\.")]
        private static partial Regex rx_masterTitleExpr1();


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

            var reposDir1 = Path.Combine(options.CommonPath, "Repositories");

            foreach (var cat1 in schema.Catalogs)
            {
                foreach (var ent1 in cat1.AllEntities)
                {
                    var repoContent1 = _renderEntityRepoFile(ent1, options);
                    await SuppCodegen.WriteFileAsync(
                        Path.Combine(reposDir1, $"Rep_{ent1.FullPluralName}.cs"),
                        repoContent1,
                        options,
                        cancellationToken);

                    foreach (var mr1 in ent1.ManyRefs)
                    {
                        var mrRepoContent1 = _renderManyRefRepoFile(mr1, options);
                        await SuppCodegen.WriteFileAsync(
                            Path.Combine(reposDir1, $"Rep_{mr1.FullPluralName}.cs"),
                            mrRepoContent1,
                            options,
                            cancellationToken);
                    }
                }
            }
        }


        /* privates */


        private static string _renderEntityRepoFile(
            EntityModel entity,
            CodegenOptions options)
        {
            var isSlave1 = entity.ParentEntity is not null;
            var ifaceBody1 = string.Concat(
                _renderManyRefInterfaceMethods(entity),
                _renderRegistryInterfaceMethod(entity));
            var body1 = string.Concat(
                _renderGetNew(entity.FullName, entity.Properties, isSlave1),
                _renderGetItemWithManyRefs(entity),
                _renderGetItems(entity.FullName, entity.Properties, entity.Sorting, isSlave1),
                _renderManyRefMethods(entity),
                _renderRegistryMethods(entity),
                SuppCodegen.RenderExtentions(entity.Extentions, "Repository", "Body"));

            return _renderRepoFileCore(
                options,
                entity.FullPluralName,
                $"с сущностью «{entity.Headers.Singular}»",
                entity.FullName,
                isSlave1,
                ifaceBody1,
                body1);
        }


        private static string _renderManyRefRepoFile(
            ManyRefModel manyRef,
            CodegenOptions options)
        {
            var singular1 = $"{manyRef.SourceEntity.Headers.Singular} — {manyRef.TargetEntity.Headers.Singular}";
            var body1 = string.Concat(
                _renderGetNew(manyRef.FullName, manyRef.Properties, isSlave: true),
                _renderGetItems(manyRef.FullName, manyRef.Properties, manyRef.Sorting, isSlave: true),
                SuppCodegen.RenderExtentions(manyRef.Extentions, "Repository", "Body"));

            return _renderRepoFileCore(
                options,
                manyRef.FullPluralName,
                $"со связью «{singular1}»",
                manyRef.FullName,
                isSlave: true,
                ifaceBody: string.Empty,
                body1);
        }


        private static string _renderRepoFileCore(
            CodegenOptions options,
            string plural,
            string targetDescription,
            string entityFullName,
            bool isSlave,
            string ifaceBody,
            string body)
        {
            var baseIface1 = isSlave
                ? "ICrudSlaveRepository"
                : "ICrudMasterRepository";
            var baseProto1 = isSlave
                ? "_CrudSlaveRepository_Proto"
                : "_CrudMasterRepository_Proto";

            return $$"""
                {{SuppCodegen.GetCSharpHeader()}}

                using {{options.CommonNamespace}}.Entities;
                using Ans.Net10.Common;
                using Ans.Net10.Common.Crud;
                using Microsoft.EntityFrameworkCore;
                using System.Linq.Expressions;

                namespace {{options.CommonNamespace}}.Repositories
                {

                    /// <summary>
                    /// Интерфейс репозитория для работы {{targetDescription}}.
                    /// </summary>
                    public partial interface IRep_{{plural}}
                        : {{baseIface1}}<{{entityFullName}}>
                    {{{ifaceBody}}
                    }



                    /// <summary>
                    /// Репозиторий CRUD-операций для работы с {{targetDescription}}.
                    /// </summary>
                    public partial class Rep_{{plural}}(
                        DbContext db)
                        : {{baseProto1}}<{{entityFullName}}>(db),
                        IRep_{{plural}}
                    {{{body}}

                    }

                }
                """;
        }


        private static string _renderManyRefInterfaceMethods(
            EntityModel entity)
        {
            var simpleRefs1 = entity.ManyRefs
                .Where(x => !x.IsExtended && x.Properties.Count == 0)
                .ToList();
            if (simpleRefs1.Count <= 1)
                return string.Empty;

            var sb1 = new StringBuilder();
            for (int i1 = 1; i1 != simpleRefs1.Count; i1++)
            {
                var mr1 = simpleRefs1[i1];
                var targetPlural1 = mr1.TargetEntity.FullPluralName;
                var targetSingular1 = mr1.TargetEntity.Headers.Singular;
                sb1.Append($$"""

                        /// <summary>
                        /// Асинхронно добавляет связи с сущностью «{{targetSingular1}}».
                        /// </summary>
                        Task Add{{targetPlural1}}ManyrefsAsync(int masterPtr, IEnumerable<int> keys, CancellationToken cancellationToken = default);

                        /// <summary>
                        /// Асинхронно удаляет связи с сущностью «{{targetSingular1}}».
                        /// </summary>
                        Task Remove{{targetPlural1}}ManyrefsAsync(int masterPtr, IEnumerable<int> keys, CancellationToken cancellationToken = default);

                        /// <summary>
                        /// Асинхронно синхронизирует связи с сущностью «{{targetSingular1}}».
                        /// </summary>
                        Task Manyref{{targetPlural1}}UpdateAsync(int masterPtr, IEnumerable<int> oldKeys, IEnumerable<int> newKeys, CancellationToken cancellationToken = default);
                """);
            }
            return sb1.ToString();
        }


        private static string _renderRegistryInterfaceMethod(
            EntityModel entity)
        {
            if (entity.Type == EntityTypeEnum.Tree)
            {
                return $$"""

                        /// <summary>
                        /// Асинхронно формирует иерархический справочник узлов сущности «{{entity.Headers.Singular}}».
                        /// </summary>
                        Task<RegistryList> GetRegistryTreeAsync(int? excludeId = null, bool addNullItem = false, CancellationToken cancellationToken = default);
                """;
            }

            return $$"""

                    /// <summary>
                    /// Асинхронно формирует справочник элементов сущности «{{entity.Headers.Singular}}».
                    /// </summary>
                    Task<RegistryList> GetRegistryAsync(Expression<Func<{{entity.FullName}}, bool>>? filter = null, bool addNullItem = false, CancellationToken cancellationToken = default);
            """;
        }


        private static string _renderGetNew(
            string entityFullName,
            IReadOnlyList<PropertyModel> properties,
            bool isSlave)
        {
            var initProps1 = properties
                .Where(x => !string.IsNullOrWhiteSpace(x.FuncInitAdd))
                .ToList();

            var sig1 = isSlave
                ? $$"""
                public override {{entityFullName}} GetNew(
                            int masterPtr)
                """
                : $"public override {entityFullName} GetNew()";

            if (!isSlave && initProps1.Count == 0)
            {
                return $$"""


                            /// <inheritdoc />
                            {{sig1}}
                            {
                                return new {{entityFullName}}();
                            }
                    """;
            }

            var sb1 = new StringBuilder();
            if (isSlave)
                sb1.Append($$"""

                                    MasterPtr = masterPtr,
                    """);
            foreach (var prop1 in initProps1)
                sb1.Append($$"""

                                    {{prop1.ColumnName}} = {{prop1.FuncInitAdd}},
                    """);

            return $$"""


                        /// <inheritdoc />
                        {{sig1}}
                        {
                            return new {{entityFullName}}
                            {{{sb1}}
                            };
                        }
                """;
        }


        private static string _renderGetItems(
            string entityFullName,
            IReadOnlyList<PropertyModel> properties,
            IReadOnlyList<SortRule> sorting,
            bool isSlave)
        {
            var includes1 = properties
                .Where(x => x.Type == PropertyTypeEnum.Reference && x.RefIncluding && x.NavPropertyName is not null)
                .ToList();

            if (!isSlave && includes1.Count == 0 && sorting.Count == 0)
                return string.Empty;

            var sig1 = isSlave
                ? $$"""
                public override IQueryable<{{entityFullName}}> GetItemsAsQueryable(
                            int masterPtr,
                            Expression<Func<{{entityFullName}}, bool>>? filter)
                """
                : $$"""
                public override IQueryable<{{entityFullName}}> GetItemsAsQueryable(
                            Expression<Func<{{entityFullName}}, bool>>? filter)
                """;

            var baseCall1 = isSlave
                ? $"var query1 = base.GetItemsAsQueryable(masterPtr, filter);"
                : $"var query1 = base.GetItemsAsQueryable(filter);";

            var sb1 = new StringBuilder();
            foreach (var inc1 in includes1)
                sb1.Append($$"""

                            query1 = query1.Include(x => x.{{inc1.NavPropertyName}});
                """);

            _appendSortLines(sb1, entityFullName, sorting);

            return $$"""



                        /// <inheritdoc />
                        {{sig1}}
                        {
                            {{baseCall1}}{{sb1}}
                            return query1;
                        }
                """;
        }


        private static string _renderGetItemWithManyRefs(
            EntityModel entity)
        {
            var simpleRefs1 = entity.ManyRefs
                .Where(x => !x.IsExtended && x.Properties.Count == 0)
                .ToList();
            if (simpleRefs1.Count == 0)
                return string.Empty;

            var loadSb1 = new StringBuilder();
            foreach (var mr1 in simpleRefs1)
            {
                var targetPtr1 = $"{mr1.TargetEntity.FullName}Ptr";
                var propName1 = $"DataSM_{mr1.TargetEntity.FullPluralName}";
                loadSb1.Append($$"""

                            item1.{{propName1}} = await DbContext.Set<{{mr1.FullName}}>()
                                .Where(x => x.MasterPtr == id)
                                .Select(x => x.{{targetPtr1}})
                                .ToArrayAsync(cancellationToken);
                """);
            }

            return $$"""



                        /// <inheritdoc />
                        public override async Task<{{entity.FullName}}?> GetItemAsync(
                            int id,
                            CancellationToken cancellationToken = default)
                        {
                            var item1 = await base.GetItemAsync(id, cancellationToken);
                            if (item1 is null)
                                return null;{{loadSb1}}
                            return item1;
                        }
                """;
        }


        private static string _renderManyRefMethods(
            EntityModel entity)
        {
            var simpleRefs1 = entity.ManyRefs
                .Where(x => !x.IsExtended && x.Properties.Count == 0)
                .ToList();
            if (simpleRefs1.Count == 0)
                return string.Empty;

            var sb1 = new StringBuilder();
            sb1.Append(_renderManyRefPair(simpleRefs1[0], isOverride: true));

            for (int i1 = 1; i1 != simpleRefs1.Count; i1++)
                sb1.Append(_renderManyRefPair(simpleRefs1[i1], isOverride: false));

            return sb1.ToString();
        }


        private static string _renderManyRefPair(
            ManyRefModel manyRef,
            bool isOverride)
        {
            var targetName1 = manyRef.TargetEntity.FullName;
            var targetPlural1 = manyRef.TargetEntity.FullPluralName;
            var targetPtr1 = $"{targetName1}Ptr";
            var targetSingular1 = manyRef.TargetEntity.Headers.Singular;

            var addMethod1 = isOverride
                ? """

                        /// <inheritdoc />
                        public override async Task AddManyrefsAsync(
                """
                : $$"""

                        /// <summary>
                        /// Асинхронно добавляет связи с сущностью «{{targetSingular1}}».
                        /// </summary>
                        public virtual async Task Add{{targetPlural1}}ManyrefsAsync(
                """;

            var remMethod1 = isOverride
                ? """

                        /// <inheritdoc />
                        public override async Task RemoveManyrefsAsync(
                """
                : $$"""

                        /// <summary>
                        /// Асинхронно удаляет связи с сущностью «{{targetSingular1}}».
                        /// </summary>
                        public virtual async Task Remove{{targetPlural1}}ManyrefsAsync(
                """;

            var extraUpdate1 = isOverride
                ? string.Empty
                : $$"""


                        /// <summary>
                        /// Асинхронно синхронизирует связи с сущностью «{{targetSingular1}}».
                        /// </summary>
                        public virtual async Task Manyref{{targetPlural1}}UpdateAsync(
                            int masterPtr,
                            IEnumerable<int> oldKeys,
                            IEnumerable<int> newKeys,
                            CancellationToken cancellationToken = default)
                        {
                            ArgumentNullException.ThrowIfNull(oldKeys);
                            ArgumentNullException.ThrowIfNull(newKeys);
                            var comparer1 = new KeysComparer(oldKeys, newKeys);
                            if (comparer1.HasAdded)
                                await Add{{targetPlural1}}ManyrefsAsync(masterPtr, comparer1.Added, cancellationToken);
                            if (comparer1.HasDeleted)
                                await Remove{{targetPlural1}}ManyrefsAsync(masterPtr, comparer1.Deleted, cancellationToken);
                        }
                """;

            return $$"""


                {{addMethod1}}
                            int masterPtr,
                            IEnumerable<int> keys,
                            CancellationToken cancellationToken = default)
                        {
                            ArgumentNullException.ThrowIfNull(keys);
                            var items1 = keys.Select(key1 => new {{manyRef.FullName}} { MasterPtr = masterPtr, {{targetPtr1}} = key1 });
                            await DbContext.Set<{{manyRef.FullName}}>().AddRangeAsync(items1, cancellationToken);
                        }

                {{remMethod1}}
                            int masterPtr,
                            IEnumerable<int> keys,
                            CancellationToken cancellationToken = default)
                        {
                            ArgumentNullException.ThrowIfNull(keys);
                            var keySet1 = keys.ToHashSet();
                            if (keySet1.Count == 0)
                                return;
                            await DbContext.Set<{{manyRef.FullName}}>()
                                .Where(x => x.MasterPtr == masterPtr && keySet1.Contains(x.{{targetPtr1}}))
                                .ExecuteDeleteAsync(cancellationToken);
                        }{{extraUpdate1}}
                """;
        }


        private static string _renderRegistryMethods(
            EntityModel entity)
        {
            var titleExpr1 = _resolveTitleExpression(entity);
            var sortLines1 = _renderRegSortLines(entity);

            if (entity.Type == EntityTypeEnum.Tree)
                return _renderTreeRegistry(entity, titleExpr1, sortLines1);

            if (entity.ParentEntity is not null)
                return _renderSlaveGroupedRegistry(entity, titleExpr1, sortLines1);

            return _renderMasterRegistry(entity, titleExpr1, sortLines1);
        }


        private static string _resolveTitleExpression(
            EntityModel entity)
        {
            if (!string.IsNullOrWhiteSpace(entity.FuncTitle))
                return entity.FuncTitle;
            if (entity.Properties.Any(x => x.Name == "Title"))
                return "x.Title";
            if (entity.Properties.Any(x => x.Name == "Name"))
                return "x.Name";
            if (entity.Properties.Any(x => x.Name == "Code"))
                return "x.Code";
            return "x.Id.ToString()";
        }


        private static string _renderRegSortLines(
            EntityModel entity)
        {
            IReadOnlyList<SortRule> rules1 = entity.RegSorting.Count > 0
                ? entity.RegSorting
                : entity.Sorting;

            if (rules1.Count == 0)
            {
                var defaultProp1 = entity.Properties.FirstOrDefault(x => x.Name is "Title" or "Name");
                if (defaultProp1 is not null)
                    rules1 = [new SortRule(defaultProp1.Name, IsDescending: false)];
            }

            var sb1 = new StringBuilder();
            _appendSortLines(sb1, entity.FullName, rules1);
            return sb1.ToString();
        }


        private static string _renderMasterRegistry(
            EntityModel entity,
            string titleExpr,
            string sortLines)
        {
            return $$"""



                        /// <summary>
                        /// Асинхронно формирует справочник элементов сущности «{{entity.Headers.Singular}}».
                        /// </summary>
                        public virtual async Task<RegistryList> GetRegistryAsync(
                            Expression<Func<{{entity.FullName}}, bool>>? filter = null,
                            bool addNullItem = false,
                            CancellationToken cancellationToken = default)
                        {
                            var query1 = DbSet.AsNoTracking();
                            if (filter is not null)
                                query1 = query1.Where(filter);{{sortLines}}
                            var items1 = await query1
                                .Select(x => new { x.Id, {{_getTitleParam(titleExpr)}} })
                                .ToListAsync(cancellationToken);
                            var reg1 = new RegistryList();
                            if (addNullItem)
                                reg1.AddNullItem();
                            foreach (var item1 in items1)
                                reg1.Add(item1.Id.ToString(), item1.Title, 0, false);
                            return reg1;
                        }
                """;
        }


        private static string _renderSlaveGroupedRegistry(
            EntityModel entity,
            string titleExpr,
            string sortLines)
        {
            var masterTitleExpr1 = _resolveTitleExpression(entity.ParentEntity!);
            var navMasterTitle1 = rx_masterTitleExpr1().Replace(masterTitleExpr1, "x.Ref_Master.");

            return $$"""



                        /// <summary>
                        /// Асинхронно формирует сгруппированный по родителям справочник элементов сущности «{{entity.Headers.Singular}}».
                        /// </summary>
                        public virtual async Task<RegistryList> GetRegistryAsync(
                            Expression<Func<{{entity.FullName}}, bool>>? filter = null,
                            bool addNullItem = false,
                            CancellationToken cancellationToken = default)
                        {
                            var query1 = DbSet.AsNoTracking()
                                .Include(x => x.Ref_Master)
                                .AsQueryable();
                            if (filter is not null)
                                query1 = query1.Where(filter);{{sortLines}}
                            var items1 = await query1
                                .Select(x => new
                                {
                                    x.Id,
                                    {{_getTitleParam(titleExpr)}},
                                    x.MasterPtr,
                                    MasterTitle = x.Ref_Master != null ? {{navMasterTitle1}} : string.Empty
                                })
                                .ToListAsync(cancellationToken);
                            var reg1 = new RegistryList();
                            if (addNullItem)
                                reg1.AddNullItem();
                            foreach (var group1 in items1.GroupBy(x => new { x.MasterPtr, x.MasterTitle }))
                            {
                                reg1.AddLabel(group1.Key.MasterTitle);
                                foreach (var item1 in group1)
                                    reg1.Add(item1.Id.ToString(), item1.Title, 0, false);
                            }
                            return reg1;
                        }
                """;
        }


        private static string _renderTreeRegistry(
            EntityModel entity,
            string titleExpr,
            string sortLines)
        {
            return $$"""



                        /// <summary>
                        /// Асинхронно формирует иерархический справочник узлов сущности «{{entity.Headers.Singular}}».
                        /// </summary>
                        public virtual async Task<RegistryList> GetRegistryTreeAsync(
                            int? excludeId = null,
                            bool addNullItem = false,
                            CancellationToken cancellationToken = default)
                        {
                            IQueryable<{{entity.FullName}}> query1 = DbSet.AsNoTracking();{{sortLines}}
                            var all1 = await query1
                                .Select(x => new { x.Id, x.ParentPtr, {{_getTitleParam(titleExpr)}} })
                                .ToListAsync(cancellationToken);
                            var byParent1 = all1.ToLookup(x => x.ParentPtr);
                            var reg1 = new RegistryList();
                            if (addNullItem)
                                reg1.AddNullItem();
                            void appendBranch(int? parentPtr, int level)
                            {
                                foreach (var node1 in byParent1[parentPtr])
                                {
                                    if (excludeId.HasValue && node1.Id == excludeId.Value)
                                        continue;
                                    reg1.Add(node1.Id.ToString(), node1.Title, level, false);
                                    appendBranch(node1.Id, level + 1);
                                }
                            }
                            appendBranch(null, 0);
                            return reg1;
                        }
                """;
        }


        private static void _appendSortLines(
            StringBuilder sb,
            string entityFullName,
            IReadOnlyList<SortRule> rules)
        {
            var isFirst1 = true;
            foreach (var rule1 in rules)
            {
                if (isFirst1)
                {
                    var op1 = rule1.IsDescending ? "OrderByDescending" : "OrderBy";
                    sb.Append($$"""

                                query1 = query1.{{op1}}(x => x.{{rule1.PropertyName}});
                    """);
                    isFirst1 = false;
                }
                else
                {
                    var op1 = rule1.IsDescending ? "ThenByDescending" : "ThenBy";
                    sb.Append($$"""

                                query1 = ((IOrderedQueryable<{{entityFullName}}>)query1).{{op1}}(x => x.{{rule1.PropertyName}});
                    """);
                }
            }
        }


        private static string _getTitleParam(
            string titleExpr)
        {
            return titleExpr is "x.Title"
               ? titleExpr
               : $"Title = {titleExpr}";
        }

    }

}
