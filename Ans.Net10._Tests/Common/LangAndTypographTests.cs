// rev 2026-12-22

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class LangAndTypographTests
    {

        [Theory]
        [InlineData(1, "1 день")]
        [InlineData(2, "2 дня")]
        [InlineData(5, "5 дней")]
        [InlineData(11, "11 дней")]
        [InlineData(21, "21 день")]
        [InlineData(104, "104 дня")]
        public void SuppLangRu_GetPlural_SelectsCorrectForm(
            long count,
            string expected)
        {
            var actual1 = SuppLangRu.GetPlural("{0} {1}", count, "день", "дня", "дней");
            Assert.Equal(expected, actual1);
        }


        [Fact]
        public void SuppLangRu_GetCurrencyToText_FormatsAmountAndChecksOverflow()
        {
            var text1 = SuppLangRu.GetCurrencyToText(125.56m);
            Assert.Equal("Сто двадцать пять руб. 56 коп.", text1);

            var overflowAmount1 = (decimal)long.MaxValue + 100m;
            Assert.Throws<ArgumentOutOfRangeException>(() => SuppLangRu.GetCurrencyToText(overflowAmount1));
        }


        [Fact]
        public void SuppLangRu_TranslitAndSlug_FollowGostRules()
        {
            Assert.Equal("Shchuka", SuppLangRu.GetTranslitRuToEn("Щука"));
            Assert.Equal("privet-mir-2026", SuppLangRu.ToSlug("  Привет, мир — 2026!  "));
        }


        [Theory]
        [InlineData("Иванов Иван Иванович", GenderEnum.Male)]
        [InlineData("Иванова Мария Сергеевна", GenderEnum.Female)]
        [InlineData("Эфендиев Эльчин Ильяс оглы", GenderEnum.Male)]
        [InlineData("Ахмедова Лейла кызы", GenderEnum.Female)]
        public void SuppLangRu_GetGender_DetectsGender(
            string fio,
            GenderEnum expected)
        {
            Assert.Equal(expected, SuppLangRu.GetGender(fio));
        }


        [Fact]
        public void SuppLangEn_Pluralization_DistinguishesLinguisticAndStrictModes()
        {
            Assert.Equal("children", SuppLangEn.ToPlural("child"));
            Assert.Equal("indices", SuppLangEn.ToPlural("index"));
            Assert.Equal("Indexes", SuppLangEn.ToPluralStrict("Index"));
            Assert.Equal("Medias", SuppLangEn.ToPluralStrict("Media"));
        }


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
