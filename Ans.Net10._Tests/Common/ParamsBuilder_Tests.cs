using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class ParamsBuilder_Tests
    {

        [Fact]
        public void ParamsBuilder_InvariantCultureAndIsolation_ShouldFormatCorrectly()
        {
            var builder1 = new ParamsBuilder();
            builder1.Parameters.Append("rate", 12.5);
            builder1.Parameters.Append("zero", 0);
            builder1.Parameters.Append("date", new DateOnly(2026, 12, 27));

            var tempUrl1 = builder1.GetString("page", 2);
            var tempZeroUrl1 = builder1.GetString("page", 0);

            Assert.Equal("?rate=12.5&date=2026-12-27&page=2", tempUrl1);
            Assert.Equal("?rate=12.5&date=2026-12-27", tempZeroUrl1);
            Assert.Equal("?rate=12.5&date=2026-12-27", builder1.ToString());
        }

    }

}
