using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class OrderBuilder_Tests
    {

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

    }

}
