// rev 2026-12-27

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class PaginationTests
    {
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

        [Fact]
        public void PaginationHelper_EmptyAndOutOfRange_ShouldSetFlagsProperly()
        {
            var empty1 = new PaginationHelper(10, 0);
            Assert.Equal(0, empty1.TotalPages);
            Assert.Equal(1, empty1.CurrentPage);
            Assert.True(empty1.ActiveFirstPage);
            Assert.True(empty1.ActiveLastPage);
            Assert.Equal(1, empty1.NextPage);

            var pager1 = new PaginationHelper(10, 25, 99);
            Assert.Equal(3, pager1.CurrentPage);
            Assert.True(pager1.NotValidIndex);

            pager1.CurrentPage = 2;
            Assert.False(pager1.NotValidIndex);
            Assert.Equal(10, pager1.SkipItems);
        }
    }

}
