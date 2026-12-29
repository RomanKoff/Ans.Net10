using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppMath_Tests
    {

        [Fact]
        public void SuppMath_And_SuppRandom_HandleBoundariesAndRanges()
        {
            Assert.Equal(0u, SuppMath.RoundToUInt(double.NaN));
            Assert.Equal(0u, SuppMath.RoundToUInt(-5.7));
            Assert.Equal(6u, SuppMath.RoundToUInt(5.5));

            Assert.Equal(15, SuppMath.GetNextDivisible(11, 5));
            Assert.Equal(0, SuppMath.GetNextDivisible(0, 5));
            Assert.Equal(1, SuppMath.GetRangeIndex(15, 0, 10, 20, 30));
            Assert.Equal(-1, SuppMath.GetRangeIndex(-1, 0, 10, 20));

            var rnd1 = SuppRandom.GetInt(10, 5);
            Assert.InRange(rnd1, 5, 10);
            Assert.Equal(string.Empty, SuppRandom.GetString("abc", 0, 0));
        }

    }

}
