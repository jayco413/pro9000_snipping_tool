using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Tests
{
    /// <summary>
    /// Renders synthetic captures of a window scrolled through a tall page, for the scrolling-capture tests.
    /// </summary>
    internal sealed class ScrollFrames
    {
        private const uint White = 0xFFFFFFFF;
        private const int ScrollbarWidth = 8;
        private const int ScrollbarGap = 2;
        private const int SidebarWidth = 16;

        public ScrollFrames(int width, int pageHeight, int header, int band, int footer)
        {
            Width = width;
            PageHeight = pageHeight;
            Header = header;
            Band = band;
            Footer = footer;
        }

        public int Width { get; }

        public int PageHeight { get; }

        public int Header { get; }

        public int Band { get; }

        public int Footer { get; }

        public int FrameHeight => Header + Band + Footer;

        public int MaxScroll => PageHeight - Band;

        /// <summary>Which page rows are blank (one colour); by default every seventh row.</summary>
        public Func<int, bool> IsBlankRow { get; init; } = y => y % 7 == 3;

        /// <summary>Draws a scrollbar whose thumb moves with the scroll position at the right edge.</summary>
        public bool Scrollbar { get; init; }

        /// <summary>Draws a static panel at the left edge that does not scroll.</summary>
        public bool Sidebar { get; init; }

        /// <summary>Overrides how page pixels are drawn (x, page row).</summary>
        public Func<int, int, uint>? Pixel { get; init; }

        /// <summary>The footer's first rows are one plain colour, like the background of a fixed bar.</summary>
        public int PlainFooterRows { get; init; }

        /// <summary>Changes the page's pixels, to make captures of unrelated content.</summary>
        public int Seed { get; init; }

        /// <summary>The window as it looks scrolled down by <paramref name="scrollY"/> page rows.</summary>
        public PixelFrame At(int scrollY)
        {
            scrollY = Math.Clamp(scrollY, 0, MaxScroll);
            var pixels = new uint[Width * FrameHeight];
            var thumbHeight = Math.Max(10, Band * Band / PageHeight);
            var thumbTop = Header + (scrollY * (Band - thumbHeight) / Math.Max(1, MaxScroll));
            for (var y = 0; y < FrameHeight; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    uint pixel;
                    if (y < Header)
                    {
                        pixel = Noise(x, y, 1001);
                    }
                    else if (y >= Header + Band)
                    {
                        pixel = y < Header + Band + PlainFooterRows ? 0xFF333333u : Noise(x, y, 2002);
                    }
                    else if (Scrollbar && x >= Width - ScrollbarWidth)
                    {
                        pixel = y >= thumbTop && y < thumbTop + thumbHeight ? 0xFF404040u : 0xFFE0E0E0u;
                    }
                    else if (Scrollbar && x >= Width - ScrollbarWidth - ScrollbarGap)
                    {
                        pixel = White;
                    }
                    else if (Sidebar && x < SidebarWidth)
                    {
                        pixel = Noise(x, y, 3003);
                    }
                    else
                    {
                        pixel = PagePixel(x, scrollY + y - Header);
                    }

                    pixels[(y * Width) + x] = pixel;
                }
            }

            return ToFrame(Width, FrameHeight, pixels);
        }

        /// <summary>What a perfect stitch looks like: header, the whole page, footer (plain frames only).</summary>
        public PixelFrame Expected()
        {
            var height = Header + PageHeight + Footer;
            var pixels = new uint[Width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    pixels[(y * Width) + x] = y < Header ? Noise(x, y, 1001)
                        : y >= Header + PageHeight ? Noise(x, y - PageHeight + Band, 2002)
                        : PagePixel(x, y - Header);
                }
            }

            return ToFrame(Width, height, pixels);
        }

        /// <summary>One page row, as stitched content columns (skipping any sidebar and scrollbar).</summary>
        public uint[] PageRow(int pageY, int left, int right) =>
            Enumerable.Range(left, right - left).Select(x => PagePixel(x, pageY)).ToArray();

        public static uint[] RowOf(PixelFrame frame, int y, int left, int right) =>
            Enumerable.Range(left, right - left).Select(x => BitConverter.ToUInt32(frame.Pixels, (y * frame.Stride) + (x * 4))).ToArray();

        private uint PagePixel(int x, int y) => IsBlankRow(y) ? White : Pixel?.Invoke(x, y) ?? Noise(x, y, 4004 + Seed);

        public static uint Noise(int x, int y, int salt)
        {
            unchecked
            {
                var h = (uint)((x * 73856093) ^ (y * 19349663) ^ (salt * 83492791));
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return 0xFF000000 | (h & 0x00FFFFFF);
            }
        }

        private static PixelFrame ToFrame(int width, int height, uint[] pixels)
        {
            var bytes = new byte[pixels.Length * 4];
            Buffer.BlockCopy(pixels, 0, bytes, 0, bytes.Length);
            return new PixelFrame(width, height, bytes);
        }
    }
}
