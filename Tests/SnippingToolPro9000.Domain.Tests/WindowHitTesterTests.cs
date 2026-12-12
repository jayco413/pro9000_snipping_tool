using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class WindowHitTesterTests
    {
        private static readonly WindowInfo[] Windows =
        {
            new(1, "Minimized", new PixelRect(0, 0, 0, 0)),
            new(2, "Dialog", new PixelRect(100, 100, 200, 100)),
            new(3, "Browser", new PixelRect(0, 0, 1000, 800)),
        };

        [Fact]
        public void FindAt_ReturnsTopmostWindowUnderPoint()
        {
            Assert.Equal(2, WindowHitTester.FindAt(Windows, new PixelPoint(150, 150))?.Handle);
            Assert.Equal(3, WindowHitTester.FindAt(Windows, new PixelPoint(10, 10))?.Handle);
        }

        [Fact]
        public void FindAt_ReturnsNullOutsideEveryWindow()
        {
            Assert.Null(WindowHitTester.FindAt(Windows, new PixelPoint(5000, 5000)));
        }
    }
}
