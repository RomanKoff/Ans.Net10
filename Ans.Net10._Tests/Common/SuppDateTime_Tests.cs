using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppDateTime_Tests
    {

        [Fact]
        public void SuppDateTime_UnixTimestamps_HandleBoundsAndInvalidValues()
        {
            Assert.Null(SuppDateTime.GetDateTimeFromUnixTimeStamp((double?)double.NaN));
            Assert.Null(SuppDateTime.GetDateTimeFromUnixTimeStamp((double?)double.PositiveInfinity));
            Assert.Null(SuppDateTime.GetDateTimeFromUnixTimeStamp((double?)(SuppDateTime.MAX_UNIX_SECONDS + 1000d)));

            Assert.Throws<ArgumentOutOfRangeException>(() => SuppDateTime.GetDateTimeFromUnixTimeStamp(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => SuppDateTime.GetDateTimeFromJavaTimeStamp(SuppDateTime.MIN_UNIX_MILLISECONDS - 1000d));

            var expected1 = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000L).DateTime.ToLocalTime();
            Assert.Equal(expected1, SuppDateTime.GetDateTimeFromUnixTimeStamp(1_700_000_000d));
        }


        [Fact]
        public void SuppDateTime_GetSpanString_ParsesSeparatorsAndSwapsOrder()
        {
            var span1 = SuppDateTime.GetSpan("2025-05-15 | 2025-05-10", showCurrentYear: true);
            var span2 = SuppDateTime.GetSpan(new DateOnly(2025, 5, 10), new DateOnly(2025, 5, 15), showCurrentYear: true);

            Assert.Equal(span2, span1);
            Assert.Equal(string.Empty, SuppDateTime.GetSpan("invalid|2025-05-15", showCurrentYear: true));
        }

    }

}
