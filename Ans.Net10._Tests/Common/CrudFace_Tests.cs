using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class CrudFace_Tests
    {

        [Fact]
        public void CrudFace_ParsesPipeDelimitedDefinitionWithFallbacks()
        {
            var face1 = new CrudFace("UserEmail", "Эл. почта||Укажите рабочий адрес|user@example.com|");

            Assert.Equal("UserEmail", face1.Name);
            Assert.Equal("Эл. почта", face1.Title);
            Assert.Equal("Эл. почта", face1.ShortTitle);
            Assert.Equal("Укажите рабочий адрес", face1.Description);
            Assert.Equal("user@example.com", face1.Sample);
            Assert.False(face1.HasHelpLink);
        }

    }

}
