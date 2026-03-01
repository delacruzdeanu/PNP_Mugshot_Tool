using System;
using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PNP_Mugshot.Utils;

namespace PNP_Mugshot.Tests
{
    [TestClass]
    public class ImageUtilsTests
    {
        [TestMethod]
        public void ResizeTo_ProducesCorrectDimensions()
        {
            using (var source = new Bitmap(200, 300))
            using (var result = ImageUtils.ResizeTo(source, 115, 150))
            {
                Assert.AreEqual(115, result.Width);
                Assert.AreEqual(150, result.Height);
            }
        }

        [TestMethod]
        public void CropToPortrait_ProducesPortraitAspect()
        {
            using (var source = new Bitmap(640, 480))
            using (var result = ImageUtils.CropToPortrait(source))
            {
                double aspect = (double)result.Width / result.Height;
                Assert.IsTrue(Math.Abs(aspect - Constants.PortraitAspectRatio) < 0.02,
                    $"Expected ~{Constants.PortraitAspectRatio:F3} aspect ratio, got {aspect:F3}");
            }
        }

        [TestMethod]
        public void Rotate90_SwapsDimensions()
        {
            using (var source = new Bitmap(100, 200))
            using (var result = ImageUtils.Rotate90(source))
            {
                Assert.AreEqual(200, result.Width);
                Assert.AreEqual(100, result.Height);
            }
        }

        [TestMethod]
        public void FlipHorizontal_PreservesDimensions()
        {
            using (var source = new Bitmap(100, 200))
            using (var result = ImageUtils.FlipHorizontal(source))
            {
                Assert.AreEqual(100, result.Width);
                Assert.AreEqual(200, result.Height);
            }
        }

        [TestMethod]
        public void FlipVertical_PreservesDimensions()
        {
            using (var source = new Bitmap(100, 200))
            using (var result = ImageUtils.FlipVertical(source))
            {
                Assert.AreEqual(100, result.Width);
                Assert.AreEqual(200, result.Height);
            }
        }

        [TestMethod]
        public void CropRectangle_ProducesCorrectSize()
        {
            using (var source = new Bitmap(200, 200))
            using (var result = ImageUtils.CropRectangle(source, new Rectangle(10, 10, 50, 80)))
            {
                Assert.AreEqual(50, result.Width);
                Assert.AreEqual(80, result.Height);
            }
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentNullException))]
        public void ResizeTo_NullSource_Throws()
        {
            ImageUtils.ResizeTo(null, 10, 10);
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void CropRectangle_EmptyRect_Throws()
        {
            using (var source = new Bitmap(10, 10))
            {
                ImageUtils.CropRectangle(source, new Rectangle(20, 20, 5, 5));
            }
        }
    }
}
