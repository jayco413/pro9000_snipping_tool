using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ScrollOffsetFinderTests
    {
        [Fact]
        public void IdenticalFrames_AreUnchanged()
        {
            var frames = new ScrollFrames(60, 600, 20, 150, 10);

            Assert.Equal(ScrollMatchKind.Unchanged, ScrollOffsetFinder.Find(frames.At(100), frames.At(100)).Kind);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(37)]
        [InlineData(120)]
        public void ScrolledContent_ReportsOffsetAndFixedHeaderAndFooter(int offset)
        {
            var frames = new ScrollFrames(60, 600, 20, 150, 10);

            var match = ScrollOffsetFinder.Find(frames.At(50), frames.At(50 + offset));

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.Equal(offset, match.Offset);
            // A content row at the edge that fits neither split may go either way; that does not change the stitch.
            Assert.InRange(match.Top, 20, 21);
            Assert.InRange(match.Bottom, 169, 170);
        }

        [Fact]
        public void ARowThatRedrawsInTheHeader_DoesNotStopTheHeaderBeingFixed()
        {
            // Like a browser tab that redraws while the page scrolls: one header row differs between the frames.
            var frames = new ScrollFrames(80, 1200, 20, 200, 10) { Sidebar = true };
            var newer = Redraw(frames.At(390), 0);

            var match = ScrollOffsetFinder.Find(frames.At(300), newer);

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.Equal(90, match.Offset);
            Assert.Equal(20, match.Top);
        }

        [Fact]
        public void PlainRowsOfAFixedFooter_StayInTheFooter()
        {
            // A solid bar looks the same at any offset; it must not be taken for scrolling content.
            var frames = new ScrollFrames(60, 600, 20, 150, 16) { PlainFooterRows = 12 };

            var match = ScrollOffsetFinder.Find(frames.At(50), frames.At(110));

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.InRange(match.Bottom, 169, 170);
        }

        [Fact]
        public void AFractionalScroll_StillLinesUp()
        {
            // A browser scrolled 90.5 rows: it drew some elements at 90 and others at 91, in blocks of rows.
            var frames = new ScrollFrames(60, 1200, 20, 200, 10);
            var at90 = frames.At(390);
            var at91 = frames.At(391);
            var pixels = (byte[])at90.Pixels.Clone();
            for (var y = 20; y < 220; y++)
            {
                if ((y / 12) % 2 == 1)
                {
                    Buffer.BlockCopy(at91.Pixels, y * at91.Stride, pixels, y * at91.Stride, at91.Stride);
                }
            }

            var match = ScrollOffsetFinder.Find(frames.At(300), new PixelFrame(60, at90.Height, pixels));

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.InRange(match.Offset, 90, 91);
        }

        [Fact]
        public void ASliverOfOverlap_IsNotAMatch()
        {
            // 140 of 150 band rows moved: 10 shared rows are too few to trust (look-alike rows line up by chance).
            var frames = new ScrollFrames(60, 600, 20, 150, 10);

            var match = ScrollOffsetFinder.Find(frames.At(50), frames.At(190));

            Assert.Equal(ScrollMatchKind.NoMatch, match.Kind);
        }

        [Fact]
        public void TheSmallestTrustedOverlap_StillMatches()
        {
            var frames = new ScrollFrames(60, 600, 20, 150, 10);
            // Two rows inside the limit: where the band ends is only certain to a row (see above).
            var offset = 150 - 2 - Math.Max(ScrollOffsetFinder.MinOverlapRows, (int)Math.Ceiling(150 * ScrollOffsetFinder.MinOverlapShare));

            var match = ScrollOffsetFinder.Find(frames.At(50), frames.At(50 + offset));

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.Equal(offset, match.Offset);
        }

        [Fact]
        public void MovingScrollbarThumbAndStaticSidebar_DoNotSpoilTheMatch()
        {
            var frames = new ScrollFrames(80, 1200, 20, 200, 10) { Scrollbar = true, Sidebar = true };

            var match = ScrollOffsetFinder.Find(frames.At(300), frames.At(390));

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.Equal(90, match.Offset);
        }

        [Fact]
        public void ColumnsThatNeverChange_DoNotHideTheColumnsThatTellRowsApart()
        {
            // Like lines of text that all start with the same words: a unique line number, then identical columns,
            // then a tail that repeats every 17 rows. The tail alone lines up at several offsets; the number does not.
            var frames = new ScrollFrames(60, 1200, 20, 200, 10)
            {
                IsBlankRow = _ => false,
                Pixel = (x, y) => x < 10 ? ScrollFrames.Noise(x, y, 1) : x < 20 ? ScrollFrames.Noise(x, 0, 2) : ScrollFrames.Noise(x, y % 17, 3),
            };

            var match = ScrollOffsetFinder.Find(frames.At(100), frames.At(140));

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.Equal(40, match.Offset);
        }

        [Fact]
        public void UnrelatedContent_IsNoMatch()
        {
            var before = new ScrollFrames(60, 600, 20, 150, 10).At(0);
            var after = new ScrollFrames(60, 600, 20, 150, 10) { Seed = 1 }.At(0);

            Assert.Equal(ScrollMatchKind.NoMatch, ScrollOffsetFinder.Find(before, after).Kind);
        }

        [Fact]
        public void ScrollingFurtherThanTheVisibleArea_IsNoMatch()
        {
            var frames = new ScrollFrames(60, 1000, 20, 150, 10);

            Assert.Equal(ScrollMatchKind.NoMatch, ScrollOffsetFinder.Find(frames.At(0), frames.At(400)).Kind);
        }

        [Fact]
        public void FramesOfDifferentSizes_AreRejected()
        {
            var small = new ScrollFrames(60, 600, 20, 150, 10).At(0);
            var large = new ScrollFrames(61, 600, 20, 150, 10).At(0);

            Assert.Throws<ArgumentException>(() => ScrollOffsetFinder.Find(small, large));
        }

        private static PixelFrame Redraw(PixelFrame frame, int row)
        {
            var pixels = (byte[])frame.Pixels.Clone();
            for (var i = row * frame.Stride; i < (row + 1) * frame.Stride; i += 4)
            {
                pixels[i] ^= 0x5A;
            }

            return new PixelFrame(frame.Width, frame.Height, pixels);
        }
    }
}
