// rev 2026-12-22

using Ans.Net10.Common;
using Ans.Net10.Images;
using ImageMagick;

namespace Ans.Net10._Tests.Images
{

    public class ImageTests
    {

        [Fact]
        public void GetResizeInside_NoIncreaseTrue_KeepsOriginalDimensions()
        {
            using var img1 = new MagickImage(MagickColors.CornflowerBlue, 200, 100);
            using var resized1 = img1.GetResizeInside(800, 600, noIncrease: true, useMaskBackground: false);

            Assert.Equal(200u, resized1.Width);
            Assert.Equal(100u, resized1.Height);
        }


        [Fact]
        public void GetResizeInside_LargerImage_FitsProportionally()
        {
            using var img1 = new MagickImage(MagickColors.CornflowerBlue, 1600, 800);
            using var resized1 = img1.GetResizeInside(800, 600, noIncrease: true, useMaskBackground: false);

            Assert.Equal(800u, resized1.Width);
            Assert.Equal(400u, resized1.Height);
        }


        [Fact]
        public void GetResizeAroundAndCrop_WithShifts_ProducesExactTargetSize()
        {
            using var img1 = new MagickImage(MagickColors.DarkGreen, 1200, 800);
            using var cropped1 = img1.GetResizeAroundAndCrop(
                400, 400, 300, 300, ImageShiftEnum.Center, ImageShiftEnum.Center);

            Assert.Equal(300u, cropped1.Width);
            Assert.Equal(300u, cropped1.Height);
        }


        [Fact]
        public void MediaFileInfo_FakePngWithSvgContent_MarksAsInvalidImage()
        {
            var tempFile1 = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
            try
            {
                File.WriteAllText(tempFile1, "<svg xmlns=\"http://w3.org\" width=\"100\" height=\"100\"></svg>");
                var info1 = new MediaFileInfo(tempFile1);

                Assert.True(info1.IsInvalidImage);
                Assert.False(info1.IsWebImage);
                Assert.Equal(0u, info1.Width);
            }
            finally
            {
                if (File.Exists(tempFile1))
                    File.Delete(tempFile1);
            }
        }


        [Fact]
        public void ImageHelper_AfterDispose_ThrowsObjectDisposedException()
        {
            var tempFile1 = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.jpg");
            try
            {
                using (var src1 = new MagickImage(MagickColors.Orange, 800, 600))
                {
                    src1.Write(tempFile1, MagickFormat.Jpeg);
                }

                var info1 = new MediaFileInfo(tempFile1);
                var helper1 = new ImageHelper(info1);
                Assert.True(info1.IsWebImage);
                Assert.Equal(ImageSizeEnum.Small, info1.MaxSize);

                helper1.Dispose();
                Assert.Throws<ObjectDisposedException>(() => _ = helper1.ExifOrientation);
            }
            finally
            {
                if (File.Exists(tempFile1))
                    File.Delete(tempFile1);
            }
        }


        [Fact]
        public void ComparePerceptualDifference_ResizedCopy_HasLowDistance()
        {
            using var img1 = new MagickImage("plasma:fractal", 512, 512);
            using var small1 = img1.GetResizeInside(128, 128, noIncrease: false, useMaskBackground: false);

            var hash1 = img1.GetPerceptualHashSafe();
            var hash2 = ((MagickImage)small1).GetPerceptualHashSafe();

            Assert.NotNull(hash1);
            Assert.NotNull(hash2);
            Assert.True(Exts.ComparePerceptualDifference(hash1, hash2) < 10.0);
        }

    }

}
