using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class KeysComparer_Tests
    {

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

    }

}
