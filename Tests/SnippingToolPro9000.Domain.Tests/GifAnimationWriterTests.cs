using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class GifAnimationWriterTests
    {
        // A 1x1 GIF with a two-entry global color table, the shape WPF's encoder writes for each frame.
        private static readonly byte[] OnePixelGif =
        {
            0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00,
            0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00,
            0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00,
            0x02, 0x02, 0x44, 0x01, 0x00,
            0x3B,
        };

        [Fact]
        public void Combine_WritesLoopingAnimationWithDelays()
        {
            var gif = GifAnimationWriter.Combine(new[] { OnePixelGif, OnePixelGif }, 12);

            Assert.Equal("GIF89a"u8.ToArray(), gif[..6]);
            Assert.Equal(new byte[] { 1, 0, 1, 0 }, gif[6..10]);
            Assert.Equal("NETSCAPE2.0"u8.ToArray(), gif[16..27]);

            // Header (13) + loop block (19) + two frames of GCE (8) + descriptor (10) + table (6) + data (5) + trailer.
            Assert.Equal(13 + 19 + (2 * 29) + 1, gif.Length);
            Assert.Equal(0x21, gif[32]);
            Assert.Equal(0xF9, gif[33]);
            Assert.Equal(12, gif[36]);
            Assert.Equal(0x2C, gif[40]);
            Assert.Equal(0x3B, gif[^1]);
        }

        [Fact]
        public void Combine_PromotesGlobalColorTableToLocal()
        {
            var gif = GifAnimationWriter.Combine(new[] { OnePixelGif }, 10);

            Assert.Equal(0x80, gif[49]);
            Assert.Equal(new byte[] { 0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00 }, gif[50..56]);
        }

        [Fact]
        public void Combine_ClampsDelayToTheGifMinimum()
        {
            var gif = GifAnimationWriter.Combine(new[] { OnePixelGif }, 0);

            Assert.Equal(2, gif[36]);
        }

        [Fact]
        public void Combine_RejectsEmptyAndInvalidInput()
        {
            Assert.Throws<ArgumentException>(() => GifAnimationWriter.Combine(Array.Empty<byte[]>(), 10));
            Assert.Throws<FormatException>(() => GifAnimationWriter.Combine(new[] { new byte[] { 1, 2, 3 } }, 10));
        }
    }
}
