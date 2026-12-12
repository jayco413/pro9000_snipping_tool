using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class TabStripLayoutTests
    {
        [Theory]
        [InlineData(1000, 2, 240, false)]
        [InlineData(1000, 5, 200, false)]
        [InlineData(1000, 10, 100, false)]
        [InlineData(1000, 20, 90, true)]
        [InlineData(1000, 0, 240, false)]
        [InlineData(0, 3, 240, false)]
        public void Fit_SharesSpaceBetweenMinAndMax(double available, int count, double expectedWidth, bool expectedOverflow)
        {
            var (width, overflows) = TabStripLayout.Fit(available, count, 90, 240);
            Assert.Equal(expectedWidth, width);
            Assert.Equal(expectedOverflow, overflows);
        }

        [Theory]
        [InlineData(-20, 0)]
        [InlineData(0, 0)]
        [InlineData(99, 0)]
        [InlineData(100, 1)]
        [InlineData(240, 2)]
        [InlineData(5000, 3)]
        public void IndexAt_ClampsToTabs(double x, int expected)
        {
            Assert.Equal(expected, TabStripLayout.IndexAt(x, 100, 4));
        }

        [Fact]
        public void IndexAt_NoTabs_IsZero()
        {
            Assert.Equal(0, TabStripLayout.IndexAt(50, 100, 0));
            Assert.Equal(0, TabStripLayout.IndexAt(50, 0, 3));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(40, 0)]
        [InlineData(60, 1)]
        [InlineData(240, 2)]
        [InlineData(260, 3)]
        [InlineData(5000, 3)]
        [InlineData(-30, 0)]
        public void InsertionIndexAt_RoundsToNearestSlotBoundary(double x, int expected)
        {
            Assert.Equal(expected, TabStripLayout.InsertionIndexAt(x, 100, 3));
        }

        [Fact]
        public void InsertionIndexAt_NoTabs_IsZero()
        {
            Assert.Equal(0, TabStripLayout.InsertionIndexAt(50, 100, 0));
        }
    }
}
