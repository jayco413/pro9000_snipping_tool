using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Tests
{
    public class PixelRectTests
    {
        [Fact]
        public void FromCorners_NormalizesAnyDragDirection()
        {
            var rect = PixelRect.FromCorners(new PixelPoint(300, 400), new PixelPoint(100, 150));

            Assert.Equal(new PixelRect(100, 150, 200, 250), rect);
        }

        [Fact]
        public void Constructor_ClampsNegativeSizesToZero()
        {
            var rect = new PixelRect(5, 5, -10, -1);

            Assert.True(rect.IsEmpty);
            Assert.Equal(0, rect.Width);
            Assert.Equal(0, rect.Height);
        }

        [Fact]
        public void Bounding_CoversAllPoints_AndIsEmptyForNoPoints()
        {
            var rect = PixelRect.Bounding(new[] { new PixelPoint(10, 40), new PixelPoint(-5, 20), new PixelPoint(30, 0) });

            Assert.Equal(new PixelRect(-5, 0, 35, 40), rect);
            Assert.True(PixelRect.Bounding(Array.Empty<PixelPoint>()).IsEmpty);
        }

        [Fact]
        public void Contains_IncludesTopLeftAndExcludesBottomRight()
        {
            var rect = new PixelRect(0, 0, 10, 10);

            Assert.True(rect.Contains(new PixelPoint(0, 0)));
            Assert.True(rect.Contains(new PixelPoint(9, 9)));
            Assert.False(rect.Contains(new PixelPoint(10, 5)));
        }

        [Fact]
        public void Intersect_ReturnsOverlap_OrEmptyWhenDisjoint()
        {
            var a = new PixelRect(0, 0, 100, 100);

            Assert.Equal(new PixelRect(50, 60, 50, 40), a.Intersect(new PixelRect(50, 60, 200, 200)));
            Assert.True(a.Intersect(new PixelRect(100, 0, 10, 10)).IsEmpty);
        }

        [Fact]
        public void OffsetAndToEvenSize_KeepPositionAndRoundSizeDown()
        {
            var rect = new PixelRect(1920, 0, 801, 503).Offset(-1920, 10).ToEvenSize();

            Assert.Equal(new PixelRect(0, 10, 800, 502), rect);
        }
    }
}
