using Ans.Net10.Common.Crud;
using Ans.Net10.Common.Json;
using Ans.Net10.Common.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

namespace Ans.Net10._Tests.Common
{

    public sealed class ConvertersSampleDto
    {
        [JsonConverter(typeof(AutoNumberToStringConverter))]
        public string? TextFromNumber { get; set; }

        public decimal AmountFromString { get; set; }

        [JsonConverter(typeof(BoolConverter))]
        public bool FlagFromString { get; set; }

        [JsonConverter(typeof(IntToStringConverter))]
        public int CodeFromString { get; set; }
    }



    public sealed class TestMailerOptions
        : IMailerServiceOptions
    {
        public string SmtpServer => "localhost";
        public int SmtpPort => 25;
        public bool SmtpUseSsl => false;
        public string SmtpUsername => string.Empty;
        public string SmtpPassword => string.Empty;
        public string DefaultFromAddress => "noreply@example.com";
        public string? DefaultFromTitle => "Test";
        public string? DebugCc => null;
    }



    public sealed class TestMasterEntity
        : IMasterEntity
    {
        public int Id { get; set; }
    }



    public sealed class TestCrudDbContext(
        DbContextOptions<TestCrudDbContext> options)
        : DbContext(options)
    {
        public DbSet<TestMasterEntity> Items => Set<TestMasterEntity>();
    }



    public sealed class TestMasterRepository(
        DbContext db)
        : _CrudMasterRepository_Proto<TestMasterEntity>(db)
    {
        public List<int> AddedKeys { get; } = [];
        public List<int> RemovedKeys { get; } = [];

        public override TestMasterEntity GetNew() => new();

        public override Task AddManyrefsAsync(
            int masterPtr,
            IEnumerable<int> keys,
            CancellationToken cancellationToken = default)
        {
            AddedKeys.AddRange(keys);
            return Task.CompletedTask;
        }

        public override Task RemoveManyrefsAsync(
            int masterPtr,
            IEnumerable<int> keys,
            CancellationToken cancellationToken = default)
        {
            RemovedKeys.AddRange(keys);
            return Task.CompletedTask;
        }
    }



    public sealed record TestItem(
        int Id,
        string Name);



    public sealed record SampleDto(
        string Name,
        int Value);



    public sealed class SampleWithIndexer
    {
        public string Title { get; set; } = string.Empty;
        public int this[int index] => index * 10;
    }



    [CsvHelper.CsvRecord]
    public sealed partial record CsvTestRow(
        int Id,
        decimal Price);



    public sealed class XmlSampleItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
    }

}
