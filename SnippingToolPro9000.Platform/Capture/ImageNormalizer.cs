using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SnippingToolPro9000.Platform.Capture
{
    /// <summary>
    /// Rewraps bitmaps as 96-DPI Bgra32 so one image pixel is exactly one WPF unit everywhere in the editor.
    /// </summary>
    public static class ImageNormalizer
    {
        public static BitmapSource To96Dpi(BitmapSource source)
        {
            ArgumentNullException.ThrowIfNull(source);
            BitmapSource bgra = source.Format == PixelFormats.Bgra32 ? source : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            if (Math.Abs(bgra.DpiX - 96) < 0.01 && Math.Abs(bgra.DpiY - 96) < 0.01 && bgra.IsFrozen)
            {
                return bgra;
            }

            var stride = bgra.PixelWidth * 4;
            var pixels = new byte[stride * bgra.PixelHeight];
            bgra.CopyPixels(pixels, stride, 0);
            var result = BitmapSource.Create(bgra.PixelWidth, bgra.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            result.Freeze();
            return result;
        }

        /// <summary>
        /// Loads an image file fully into memory (no file lock) as a normalized bitmap.
        /// </summary>
        public static BitmapSource LoadFile(string path)
        {
            using var stream = File.OpenRead(path);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            return To96Dpi(decoder.Frames[0]);
        }
    }
}
