using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Builds one tall image from successive captures of a window as it scrolls down.
    /// </summary>
    /// <remarks>
    /// Each new frame contributes only the rows it revealed. The first frame's fixed header and the last frame's fixed
    /// footer appear once, at the top and bottom of the result.
    /// </remarks>
    public sealed class ScrollStitcher
    {
        /// <summary>Default height, in pixels, at which a scrolling capture stops (an endless feed would never end).</summary>
        public const int DefaultMaxHeight = 20000;

        private readonly List<(PixelFrame Frame, int Start, int Count)> _segments = new();
        private readonly int _maxHeight;
        private PixelFrame _last;

        // Rows of _last above this one are already in the result (or are covered by rows that are).
        private int _emittedUntil;
        private int _segmentsHeight;

        public ScrollStitcher(PixelFrame first, int maxHeight = DefaultMaxHeight)
        {
            ArgumentNullException.ThrowIfNull(first);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxHeight);
            _last = first;
            _maxHeight = maxHeight;
        }

        public int Width => _last.Width;

        /// <summary>Height of the image <see cref="Build"/> would return now.</summary>
        public int Height => _segmentsHeight + (_last.Height - _emittedUntil);

        /// <summary>True once the image has reached the maximum height; stop scrolling.</summary>
        public bool IsFull => Height >= _maxHeight;

        /// <summary>
        /// Adds the next capture. When it does not line up with the previous one (<see cref="ScrollMatchKind.Unchanged"/>
        /// or <see cref="ScrollMatchKind.NoMatch"/>) it is ignored and scrolling should stop.
        /// </summary>
        public ScrollMatch Add(PixelFrame next)
        {
            ArgumentNullException.ThrowIfNull(next);
            var match = ScrollOffsetFinder.Find(_last, next);
            if (match.Kind != ScrollMatchKind.Scrolled)
            {
                return match;
            }

            // Rows of the previous frame down to the band's bottom are final; anything below is footer, or content the
            // next frame shows again.
            var end = Math.Max(_emittedUntil, match.Bottom);
            if (match.Bottom > _emittedUntil)
            {
                _segments.Add((_last, _emittedUntil, match.Bottom - _emittedUntil));
                _segmentsHeight += match.Bottom - _emittedUntil;
            }

            // Row r of the new frame shows what row r + offset of the previous one did.
            _emittedUntil = Math.Max(match.Top, end - match.Offset);
            _last = next;
            return match;
        }

        /// <summary>The stitched image: everything added so far plus the last frame's remaining rows.</summary>
        public PixelFrame Build()
        {
            var segments = _segments.Append((Frame: _last, Start: _emittedUntil, Count: _last.Height - _emittedUntil)).Where(s => s.Count > 0).ToList();
            var stride = _last.Stride;
            var pixels = new byte[stride * segments.Sum(s => s.Count)];
            var offset = 0;
            foreach (var (frame, start, count) in segments)
            {
                Buffer.BlockCopy(frame.Pixels, start * stride, pixels, offset, count * stride);
                offset += count * stride;
            }

            return new PixelFrame(Width, pixels.Length / stride, pixels);
        }
    }
}
