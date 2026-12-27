// rev 2026-12-27

using Ans.Net10.Common;
using System.Net;

namespace Ans.Net10._Tests.Common
{

    public class NetworkTests
    {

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


        [Fact]
        public void IPSubnet_Contains_ShouldHandleV4V6MappedAndEdgeMasks()
        {
            var v4Sub1 = new IPSubnet("192.168.1.0/24");
            Assert.True(v4Sub1.Contains(IPAddress.Parse("192.168.1.42")));
            Assert.True(v4Sub1.Contains(IPAddress.Parse("::ffff:192.168.1.42")));
            Assert.False(v4Sub1.Contains(IPAddress.Parse("192.168.2.1")));

            var allV4 = new IPSubnet("0.0.0.0/0");
            Assert.True(allV4.Contains(IPAddress.Parse("8.8.8.8")));

            var v6Sub1 = new IPSubnet("2001:db8::/32");
            Assert.True(v6Sub1.Contains(IPAddress.Parse("2001:db8::1")));
            Assert.False(v6Sub1.Contains(IPAddress.Parse("2001:db9::1")));

            var list1 = new IPSubnetsList("10.0.0.0/8", "172.16.0.0/12");
            Assert.True(list1.Contains(IPAddress.Parse("172.20.5.1")));
            Assert.False(list1.Contains(IPAddress.Parse("8.8.4.4")));
        }


        [Fact]
        public void ExtsIPAddress_IsPublicIpAddress_BlocksNat64AndReservedRanges()
        {
            Assert.False(IPAddress.Parse("64:ff9b::127.0.0.1").IsPublicIpAddress());
            Assert.False(IPAddress.Parse("64:ff9b::169.254.169.254").IsPublicIpAddress());
            Assert.False(IPAddress.Parse("2001:db8::1").IsPublicIpAddress());
            Assert.False(IPAddress.Parse("198.18.0.1").IsPublicIpAddress());
            Assert.False(IPAddress.Parse("224.0.0.1").IsPublicIpAddress());
            Assert.True(IPAddress.Parse("8.8.8.8").IsPublicIpAddress());
        }

    }

}
