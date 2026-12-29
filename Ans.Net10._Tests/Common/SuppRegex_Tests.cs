using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppRegex_Tests
    {

        [Fact]
        public void SuppRegex_LinksAndEmail_ValidateProperly()
        {
            Assert.Matches(SuppRegex.G_REGEX_LINKS(), "https://example.com");
            Assert.DoesNotMatch(SuppRegex.G_REGEX_LINKS(), "prefix https://example.com");
            Assert.Matches(SuppRegex.G_REGEX_EMAIL(), "user.name@example.ru");
            Assert.Equal(string.Empty, SuppRegex.Escape(null));
        }

    }

}
