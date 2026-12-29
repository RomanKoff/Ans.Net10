using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class IntDict_Tests
    {

        [Fact]
        public void DictInt_GetValueOrKey_ShouldReturnMappedOrFallback()
        {
            var dict1 = new IntDict("1=100;2=200");

            Assert.Equal("100", dict1.GetValueOrKey(1));
            Assert.Equal("55", dict1.GetValueOrKey(55));
        }

    }

}
