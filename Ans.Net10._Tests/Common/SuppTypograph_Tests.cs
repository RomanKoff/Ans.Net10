using Ans.Net10.Common;
using System.Text;

namespace Ans.Net10._Tests.Common
{

    public class SuppTypograph_Tests
    {

        [Fact]
        public void SuppTypograph_SanitizeAndFormatText()
        {
            Assert.Equal("a b c", SuppString.GetFixSpecChars("a\nb\tc"));
            Assert.Equal("privet-mir-123", SuppString.GetSafeNumberString("Привет, мир №123!"));

            var sb1 = new StringBuilder("  Текст\x01 с   лишними   пробелами  ");
            SuppTypograph.FixTextLine(sb1);
            Assert.Equal("Текст с лишними пробелами", sb1.ToString());

            Assert.Equal("&lt;b&gt;A &amp; B&lt;/b&gt;", SuppTypograph.GetHtml2Text("<b>A & B</b>"));
        }

    }

}
