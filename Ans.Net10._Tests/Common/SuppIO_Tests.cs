using Ans.Net10.Common;

namespace Ans.Net10._Tests.Common
{

    public class SuppIO_Tests
    {

        [Fact]
        public void SuppIO_Windows1251Encoding_WorksOutOfTheBox()
        {
            var enc1 = SuppIO.GetEncoding(EncodingsEnum.WINDOWS1251);
            var bytes1 = enc1.GetBytes("Привет");

            Assert.Equal(6, bytes1.Length);
            Assert.Equal("Привет", enc1.GetString(bytes1));
        }


        [Fact]
        public void SuppIO_SafeFilename_ProtectsReservedNamesAndLongNames()
        {
            Assert.Equal("_con_.txt", SuppIO.GetSafeFilename("CON.txt"));

            var longName1 = new string('a', 120) + ".jpeg";
            var safe1 = SuppIO.GetSafeFilename(longName1);

            Assert.EndsWith(".jpg", safe1);
            Assert.Equal(84, safe1.Length); // 16 префикс + 64 SHA256 + 4 ".jpg"
        }


        [Fact]
        public async Task SuppIO_SafeNames()
        {
            Assert.Equal("_con_.txt", SuppIO.GetSafeFilename("CON.txt"));
            Assert.Equal("photo.jpg", SuppIO.GetSafeFilename("photo.JPEG"));
        }

    }

}
