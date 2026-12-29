using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public partial class _Exts_Tests
    {

        [Fact]
        public void ExtsClaims_AddAndReadClaims_HandlesNullAndDuplicates()
        {
            var identity1 = new System.Security.Claims.ClaimsIdentity();
            identity1.AddClaim(System.Security.Claims.ClaimTypes.Email, "user@example.org");
            identity1.AddClaim(System.Security.Claims.ClaimTypes.Email, "user@example.org");

            var principal1 = new System.Security.Claims.ClaimsPrincipal(identity1);
            principal1.AddRolesClaims(["Admin", "Editor", ""]);

            Assert.Single(principal1.Claims, c => c.Type == System.Security.Claims.ClaimTypes.Email);
            Assert.Equal("user@example.org", principal1.GetEmailFromClaim());
            Assert.Equal(["Admin", "Editor"], principal1.GetRolesFromClaim());
        }


        [Fact]
        public void ExtsException_IterativeTraversal_FindsRootMessageAndSubstrings()
        {
            var root1 = new InvalidOperationException("SQL deadlock detected");
            var mid1 = new ApplicationException("Repository error", root1);
            var top1 = new Exception("Request failed", mid1);

            Assert.Equal("SQL deadlock detected", top1.GetExceptionMessage());
            Assert.True(top1.TestContains("DEADLOCK"));
            Assert.True(top1.TestStartsWith("sql "));
            Assert.False(top1.TestContains("timeout"));
        }


        [Fact]
        public void ExtsLinq_OrAnd_ReplacesParameterForEfCoreCompatibility()
        {
            System.Linq.Expressions.Expression<Func<TestItem, bool>> p1 = x => x.Id > 1;
            System.Linq.Expressions.Expression<Func<TestItem, bool>> p2 = y => y.Name.StartsWith('B');

            var combined1 = p1.And(p2);
            var compiled1 = combined1.Compile();

            Assert.True(compiled1(new TestItem(2, "Beta")));
            Assert.False(compiled1(new TestItem(1, "Beta")));
            Assert.Single(combined1.Parameters);
        }


        [Fact]
        public void ExtsLinq_ApplyOrderAndTryApplyOrder_RespectsAllowedColumns()
        {
            var items1 = new TestItem[]
            {
                new(2, "Beta"),
                new(1, "Alpha")
            }.AsQueryable();

            var order1 = new OrderBuilder("Unknown, Id");
            var sorted1 = items1.ApplyOrder(order1, ["Id"]).ToList();
            Assert.Equal([1, 2], sorted1.Select(x => x.Id));

            bool strictOk1 = items1.TryApplyOrder(order1, ["Id"], out _);
            Assert.False(strictOk1);
        }


        [Fact]
        public void ExtsCollections_GetDiffListAndArrayHelpers_WorkCorrectly()
        {
            var current1 = new TestItem[] { new(1, "A"), new(2, "B") };
            var newest1 = new TestItem[] { new(2, "B2"), new(3, "C") };

            var (added1, removed1, updated1) = current1.GetDiffList(newest1, x => x.Id);
            Assert.Equal(3, Assert.Single(added1).Id);
            Assert.Equal(1, Assert.Single(removed1).Id);
            Assert.Equal("B2", Assert.Single(updated1).Name);

            int[] empty1 = [];
            Assert.Same(empty1, empty1.GetArrayRemove(5));
        }


        [Fact]
        public void ExtsDictionary_TypedGetters_ExtractAndConvertValuesSafely()
        {
            var dict1 = new Dictionary<string, object>
            {
                ["count"] = 42L,
                ["rate"] = "3.14",
                ["flag"] = 1,
                ["date"] = "2026-12-27"
            };

            Assert.Equal(42, dict1.GetIntFromDict("count", 0));
            Assert.Equal(3.14, dict1.GetDoubleFromDict("rate", 0), precision: 2);
            Assert.True(dict1.GetBoolFromDict("flag"));
            Assert.Equal(new DateOnly(2026, 12, 27), dict1.GetDateOnlyFromDict("date", DateOnly.MinValue));
            Assert.Equal(99, dict1.GetIntFromDict("missing", 99));
        }


        [Fact]
        public void ExtsTo_InvariantDatesAndBoolDefault_WorkCorrectly()
        {
            Assert.Equal(new DateOnly(2026, 12, 27), "2026-12-27".ToDateOnly());
            Assert.Equal(new TimeOnly(14, 30, 0), "14:30:00".ToTimeOnly());

            Assert.True("unknown".ToBool(defaultValue: true));
            Assert.False("0".ToBool(defaultValue: true));
            Assert.True("+".ToBool(defaultValue: false));

            Assert.Equal([1, 2, 3], "1, 2, 3".ToIntArray());
        }


        [Fact]
        public void ExtsMake_NullAndMarkerHandling_ReturnsEmptyString()
        {
            string? nullStr1 = null;
            Assert.Equal(string.Empty, nullStr1.Make("<b>{0}</b>", "N/A"));
            Assert.Equal(string.Empty, "N/A".Make("<b>{0}</b>", "N/A"));
            Assert.Equal("<b>OK</b>", "OK".Make("<b>{0}</b>", "N/A"));

            Assert.Equal("https://example.org", "example.org".Make_UrlWrapper(null));
            Assert.Equal("/local/path", "/local/path".Make_UrlWrapper(null));
        }


        [Fact]
        public void ExtsReflection_ToDynamicAndDefaultObject_HandleIndexersAndMismatchTypes()
        {
            var sample1 = new SampleWithIndexer { Title = "Test" };
            IDictionary<string, object?> expando1 = sample1.ToDynamic();
            Assert.Single(expando1);
            Assert.Equal("Test", expando1["Title"]);

            Assert.Equal(99, DBNull.Value.DefaultObject(99));
            Assert.Equal("abc", ((object)"abc").DefaultObject("def"));
        }


        [Fact]
        public void ExtsString_TextAndEmojiSanitizers_WorkConsistently()
        {
            const string clean1 = "Привет, мир №1 — 100€!";
            Assert.False(clean1.HasForbiddenSymbols());
            Assert.Same(clean1, clean1.ClearForbiddenSymbols());
            Assert.Same(clean1, clean1.ClearEmoji());

            const string dirty1 = "Text\x01with🚀emoji\u200Dand~tilde";
            Assert.True(dirty1.HasForbiddenSymbols());
            Assert.True(dirty1.HasEmoji());
            Assert.Equal("Textwithemojiandtilde", dirty1.ClearForbiddenSymbols());
            Assert.Equal("Text\x01withemojiand~tilde", dirty1.ClearEmoji());
        }


        [Fact]
        public void ExtsString_ReplaceAndCaseHelpers_HandleDictionariesAndCulture()
        {
            var dict1 = new Dictionary<string, string> { ["user"] = "Ivan", ["role"] = "Admin" };
            Assert.Equal("Hello Ivan (Admin)!", "Hello #user (#role)!".ReplaceHashtagsFromDict(dict1));
            Assert.Equal("Hello Ivan!", "Hello @user!".ReplaceHashtagsFromDict(dict1, '@'));

            Assert.Equal("A*B*C*", "A1B2C3".ReplaceByChars("*", '1', '2', '3'));
            Assert.Equal("Hello World", "hELLO wORLD".GetAsTitleCase(forcedToLower: true));
            Assert.Throws<ArgumentException>(() => "a,b".SplitFix(string.Empty, 2));
        }


        [Fact]
        public void ExtsStringBuilder_ReplaceRecursivelyAndTrim_ModifyInPlace()
        {
            var sb1 = new System.Text.StringBuilder("  [FOO] and [foo]  ");
            sb1.Trim();
            sb1.ReplaceRecursively("[foo]", "BAR", ignoreCase: true);

            Assert.Equal("BAR and BAR", sb1.ToString());
        }


        [Theory]
        [InlineData("http://127.0.0.1", false)]
        [InlineData("http://localhost:8080/api", false)]
        [InlineData("http://169.254.169.254", false)]
        [InlineData("ftp://8.8.8.8/file.txt", false)]
        [InlineData("https://8.8.8.8", true)]
        public async Task IPAddress_IsSafePublicHttpUrlAsync_BlocksSsrfTargets(
            string url,
            bool expectedSafe)
        {
            var actual1 = await url.IsSafePublicHttpUrlAsync(TestContext.Current.CancellationToken);
            Assert.Equal(expectedSafe, actual1);
        }

    }

}
