using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ScrollStitcherTests
    {
        [Theory]
        [InlineData(73)]
        [InlineData(149)]
        [InlineData(10)]
        public void ScrollingToTheEnd_RebuildsHeaderWholePageAndFooter(int step)
        {
            var frames = new ScrollFrames(60, 1000, 30, 200, 20);

            var result = Stitch(frames, step);

            Assert.True(result.SamePixels(frames.Expected()));
        }

        [Fact]
        public void BlankRowsAtTheEdgesOfTheVisibleArea_DoNotBreakContinuity()
        {
            // Every frame's scrolling area starts with blank rows, which look like part of a fixed header.
            var frames = new ScrollFrames(60, 1000, 30, 200, 20) { IsBlankRow = y => y % 73 < 5 };

            var result = Stitch(frames, 73);

            Assert.True(result.SamePixels(frames.Expected()));
        }

        [Fact]
        public void WithScrollbarAndSidebar_PageContentIsContinuous()
        {
            var frames = new ScrollFrames(80, 900, 30, 200, 20) { Scrollbar = true, Sidebar = true };
            var (left, right) = (16, 70);

            var result = Stitch(frames, 90);

            Assert.Equal(30 + 900 + 20, result.Height);
            for (var pageY = 0; pageY < 900; pageY++)
            {
                Assert.Equal(frames.PageRow(pageY, left, right), ScrollFrames.RowOf(result, 30 + pageY, left, right));
            }
        }

        [Fact]
        public void UnchangedFrame_IsIgnoredAndTheResultIsTheFirstFrame()
        {
            var frames = new ScrollFrames(60, 600, 20, 150, 10);
            var stitcher = new ScrollStitcher(frames.At(0));

            Assert.Equal(ScrollMatchKind.Unchanged, stitcher.Add(frames.At(0)).Kind);
            Assert.True(stitcher.Build().SamePixels(frames.At(0)));
        }

        [Fact]
        public void UnmatchedFrame_IsIgnored()
        {
            var frames = new ScrollFrames(60, 600, 20, 150, 10);
            var stitcher = new ScrollStitcher(frames.At(0));

            Assert.Equal(ScrollMatchKind.NoMatch, stitcher.Add(new ScrollFrames(60, 600, 20, 150, 10) { Seed = 1 }.At(0)).Kind);
            Assert.True(stitcher.Build().SamePixels(frames.At(0)));
        }

        [Fact]
        public void Height_TracksTheImageAndIsFullStopsAtTheLimit()
        {
            var frames = new ScrollFrames(60, 2000, 20, 150, 10);
            var stitcher = new ScrollStitcher(frames.At(0), maxHeight: 400);

            Assert.Equal(180, stitcher.Height);
            stitcher.Add(frames.At(100));
            Assert.Equal(280, stitcher.Height);
            Assert.False(stitcher.IsFull);
            stitcher.Add(frames.At(200));
            Assert.Equal(380, stitcher.Height);
            stitcher.Add(frames.At(300));
            Assert.True(stitcher.IsFull);
            Assert.Equal(stitcher.Height, stitcher.Build().Height);
        }

        private static PixelFrame Stitch(ScrollFrames frames, int step)
        {
            var stitcher = new ScrollStitcher(frames.At(0));
            for (var y = step; ; y += step)
            {
                if (stitcher.Add(frames.At(y)).Kind != ScrollMatchKind.Scrolled)
                {
                    break;
                }
            }

            return stitcher.Build();
        }
    }
}
