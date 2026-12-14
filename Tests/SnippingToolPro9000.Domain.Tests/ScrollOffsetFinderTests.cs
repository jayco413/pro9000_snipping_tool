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
            Assert.Equal(20, match.Top);
            Assert.Equal(170, match.Bottom);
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
            var offset = 150 - Math.Max(ScrollOffsetFinder.MinOverlapRows, (int)Math.Ceiling(150 * ScrollOffsetFinder.MinOverlapShare));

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
    }
}
