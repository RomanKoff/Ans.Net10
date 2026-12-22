// rev 2026-12-22

using Ans.Net10.Common;
using System.Net;

namespace Ans.Net10._Tests.Common
{

    public class SecurityAndNetworkTests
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


        [Theory]
        [InlineData("192.168.1.55", "192.168.1.0/24", true)]
        [InlineData("192.168.2.1", "192.168.1.0/24", false)]
        [InlineData("2001:db8::1", "2001:db8::/32", true)]
        [InlineData("2001:db9::1", "2001:db8::/32", false)]
        public void IPAddress_IsInSubnet_EvaluatesCidrProperly(
            string ipStr,
            string cidr,
            bool expected)
        {
            var ip1 = IPAddress.Parse(ipStr);
            var subnet1 = new IPSubnet(cidr);

            Assert.Equal(expected, ip1.IsInSubnet(subnet1));
        }


        [Theory]
        [InlineData("127.0.0.1", false)]
        [InlineData("10.0.0.1", false)]
        [InlineData("172.16.5.10", false)]
        [InlineData("192.168.0.1", false)]
        [InlineData("169.254.169.254", false)]
        [InlineData("100.64.0.1", false)]
        [InlineData("::1", false)]
        [InlineData("8.8.8.8", true)]
        [InlineData("1.1.1.1", true)]
        public void IPAddress_IsPublicIpAddress_FiltersPrivateAndInternalRanges(
            string ipStr,
            bool expectedPublic)
        {
            var ip1 = IPAddress.Parse(ipStr);
            Assert.Equal(expectedPublic, ip1.IsPublicIpAddress());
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
