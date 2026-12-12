using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SnippingToolPro9000.Platform.Imaging
{
    /// <summary>
    /// Writes bitmaps to disk choosing the encoder from the file extension.
    /// </summary>
    public sealed class ImageFileWriter
    {
        public const string SaveFilter = "PNG|*.png|JPEG|*.jpg;*.jpeg|GIF|*.gif|BMP|*.bmp|TIFF|*.tif;*.tiff";

        public void Save(BitmapSource image, string path)
        {
            ArgumentNullException.ThrowIfNull(image);
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var encoder = CreateEncoder(Path.GetExtension(path));
            var frame = encoder is PngBitmapEncoder or TiffBitmapEncoder or GifBitmapEncoder ? image : Flatten(image);
            encoder.Frames.Add(BitmapFrame.Create(frame));
            using var stream = File.Create(path);
            encoder.Save(stream);
        }

        public byte[] EncodePng(BitmapSource image)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var stream = new MemoryStream();
            encoder.Save(stream);
            return stream.ToArray();
        }

        private static BitmapEncoder CreateEncoder(string extension) => extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => new JpegBitmapEncoder { QualityLevel = 95 },
            ".gif" => new GifBitmapEncoder(),
            ".bmp" => new BmpBitmapEncoder(),
            ".tif" or ".tiff" => new TiffBitmapEncoder(),
            _ => new PngBitmapEncoder(),
        };

        /// <summary>
        /// JPEG and BMP have no alpha channel, so transparent freeform corners are composited onto white.
        /// </summary>
        private static BitmapSource Flatten(BitmapSource image)
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                var rect = new System.Windows.Rect(0, 0, image.PixelWidth, image.PixelHeight);
                dc.DrawRectangle(Brushes.White, null, rect);
                dc.DrawImage(image, rect);
            }

            return new FormatConvertedBitmap(SnipImageBuilder.Render(visual, image.PixelWidth, image.PixelHeight), PixelFormats.Bgr24, null, 0);
        }
    }
}
