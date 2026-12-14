using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ScrollTargetSelectorTests
    {
        private static readonly WindowInfo TopLevel = new(1, "Browser", new PixelRect(0, 0, 1200, 900));
        private static readonly WindowInfo Page = new(2, string.Empty, new PixelRect(0, 100, 1200, 800));
        private static readonly WindowInfo Button = new(3, string.Empty, new PixelRect(10, 110, 40, 24));

        [Fact]
        public void PicksTheInnermostWindowBigEnoughToScroll()
        {
            Assert.Equal(2, ScrollTargetSelector.Select(new[] { TopLevel, Page, Button }).Handle);
        }

        [Fact]
        public void FallsBackToTheTopLevelWindow()
        {
            Assert.Equal(1, ScrollTargetSelector.Select(new[] { TopLevel }).Handle);
            Assert.Equal(1, ScrollTargetSelector.Select(new[] { TopLevel, Button }).Handle);
        }

        [Fact]
        public void RejectsAnEmptyChain()
        {
            Assert.Throws<ArgumentException>(() => ScrollTargetSelector.Select(Array.Empty<WindowInfo>()));
        }
    }
}
