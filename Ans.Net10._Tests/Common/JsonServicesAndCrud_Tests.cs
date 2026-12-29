using Ans.Net10.Common;
using Ans.Net10.Common.Json;
using Ans.Net10.Common.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Ans.Net10._Tests.Common
{

    public class JsonServicesAndCrud_Tests
    {

        [Fact]
        public void JsonConverters_HandleCrossTypesAndPrecision()
        {
            var options1 = new JsonSerializerOptions();
            options1.Converters.Add(new AutoStringToNumberConverterFactory());

            const string json1 = """
                {
                    "TextFromNumber": 12.5,
                    "AmountFromString": "1234567890123456789.12345678",
                    "FlagFromString": "1",
                    "CodeFromString": "42"
                }
                """;

            var dto1 = JsonSerializer.Deserialize<ConvertersSampleDto>(json1, options1);
            Assert.NotNull(dto1);
            Assert.Equal("12.5", dto1.TextFromNumber);
            Assert.Equal(1234567890123456789.12345678m, dto1.AmountFromString);
            Assert.True(dto1.FlagFromString);
            Assert.Equal(42, dto1.CodeFromString);

            var serialized1 = JsonSerializer.Serialize(dto1, options1);
            Assert.Contains("\"CodeFromString\":\"42\"", serialized1);
        }


        [Fact]
        public async Task Ans_MailerService_ThrowsLocalizedExceptionWhenNoRecipients()
        {
            var mailer1 = new Ans_MailerService(new TestMailerOptions());
            var msg1 = new MailMessageModel
            {
                Subject = "Test",
                ContentHtml = "<p>Hello</p>"
            };

            var ex1 = await Assert.ThrowsAsync<InvalidOperationException>(
                () => mailer1.SendAsync(msg1, TestContext.Current.CancellationToken));

            Assert.Equal(Ans.Net10.Common.Resources.Exceptions.Mailer_RecipientRequired, ex1.Message);
        }


        [Fact]
        public async Task CrudRepository_ManyrefUpdate_AddsAndRemovesDiffKeys()
        {
            var options1 = new DbContextOptionsBuilder<TestCrudDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            await using var db1 = new TestCrudDbContext(options1);
            var repo1 = new TestMasterRepository(db1);

            await repo1.ManyrefUpdateAsync(
                masterPtr: 10,
                oldKeys: [1, 2, 3],
                newKeys: [2, 3, 4, 5],
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal([4, 5], repo1.AddedKeys);
            Assert.Equal([1], repo1.RemovedKeys);
        }

    }

}
