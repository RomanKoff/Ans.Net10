using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppCrypto_Tests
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
        public void SuppCrypto_SpanOverloadsAndSpecialChars_WorkWithoutAllocations()
        {
            Assert.Equal(SuppCrypto.SPECIAL_CHARS.Length, SuppCrypto.SPECIAL_CHARS.Distinct().Count());

            ReadOnlySpan<byte> key1 = "secret-key"u8;
            var hmac1 = SuppCrypto.ComputeHmacSha256("payload", key1);
            var hmac2 = SuppCrypto.ComputeHmacSha256("payload", key1.ToArray());
            Assert.Equal(hmac2, hmac1);

            ReadOnlySpan<byte> utf8Bytes1 = "Привет, .NET 10!"u8;
            Assert.Equal("Привет, .NET 10!", SuppCrypto.ToSecureString(utf8Bytes1));
        }

    }

}
