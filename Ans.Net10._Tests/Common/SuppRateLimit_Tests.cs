using Ans.Net10.Common;
using Microsoft.Extensions.Caching.Memory;

namespace Ans.Net10._Tests.Common
{

    public class SuppRateLimit_Tests
    {

        [Fact]
        public void SuppRateLimit_EnforcesWindowAndResetsCounter()
        {
            using var cache1 = new MemoryCache(new MemoryCacheOptions());
            const string key1 = "login:127.0.0.1";
            var window1 = TimeSpan.FromMinutes(1);

            Assert.False(SuppRateLimit.IsExceededAndIncrement(cache1, key1, 2, window1));
            Assert.False(SuppRateLimit.IsExceededAndIncrement(cache1, key1, 2, window1));
            Assert.True(SuppRateLimit.IsExceededAndIncrement(cache1, key1, 2, window1));
            Assert.Equal(2, SuppRateLimit.GetCount(cache1, key1));

            SuppRateLimit.Reset(cache1, key1);
            Assert.Equal(0, SuppRateLimit.GetCount(cache1, key1));
        }

    }

}
