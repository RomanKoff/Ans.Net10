using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class RegistryList_Tests
    {

        [Fact]
        public void RegistryList_RoundTripSerialization_PreservesEscapedDelimiters()
        {
            var list1 = new RegistryList();
            list1.Add("k1", "Значение; с разделителем = и меткой", level: 1, isLabel: false);
            list1.Add("k2", "Обычное значение", level: 0, isLabel: false);

            var serialized1 = list1.ToString();
            var restored1 = new RegistryList(serialized1);

            Assert.Equal("Значение; с разделителем = и меткой", restored1.GetValue("k1"));
            Assert.Equal(1, restored1.GetLevel("k1"));
            Assert.Equal("Обычное значение", restored1.GetValue("k2"));
        }

    }

}
