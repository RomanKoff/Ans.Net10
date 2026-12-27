// rev 2026-12-27

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class ParsingTests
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


        [Fact]
        public void ExtsTo_InvariantDatesAndBoolDefault_WorkCorrectly()
        {
            Assert.Equal(new DateOnly(2026, 12, 27), "2026-12-27".ToDateOnly());
            Assert.Equal(new TimeOnly(14, 30, 0), "14:30:00".ToTimeOnly());

            Assert.True("unknown".ToBool(defaultValue: true));
            Assert.False("0".ToBool(defaultValue: true));
            Assert.True("+".ToBool(defaultValue: false));

            Assert.Equal([1, 2, 3], "1, 2, 3".ToIntArray());
        }


        [Fact]
        public void ExtsMake_NullAndMarkerHandling_ReturnsEmptyString()
        {
            string? nullStr1 = null;
            Assert.Equal(string.Empty, nullStr1.Make("<b>{0}</b>", "N/A"));
            Assert.Equal(string.Empty, "N/A".Make("<b>{0}</b>", "N/A"));
            Assert.Equal("<b>OK</b>", "OK".Make("<b>{0}</b>", "N/A"));

            Assert.Equal("https://example.org", "example.org".Make_UrlWrapper(null));
            Assert.Equal("/local/path", "/local/path".Make_UrlWrapper(null));
        }


        [Fact]
        public void ExtsReflection_ToDynamicAndDefaultObject_HandleIndexersAndMismatchTypes()
        {
            var sample1 = new SampleWithIndexer { Title = "Test" };
            IDictionary<string, object?> expando1 = sample1.ToDynamic();
            Assert.Single(expando1);
            Assert.Equal("Test", expando1["Title"]);

            Assert.Equal(99, DBNull.Value.DefaultObject(99));
            Assert.Equal("abc", ((object)"abc").DefaultObject("def"));
        }


        [Fact]
        public void ExtsString_TextAndEmojiSanitizers_WorkConsistently()
        {
            const string clean1 = "Привет, мир №1 — 100€!";
            Assert.False(clean1.HasForbiddenSymbols());
            Assert.Same(clean1, clean1.ClearForbiddenSymbols());
            Assert.Same(clean1, clean1.ClearEmoji());

            const string dirty1 = "Text\x01with🚀emoji\u200Dand~tilde";
            Assert.True(dirty1.HasForbiddenSymbols());
            Assert.True(dirty1.HasEmoji());
            Assert.Equal("Textwithemojiandtilde", dirty1.ClearForbiddenSymbols());
            Assert.Equal("Text\x01withemojiand~tilde", dirty1.ClearEmoji());
        }


        [Fact]
        public void ExtsString_ReplaceAndCaseHelpers_HandleDictionariesAndCulture()
        {
            var dict1 = new Dictionary<string, string> { ["user"] = "Ivan", ["role"] = "Admin" };
            Assert.Equal("Hello Ivan (Admin)!", "Hello #user (#role)!".ReplaceHashtagsFromDict(dict1));
            Assert.Equal("Hello Ivan!", "Hello @user!".ReplaceHashtagsFromDict(dict1, '@'));

            Assert.Equal("A*B*C*", "A1B2C3".ReplaceByChars("*", '1', '2', '3'));
            Assert.Equal("Hello World", "hELLO wORLD".GetAsTitleCase(forcedToLower: true));
            Assert.Throws<ArgumentException>(() => "a,b".SplitFix(string.Empty, 2));
        }


        [Fact]
        public void ExtsStringBuilder_ReplaceRecursivelyAndTrim_ModifyInPlace()
        {
            var sb1 = new System.Text.StringBuilder("  [FOO] and [foo]  ");
            sb1.Trim();
            sb1.ReplaceRecursively("[foo]", "BAR", ignoreCase: true);

            Assert.Equal("BAR and BAR", sb1.ToString());
        }


        /* private classes */


        private sealed class SampleWithIndexer
        {
            public string Title { get; set; } = string.Empty;
            public int this[int index] => index * 10;
        }

    }

}
