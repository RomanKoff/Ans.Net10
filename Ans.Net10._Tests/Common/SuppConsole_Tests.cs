using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppConsole_Tests
    {

        [Fact]
        public void SuppConsole_ArrToText_FormatsStringsAndNumbersProperly()
        {
            Assert.Equal("[\"a\", \"b\"]", SuppConsole.ArrToText(["a", "b"]));
            Assert.Equal("[1, 2, 3]", SuppConsole.ArrToText([1, 2, 3]));
            Assert.Equal(string.Empty, SuppConsole.ArrToText<string>(null));
        }

    }

}
