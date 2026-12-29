using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppCsv_Tests
    {

        [Fact]
        public async Task SuppCsv_WriteCsvToStreamAsync_WritesUtf8WithoutBom()
        {
            using var stream1 = new MemoryStream();
            var rows1 = new CsvTestRow[]
            {
                new(1, 12.5m),
                new(2, 99.0m)
            };
            await SuppCsv.WriteCsvToStreamAsync(
                stream1,
                rows1,
                System.Globalization.CultureInfo.InvariantCulture,
                TestContext.Current.CancellationToken);

            var bytes1 = stream1.ToArray();
            Assert.False(bytes1.Length >= 3 && bytes1[0] == 0xEF && bytes1[1] == 0xBB && bytes1[2] == 0xBF);
            var csv1 = System.Text.Encoding.UTF8.GetString(bytes1);
            Assert.Contains("12.5", csv1);
            Assert.Contains("99.0", csv1);
        }

    }

}
