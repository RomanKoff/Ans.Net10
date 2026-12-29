using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class CollectionsComparer_Tests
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

    }

}
