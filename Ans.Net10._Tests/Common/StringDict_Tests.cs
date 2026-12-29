using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class StringDict_Tests
    {

        [Fact]
        public void DictString_EscapingAndDuplicateKeys_ShouldParseAndSerializeCorrectly()
        {
            var dict1 = new StringDict(@"Path=C:\\Temp\\;Note=a\=b\;c;Path=D:\\Logs\\");

            Assert.Equal(2, dict1.Count);
            Assert.Equal(@"D:\Logs\", dict1["Path"]);
            Assert.Equal("a=b;c", dict1["Note"]);

            var serialized1 = dict1.ToString();
            Assert.Contains(@"D:\\Logs\\", serialized1);

            var dict2 = new StringDict(serialized1);
            Assert.Equal(dict1["Path"], dict2["Path"]);
            Assert.Equal(dict1["Note"], dict2["Note"]);
        }

    }

}
