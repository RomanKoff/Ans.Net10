// rev 2026-12-27

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class DictTests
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


        [Fact]
        public void DictInt_GetValueOrKey_ShouldReturnMappedOrFallback()
        {
            var dict1 = new IntDict("1=100;2=200");

            Assert.Equal("100", dict1.GetValueOrKey(1));
            Assert.Equal("55", dict1.GetValueOrKey(55));
        }


        [Fact]
        public void ExtsDictionary_TypedGetters_ExtractAndConvertValuesSafely()
        {
            var dict1 = new Dictionary<string, object>
            {
                ["count"] = 42L,
                ["rate"] = "3.14",
                ["flag"] = 1,
                ["date"] = "2026-12-27"
            };

            Assert.Equal(42, dict1.GetIntFromDict("count", 0));
            Assert.Equal(3.14, dict1.GetDoubleFromDict("rate", 0), precision: 2);
            Assert.True(dict1.GetBoolFromDict("flag"));
            Assert.Equal(new DateOnly(2026, 12, 27), dict1.GetDateOnlyFromDict("date", DateOnly.MinValue));
            Assert.Equal(99, dict1.GetIntFromDict("missing", 99));
        }

    }

}
