// rev 2026-12-27

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class CollectionsTests
    {

        [Fact]
        public void CollectionsComparer_DetectsAddedDeletedAndChangedItems()
        {
            var current1 = new TestItem[]
            {
                new(1, "Alpha"),
                new(2, "Beta"),
                new(3, "Gamma")
            };
            var newest1 = new TestItem[]
            {
                new(2, "Beta_Updated"),
                new(3, "Gamma"),
                new(4, "Delta")
            };
            var comparer1 = new CollectionsComparer<TestItem, TestItem, int>(
                current1,
                newest1,
                x => x.Id,
                x => x.Id,
                (oldItem, newItem) => oldItem.Name != newItem.Name);

            Assert.True(comparer1.HasAdded);
            Assert.Equal(4, Assert.Single(comparer1.Added).Id);

            Assert.True(comparer1.HasDeleted);
            Assert.Equal(1, Assert.Single(comparer1.Deleted).Id);

            Assert.True(comparer1.HasChanged);
            var (currentItem1, newestItem1) = Assert.Single(comparer1.Changed);
            Assert.Equal("Beta", currentItem1.Name);
            Assert.Equal("Beta_Updated", newestItem1.Name);
        }


        [Fact]
        public void KeysComparer_ComputesAddedAndDeletedKeys()
        {
            var comparer1 = new KeysComparer("1,2,3", "3,4,5");

            Assert.Equal([4, 5], comparer1.Added);
            Assert.Equal([1, 2], comparer1.Deleted);
            Assert.Equal("4,5", comparer1.AddedString);
            Assert.Equal("1,2", comparer1.DeletedString);
        }


        [Fact]
        public void KeysComparer_DeduplicatesWhenOneSideIsNull()
        {
            var comparer1 = new KeysComparer(null, [1, 2, 2, 3]);
            Assert.Equal([1, 2, 3], comparer1.Added);
            Assert.Empty(comparer1.Deleted);
        }


        [Fact]
        public void OrderBuilder_TrimsSpacesAndIgnoresEmptySegments()
        {
            var builder1 = new OrderBuilder("Name, -Age, ; -");

            Assert.Equal(2, builder1.Items.Length);
            Assert.Equal("Name", builder1.Items[0].Column);
            Assert.False(builder1.Items[0].IsDescending);
            Assert.Equal("Age", builder1.Items[1].Column);
            Assert.True(builder1.Items[1].IsDescending);
            Assert.Equal("Name,-Age", builder1.ToString());
        }


        [Fact]
        public void SuppGrid_GetItemsFromString_ParsesRowsAndSkipsComments()
        {
            const string gridData1 = """
                // Заголовок комментария
                -- Еще один комментарий
                10 | Первый элемент | 12.5 | true
                == Разделитель
                20 | Второй элемент | 0 | false
                """;

            var rows1 = SuppGrid.GetItemsFromString(
                gridData1,
                row => (row.GetInt(0), row.GetText(1), row.GetReal(2), row.GetBool(3)))
                .ToList();

            Assert.Equal(2, rows1.Count);
            Assert.Equal((10, "Первый элемент", 12.5, true), rows1[0]);
            Assert.Equal((20, "Второй элемент", 0.0, false), rows1[1]);
        }


        [Fact]
        public void RegistryList_RoundTripSerialization_PreservesEscapedDelimiters()
        {
            var list1 = new RegistryList();
            list1.Add("k1", "Значение; с разделителем = и меткой", level: 1, isLabel: false);
            list1.Add("k2", "Обычное значение", level: 0, isLabel: false);

            var serialized1 = list1.ToString();
            var restored1 = new RegistryList(serialized1);

            Assert.Equal("Значение; с разделителем = и меткой", restored1.GetValue("k1"));
            Assert.Equal(1, restored1.GetLevel("k1"));
            Assert.Equal("Обычное значение", restored1.GetValue("k2"));
        }


        [Fact]
        public void ParamsBuilder_InvariantCultureAndIsolation_ShouldFormatCorrectly()
        {
            var builder1 = new ParamsBuilder();
            builder1.Parameters.Append("rate", 12.5);
            builder1.Parameters.Append("zero", 0);
            builder1.Parameters.Append("date", new DateOnly(2026, 12, 27));

            var tempUrl1 = builder1.GetString("page", 2);
            var tempZeroUrl1 = builder1.GetString("page", 0);

            Assert.Equal("?rate=12.5&date=2026-12-27&page=2", tempUrl1);
            Assert.Equal("?rate=12.5&date=2026-12-27", tempZeroUrl1);
            Assert.Equal("?rate=12.5&date=2026-12-27", builder1.ToString());
        }


        [Fact]
        public void ExtsLinq_OrAnd_ReplacesParameterForEfCoreCompatibility()
        {
            System.Linq.Expressions.Expression<Func<TestItem, bool>> p1 = x => x.Id > 1;
            System.Linq.Expressions.Expression<Func<TestItem, bool>> p2 = y => y.Name.StartsWith('B');

            var combined1 = p1.And(p2);
            var compiled1 = combined1.Compile();

            Assert.True(compiled1(new TestItem(2, "Beta")));
            Assert.False(compiled1(new TestItem(1, "Beta")));
            Assert.Single(combined1.Parameters);
        }


        [Fact]
        public void ExtsLinq_ApplyOrderAndTryApplyOrder_RespectsAllowedColumns()
        {
            var items1 = new TestItem[]
            {
                new(2, "Beta"),
                new(1, "Alpha")
            }.AsQueryable();

            var order1 = new OrderBuilder("Unknown, Id");
            var sorted1 = items1.ApplyOrder(order1, ["Id"]).ToList();
            Assert.Equal([1, 2], sorted1.Select(x => x.Id));

            bool strictOk1 = items1.TryApplyOrder(order1, ["Id"], out _);
            Assert.False(strictOk1);
        }


        [Fact]
        public void ExtsCollections_GetDiffListAndArrayHelpers_WorkCorrectly()
        {
            var current1 = new TestItem[] { new(1, "A"), new(2, "B") };
            var newest1 = new TestItem[] { new(2, "B2"), new(3, "C") };

            var (added1, removed1, updated1) = current1.GetDiffList(newest1, x => x.Id);
            Assert.Equal(3, Assert.Single(added1).Id);
            Assert.Equal(1, Assert.Single(removed1).Id);
            Assert.Equal("B2", Assert.Single(updated1).Name);

            int[] empty1 = [];
            Assert.Same(empty1, empty1.GetArrayRemove(5));
        }


        /* private classes */


        private sealed record TestItem(
            int Id,
            string Name);

    }

}
