using Ans.Net10.Common;
using System.Linq.Expressions;

namespace Ans.Net10._Tests.Common
{

    public class SuppReflection_Tests
    {

        private static readonly int[] sourceArray = [1, 2, 3, 4, 5];


        [Fact]
        public void SuppReflection_And_SuppLinq_FormatValuesAndFilterQueries()
        {
            Assert.Equal("int", SuppReflection.FixCSharpName("Int32"));
            Assert.Equal("null", SuppReflection.GetCSharpValue(null));
            Assert.Equal("[3]", SuppReflection.GetCSharpValue(Enumerable.Range(1, 3)));
            Assert.Equal("[1]", SuppReflection.GetCSharpValue(new Dictionary<string, int> { ["a"] = 1 }, useFullView: false));

            var data1 = sourceArray.AsQueryable();
            Expression<Func<int, bool>>?[] filters1 = [null, x => x > 1, x => x < 5];
            var res1 = SuppLinq.PrepareQuery(data1, filters1!, "-Id", 1, 10).ToList();
            Assert.Equal([2, 3, 4], res1);
        }

    }

}
