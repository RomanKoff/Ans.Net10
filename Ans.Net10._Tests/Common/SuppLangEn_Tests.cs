using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{
    
    public class SuppLangEn_Tests
    {

        [Fact]
        public void SuppLangEn_Pluralization_DistinguishesLinguisticAndStrictModes()
        {
            Assert.Equal("children", SuppLangEn.ToPlural("child"));
            Assert.Equal("indices", SuppLangEn.ToPlural("index"));
            Assert.Equal("Indexes", SuppLangEn.ToPluralStrict("Index"));
            Assert.Equal("Medias", SuppLangEn.ToPluralStrict("Media"));
        }


        [Fact]
        public void SuppLangEn_Plurals_PreservesCaseAndHandlesExceptions()
        {
            Assert.Equal("1 apple", SuppLangEn.GetPlural("{0} {1}", 1, "apple"));
            Assert.Equal("5 apples", SuppLangEn.GetPlural("{0} {1}", 5, "apple"));

            Assert.Equal("Criteria", SuppLangEn.ToPlural("Criterion"));
            Assert.Equal("MICE", SuppLangEn.ToPlural("MOUSE"));
            Assert.Equal("mothers-in-law", SuppLangEn.ToPlural("mother-in-law"));

            Assert.Equal("Refs", SuppLangEn.ToPluralStrict("Ref"));
            Assert.Equal("Indexes", SuppLangEn.ToPluralStrict("Index"));
        }

    }

}
