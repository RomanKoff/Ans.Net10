// rev 2026-12-22

using Ans.Net10.Psql;
using Ans.Net10.Psql.Services;

namespace Ans.Net10._Tests.Psql
{

    public class PsqlTests
    {

        [Fact]
        public void SuppSql_QuoteIdentifier_EscapesDoubleQuotesAndValidatesInput()
        {
            Assert.Equal("\"Users\"", SuppSql.QuoteIdentifier("Users"));
            Assert.Equal("\"my\"\"table\"", SuppSql.QuoteIdentifier("my\"table"));
            Assert.Throws<ArgumentException>(() => SuppSql.QuoteIdentifier(" "));
        }


        [Fact]
        public void SuppSql_GetPsqlSerialSequence_GeneratesValidSetvalQuery()
        {
            var sql1 = SuppSql.GetPsqlSerialSequence("Articles", "Id");

            Assert.Contains("pg_get_serial_sequence('public.\"Articles\"', 'Id')", sql1);
            Assert.Contains("COALESCE((SELECT MAX(\"Id\") FROM public.\"Articles\"), 1)", sql1);
        }


        [Fact]
        public void SuppSql_StringAndGuidLiterals_EscapeQuotesAndHandleNulls()
        {
            Assert.Equal("NULL", SuppSql.GetValue((string?)null));
            Assert.Equal("NULL", SuppSql.GetValue(string.Empty));
            Assert.Equal("'O''Reilly'", SuppSql.GetValue("O'Reilly"));

            var guid1 = Guid.Parse("11111111-2222-3333-4444-555555555555");
            Assert.Equal("'11111111-2222-3333-4444-555555555555'", SuppSql.GetValue(guid1));
            Assert.Equal("NULL", SuppSql.GetValue((Guid?)null));
        }


        [Fact]
        public void SuppSql_FloatingPointSpecialValues_FormatAsQuotedPostgresLiterals()
        {
            Assert.Equal("'NaN'", SuppSql.GetValue(double.NaN));
            Assert.Equal("'Infinity'", SuppSql.GetValue(double.PositiveInfinity));
            Assert.Equal("'-Infinity'", SuppSql.GetValue(double.NegativeInfinity));

            Assert.Equal("'NaN'", SuppSql.GetValue(float.NaN));
            Assert.Equal("12.34", SuppSql.GetValue(12.34m));
        }


        [Fact]
        public void SuppSql_DateTimeAndBoolLiterals_FormatCorrectly()
        {
            var dt1 = new DateTime(2026, 12, 22, 21, 5, 30, 123);
            Assert.Equal("'2026-12-22 21:05:30.123'", SuppSql.GetValue(dt1));
            Assert.Equal("'2026-12-22'", SuppSql.GetValue(new DateOnly(2026, 12, 22)));
            Assert.Equal("'21:05:30.123'", SuppSql.GetValue(new TimeOnly(21, 5, 30, 123)));
            Assert.Equal("'t'", SuppSql.GetValue(true));
            Assert.Equal("'f'", SuppSql.GetValue(false));
        }


        [Fact]
        public async Task BackupService_InvalidArguments_ThrowsValidationExceptions()
        {
            var service1 = new BackupService();

            await Assert.ThrowsAsync<ArgumentException>(async () =>
                await service1.CreateBackupAsync("", "db", "user", "pass",
                    cancellationToken: TestContext.Current.CancellationToken));

            await Assert.ThrowsAsync<ArgumentNullException>(async () =>
                await service1.CreateBackupAsync("localhost", "db", "user", null!,
                    cancellationToken: TestContext.Current.CancellationToken));
        }

    }

}
