using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppLangRu_Tests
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
        public void SuppLangRu_FamilyInitialsAndGender_HandlePatronymicParticles()
        {
            Assert.Equal(GenderEnum.Male, SuppLangRu.GetGender("Пушкин Александр Сергеевич"));
            Assert.Equal(GenderEnum.Female, SuppLangRu.GetGender("Ахмедова Лейла кызы"));

            Assert.Equal(
                "Эфендиев Э.И.",
                SuppLangRu.GetFamilyAndInitialsString("Эфендиев Эльчин Ильяс оглы"));
            Assert.Equal(
                "efendiev_ei",
                SuppLangRu.GetFamilyAndInitialsTranslit("Эфендиев", "Э.И."));
        }


        [Fact]
        public void SuppLangRu_TranslitSlugAndCurrency_ProduceExpectedOutput()
        {
            Assert.Equal("sezd-yashcherits", SuppLangRu.ToSlug("Съезд ящериц!"));
            Assert.Equal("Еж и елка", SuppLangRu.GetFixUmlautRu("Ёж и ёлка"));
            Assert.Equal(
                "Две тысячи сто двадцать пять руб. 50 коп.",
                SuppLangRu.GetCurrencyToText(2125.50m));
        }

    }

}
