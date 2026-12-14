namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// A 32-bit BGRA image held as raw pixels, rows packed with no padding (stride is <see cref="Width"/> × 4).
    /// </summary>
    public sealed class PixelFrame
    {
        public const int BytesPerPixel = 4;

        public PixelFrame(int width, int height, byte[] pixels)
        {
            ArgumentNullException.ThrowIfNull(pixels);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
            if (pixels.Length != width * height * BytesPerPixel)
            {
                throw new ArgumentException($"Expected {width * height * BytesPerPixel} bytes for {width}×{height} BGRA, got {pixels.Length}.", nameof(pixels));
            }

            Width = width;
            Height = height;
            Pixels = pixels;
        }

        public int Width { get; }

        public int Height { get; }

        public byte[] Pixels { get; }

        public int Stride => Width * BytesPerPixel;

        /// <summary>The bytes of one row.</summary>
        public ReadOnlySpan<byte> Row(int y) => Pixels.AsSpan(y * Stride, Stride);

        /// <summary>True when both frames are the same size and every pixel matches.</summary>
        public bool SamePixels(PixelFrame other)
        {
            ArgumentNullException.ThrowIfNull(other);
            return Width == other.Width && Height == other.Height && Pixels.AsSpan().SequenceEqual(other.Pixels);
        }
    }
}
