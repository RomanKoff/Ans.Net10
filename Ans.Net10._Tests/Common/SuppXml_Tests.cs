using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppXml_Tests
    {

        [Fact]
        public void SuppXml_ParsePhonesAndRoundTripXml()
        {
            Assert.Null(SuppValues.Default(null, "", null));
            Assert.Equal("fallback", SuppValues.Default("", null, "fallback"));

            var (formatted1, url1) = SuppValues.ParsePhoneNumber("8 (812) 123-45-67 #101", "7812");
            Assert.Equal("+7-812-123-45-67, add 101", formatted1);
            Assert.Equal("+78121234567pp101", url1);

            var sample1 = new XmlSampleItem { Id = 7, Title = "Тест XML" };
            var xml1 = SuppXml.GetXmlStringFromObject(sample1);
            Assert.NotNull(xml1);
            var restored1 = SuppXml.GetObjectFromXmlString<XmlSampleItem>(xml1!);
            Assert.Equal(sample1.Id, restored1?.Id);
            Assert.Equal(sample1.Title, restored1?.Title);
        }
        
    }

}
