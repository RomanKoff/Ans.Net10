using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppJson_Tests
    {

        [Fact]
        public async Task SuppIO_RoundTrip()
        {
            var payload1 = new SampleDto("Тест", 42);
            using var ms1 = new MemoryStream();
            await SuppJson.WriteObjectToJsonStreamAsync(
                payload1,
                ms1,
                cancellationToken: TestContext.Current.CancellationToken);

            ms1.Position = 0;
            var restored1 = await SuppJson.GetObjectFromJsonStreamAsync<SampleDto>(
                ms1,
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(payload1, restored1);
        }

    }

}
