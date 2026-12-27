// rev 2026-12-27

using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SecurityTests
    {

        [Fact]
        public void SuppCrypto_HashAndVerifyPassword_WorksCorrectly()
        {
            const string password1 = "Str0ng!Pass#2026";
            var hash1 = SuppCrypto.HashPassword(password1);

            Assert.Contains('.', hash1);
            Assert.True(SuppCrypto.VerifyPassword(password1, hash1));
            Assert.False(SuppCrypto.VerifyPassword("WrongPassword1!", hash1));
            Assert.False(SuppCrypto.VerifyPassword(password1, "invalid_format_without_dot"));
        }


        [Fact]
        public void SuppCrypto_GenerateApiToken_ProducesUrlSafeToken()
        {
            var token1 = SuppCrypto.GenerateApiToken(32);

            Assert.False(string.IsNullOrEmpty(token1));
            Assert.DoesNotContain('+', token1);
            Assert.DoesNotContain('/', token1);
            Assert.DoesNotContain('=', token1);
            Assert.Equal(string.Empty, SuppCrypto.GenerateApiToken(0));
        }


        [Fact]
        public void SuppCrypto_GenerateSecurePassword_MeetsComplexityRequirements()
        {
            var pwd1 = SuppCrypto.GenerateSecurePassword(16);

            Assert.Equal(16, pwd1.Length);
            Assert.Contains(pwd1, c => SuppCrypto.LOWERCASE_CHARS.Contains(c));
            Assert.Contains(pwd1, c => SuppCrypto.UPPERCASE_CHARS.Contains(c));
            Assert.Contains(pwd1, c => SuppCrypto.DIGITS_CHARS.Contains(c));
            Assert.Contains(pwd1, c => SuppCrypto.SPECIAL_CHARS.Contains(c));
            Assert.Throws<ArgumentException>(() => SuppCrypto.GenerateSecurePassword(6));
        }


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

    }

}
