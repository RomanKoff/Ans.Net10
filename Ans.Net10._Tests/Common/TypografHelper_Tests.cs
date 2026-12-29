using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class TypografHelper_Tests
    {

        [Fact]
        public void TypografHelper_PreservesHtmlTagsWhileFormattingText()
        {
            const string html1 = "<p class=\"lead\">Он и я пошли в лес</p>";
            var helper1 = new TypografHelper(html1);

            Assert.StartsWith("<p class=\"lead\">", helper1.Result);
            Assert.EndsWith("</p>", helper1.Result);
            Assert.Contains("&nbsp;", helper1.Result);
        }

    }

}
