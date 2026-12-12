using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Domain.Models;
using OcrWord = SnippingToolPro9000.Domain.Models.OcrWord;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace SnippingToolPro9000.Platform.Ocr
{
    /// <summary>
    /// On-device text recognition using the Windows OCR engine for the user's profile languages.
    /// </summary>
    public sealed class OcrService
    {
        private const int SmallImageThreshold = 1200;

        public bool IsAvailable => OcrEngine.AvailableRecognizerLanguages.Count > 0;

        /// <summary>
        /// Recognizes words in the image. Bounds are returned in the image's own pixel coordinates.
        /// </summary>
        public async Task<IReadOnlyList<OcrWord>> RecognizeAsync(BitmapSource image, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(image);
            var engine = OcrEngine.TryCreateFromUserProfileLanguages()
                ?? throw new InvalidOperationException("No OCR language is installed. Add a language with OCR support in Windows Settings > Time & language.");

            // The Windows OCR engine misses small text; upscaling small snips noticeably improves accuracy.
            var maxSide = Math.Max(image.PixelWidth, image.PixelHeight);
            var scale = maxSide < SmallImageThreshold ? Math.Min(3.0, (double)OcrEngine.MaxImageDimension / maxSide) : 1.0;
            if (maxSide * scale > OcrEngine.MaxImageDimension)
            {
                scale = (double)OcrEngine.MaxImageDimension / maxSide;
            }

            BitmapSource source = Math.Abs(scale - 1.0) < 0.01 ? image : new TransformedBitmap(image, new System.Windows.Media.ScaleTransform(scale, scale));
            using var softwareBitmap = await ToSoftwareBitmapAsync(source);
            cancellationToken.ThrowIfCancellationRequested();
            var result = await engine.RecognizeAsync(softwareBitmap);
            var words = new List<OcrWord>();
            for (var lineIndex = 0; lineIndex < result.Lines.Count; lineIndex++)
            {
                foreach (var word in result.Lines[lineIndex].Words)
                {
                    var r = word.BoundingRect;
                    words.Add(new OcrWord(
                        word.Text,
                        new PixelRect((int)Math.Floor(r.X / scale), (int)Math.Floor(r.Y / scale), (int)Math.Ceiling(r.Width / scale), (int)Math.Ceiling(r.Height / scale)),
                        lineIndex));
                }
            }

            return words;
        }

        private static async Task<SoftwareBitmap> ToSoftwareBitmapAsync(BitmapSource source)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(source));
            using var memory = new MemoryStream();
            encoder.Save(memory);
            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(memory.ToArray().AsBuffer());
            stream.Seek(0);
            var decoder = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
            return await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
        }
    }
}
