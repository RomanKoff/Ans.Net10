// rev 2026-12-22

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class DataAndCollectionsTests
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
        public void TreeEntityHelper_BuildsHierarchyAndCalculatesLevels()
        {
            var items1 = new TestTreeEntity[]
            {
                new(1, null, 1, "Root"),
                new(2, 1, 1, "Child"),
                new(3, 2, 1, "GrandChild")
            };

            var helper1 = new TreeEntityHelper<TestTreeEntity>(
                items1,
                currentId: null,
                x => x.OrderBy(i => i.Order));

            var root1 = Assert.Single(helper1.TopItems);
            Assert.Equal(0, root1.Level);
            Assert.Equal(3, helper1.AllItems.Count());
            Assert.Equal(2, helper1.AllItems.Last().Level);
        }


        [Fact]
        public void TreeItemBase_AppendChild_PreventsCyclicReferences()
        {
            var root1 = new TestTreeNode("Root");
            var child1 = new TestTreeNode("Child");
            root1.AppendChild(child1);

            Assert.Throws<ArgumentException>(() => root1.AppendChild(root1));
            Assert.Throws<InvalidOperationException>(() => child1.AppendChild(root1));
        }


        [Fact]
        public void PaginationHelper_CalculatesBoundsAndClampsOutOfRangePages()
        {
            var pager1 = new PaginationHelper(
                itemsOnPage: 10,
                totalItems: 95,
                currentPage: 50,
                offset: 2);

            Assert.Equal(10, pager1.TotalPages);
            Assert.Equal(10, pager1.CurrentPage);
            Assert.True(pager1.NotValidIndex);
            Assert.True(pager1.ActiveLastPage);
            Assert.Equal(90, pager1.SkipItems);
        }

        /* privates */

        private sealed record TestItem(
            int Id,
            string Name);


        private sealed class TestTreeEntity(
            int id,
            int? parentPtr,
            int order,
            string title)
            : ITreeEntity
        {
            public int Id { get; set; } = id;
            public int? ParentPtr { get; set; } = parentPtr;
            public int Order { get; set; } = order;
            public string Title { get; } = title;
        }


        private sealed class TestTreeNode(
            string name)
            : _TreeItem_Base
        {
            public string Name { get; } = name;
        }

    }

}
