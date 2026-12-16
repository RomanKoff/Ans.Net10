// rev 2026-12-10

using Ans.Net10.Codegen.Models;

namespace Ans.Net10.Codegen
{

    /// <summary>
	/// Вспомогательный класс для диагностического вывода семантической модели схемы в консоль.
	/// </summary>
	public static class SchemaDumpHelper
    {

        /* methods */


        /// <summary>
        /// Выводит структурированную сводку по каталогам, сущностям, свойствам и связям в стандартный поток вывода.
        /// </summary>
        /// <param name="schema">Построенная семантическая модель схемы данных.</param>
        public static void PrintSummary(
            SchemaModel schema)
        {
            ArgumentNullException.ThrowIfNull(schema);

            Console.WriteLine($"=== SCHEMA SUMMARY: {schema.Catalogs.Count} catalogs, {schema.EntitiesByFullName.Count} entities, {schema.Enums.Count} global enums ===");

            foreach (var cat1 in schema.Catalogs)
            {
                Console.WriteLine();
                Console.WriteLine($"[Catalog] {cat1.Name} ({cat1.Title}) — {cat1.AllEntities.Count} entities");
                foreach (var ent1 in cat1.RootEntities)
                    _printEntity(ent1, indent: 1);
            }
        }


        /* privates */


        private static void _printEntity(
            EntityModel entity,
            int indent)
        {
            var pad1 = new string(' ', indent * 2);
            var parentInfo1 = entity.ParentEntity is not null
                ? $" | Parent: {entity.ParentEntity.FullName} ({entity.ParentPtrName} / {entity.ParentRefName})"
                : string.Empty;
            var sortInfo1 = entity.Sorting.Count > 0
                ? $" | Sort: {string.Join(", ", entity.Sorting.Select(x => $"{(x.IsDescending ? "-" : "")}{x.PropertyName}"))}"
                : string.Empty;

            Console.WriteLine($"{pad1}[Entity] {entity.FullName} (Plural: {entity.FullPluralName}, Type: {entity.Type}){parentInfo1}{sortInfo1}");
            Console.WriteLine($"{pad1}  Headers: {entity.Headers.Singular} / {entity.Headers.Plural} / {entity.Headers.Genitive} | FuncTitle: {entity.FuncTitle}");

            foreach (var prop1 in entity.Properties)
            {
                var extra1 = prop1.TargetEntity is not null
                    ? $" -> Ref({prop1.TargetEntity.FullName}: {prop1.ColumnName} / {prop1.NavPropertyName})"
                    : prop1.Enum is not null
                        ? $" -> Enum({prop1.Enum.CSharpTypeName}: {prop1.Enum.Items.Count} items)"
                        : string.Empty;
                var slave1 = prop1.ShowSlaves is not null
                    ? $" [ShowSlaves: {prop1.ShowSlaves.SlaveEntityName}.{prop1.ShowSlaves.SlavePropertyName}]"
                    : string.Empty;

                Console.WriteLine($"{pad1}    - {prop1.Name}: {prop1.CSharpType} ({prop1.Type}, {prop1.Mode}){extra1}{slave1}");
            }

            foreach (var mr1 in entity.ManyRefs)
                Console.WriteLine($"{pad1}    * [ManyRef] {mr1.FullName} -> {mr1.TargetEntity.FullName} (Ext: {mr1.IsExtended})");

            foreach (var child1 in entity.ChildEntities)
                _printEntity(child1, indent + 1);
        }

    }

}
