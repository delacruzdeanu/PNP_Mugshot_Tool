using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace PNP_Mugshot.Utils
{
    public static class ImageUtils
    {
        public static Bitmap ResizeTo(Bitmap source, int width, int height)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var dest = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            dest.SetResolution(source.HorizontalResolution, source.VerticalResolution);

            using (var g = Graphics.FromImage(dest))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                using (var attrs = new ImageAttributes())
                {
                    attrs.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(source,
                        new Rectangle(0, 0, width, height),
                        0, 0, source.Width, source.Height,
                        GraphicsUnit.Pixel, attrs);
                }
            }

            return dest;
        }

        /// <summary>
        /// Center-crops the source to a 5:7 portrait aspect ratio.
        /// </summary>
        public static Bitmap CropToPortrait(Bitmap source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            double ratio = Constants.PortraitAspectRatio;

            int targetWidth = (int)(source.Height * ratio);
            int targetHeight = source.Height;

            if (targetWidth > source.Width)
            {
                targetWidth = source.Width;
                targetHeight = (int)(source.Width / ratio);
            }

            int xOffset = Math.Max(0, (source.Width - targetWidth) / 2);
            int yOffset = Math.Max(0, (source.Height - targetHeight) / 2);

            var cropRect = new Rectangle(xOffset, yOffset, targetWidth, targetHeight);
            return source.Clone(cropRect, source.PixelFormat);
        }

        public static Bitmap Rotate90(Bitmap source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var rotated = (Bitmap)source.Clone();
            rotated.RotateFlip(RotateFlipType.Rotate90FlipNone);
            return rotated;
        }

        public static Bitmap FlipHorizontal(Bitmap source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var flipped = (Bitmap)source.Clone();
            flipped.RotateFlip(RotateFlipType.RotateNoneFlipX);
            return flipped;
        }

        public static Bitmap FlipVertical(Bitmap source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var flipped = (Bitmap)source.Clone();
            flipped.RotateFlip(RotateFlipType.RotateNoneFlipY);
            return flipped;
        }

        public static Bitmap CropRectangle(Bitmap source, Rectangle rect)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            rect.Intersect(new Rectangle(0, 0, source.Width, source.Height));

            if (rect.Width <= 0 || rect.Height <= 0)
                throw new ArgumentException("Crop rectangle has no area after intersection with image bounds.");

            return source.Clone(rect, source.PixelFormat);
        }
    }
}
