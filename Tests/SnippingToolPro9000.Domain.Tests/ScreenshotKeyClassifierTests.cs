using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ScreenshotKeyClassifierTests
    {
        private static readonly KeyModifierState None = default;
        private static readonly KeyModifierState WinShift = new(false, true, false, true);

        [Fact]
        public void PrintScreen_Alone_SnipsWhenClaimed()
        {
            Assert.Equal(ScreenshotKeyAction.Snip, ScreenshotKeyClassifier.Classify(ScreenshotKeyClassifier.PrintScreenKey, None, true, false));
        }

        [Fact]
        public void PrintScreen_NotClaimed_StaysWithWindows()
        {
            Assert.Equal(ScreenshotKeyAction.None, ScreenshotKeyClassifier.Classify(ScreenshotKeyClassifier.PrintScreenKey, None, false, true));
        }

        [Theory]
        [InlineData(false, false, true, false)]
        [InlineData(false, false, false, true)]
        [InlineData(true, false, false, false)]
        [InlineData(false, true, false, false)]
        public void PrintScreen_WithModifier_StaysWithWindows(bool control, bool shift, bool alt, bool win)
        {
            var modifiers = new KeyModifierState(control, shift, alt, win);
            Assert.Equal(ScreenshotKeyAction.None, ScreenshotKeyClassifier.Classify(ScreenshotKeyClassifier.PrintScreenKey, modifiers, true, true));
        }

        [Fact]
        public void WinShiftS_Snips_WinShiftR_Records()
        {
            Assert.Equal(ScreenshotKeyAction.Snip, ScreenshotKeyClassifier.Classify(ScreenshotKeyClassifier.SKey, WinShift, false, true));
            Assert.Equal(ScreenshotKeyAction.Record, ScreenshotKeyClassifier.Classify(ScreenshotKeyClassifier.RKey, WinShift, false, true));
        }

        [Fact]
        public void WinShiftS_NotClaimed_StaysWithWindows()
        {
            Assert.Equal(ScreenshotKeyAction.None, ScreenshotKeyClassifier.Classify(ScreenshotKeyClassifier.SKey, WinShift, true, false));
        }

        [Theory]
        [InlineData(false, true, false, false)]
        [InlineData(false, false, false, true)]
        [InlineData(true, true, false, true)]
        [InlineData(false, true, true, true)]
        public void OtherChordsWithS_StayWithWindows(bool control, bool shift, bool alt, bool win)
        {
            var modifiers = new KeyModifierState(control, shift, alt, win);
            Assert.Equal(ScreenshotKeyAction.None, ScreenshotKeyClassifier.Classify(ScreenshotKeyClassifier.SKey, modifiers, true, true));
        }

        [Fact]
        public void OtherKeyWithWinShift_StaysWithWindows()
        {
            Assert.Equal(ScreenshotKeyAction.None, ScreenshotKeyClassifier.Classify(0x41, WinShift, true, true));
        }
    }
}
