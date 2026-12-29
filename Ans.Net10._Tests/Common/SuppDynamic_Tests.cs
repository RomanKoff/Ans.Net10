using Ans.Net10.Common;
using System.Dynamic;

namespace Ans.Net10._Tests.Common
{

    public class SuppDynamic_Tests
    {

        [Fact]
        public void SuppDynamic_HasProperty_HandlesNullExpandoAndAnonymous()
        {
            Assert.False(SuppDynamic.HasProperty(null, "Name"));
            Assert.False(SuppDynamic.HasProperty(new { Name = "Test" }, ""));

            dynamic expando1 = new ExpandoObject();
            expando1.Title = "Article";
            Assert.True(SuppDynamic.HasProperty(expando1, "Title"));
            Assert.False(SuppDynamic.HasProperty(expando1, "Missing"));

            Assert.True(SuppDynamic.HasProperty(new { Count = 5 }, "Count"));
        }

    }

}
