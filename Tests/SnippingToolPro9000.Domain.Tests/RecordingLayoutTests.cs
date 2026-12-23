using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class RecordingLayoutTests
    {
        private static readonly PixelRect Monitor = new(0, 0, 1920, 1080);

        [Theory]
        [InlineData(CaptureMode.Rectangle, CaptureMode.Rectangle)]
        [InlineData(CaptureMode.Window, CaptureMode.Window)]
        [InlineData(CaptureMode.FullScreen, CaptureMode.FullScreen)]
        [InlineData(CaptureMode.Freeform, CaptureMode.Rectangle)]
        [InlineData(CaptureMode.Scrolling, CaptureMode.Rectangle)]
        public void NormalizeMode_KeepsRecordableModes_AndFallsBackToRectangle(CaptureMode mode, CaptureMode expected)
        {
            Assert.Equal(expected, RecordingLayout.NormalizeMode(mode));
            Assert.Equal(mode == expected, RecordingLayout.SupportsMode(mode));
        }

        [Fact]
        public void Modes_AreRectangleWindowFullScreen()
        {
            Assert.Equal(new[] { CaptureMode.Rectangle, CaptureMode.Window, CaptureMode.FullScreen }, RecordingLayout.Modes);
        }

        [Fact]
        public void Outline_GrowsTheRegionOnEverySide()
        {
            Assert.Equal(new PixelRect(97, 197, 306, 406), RecordingLayout.Outline(new PixelRect(100, 200, 300, 400), 3));
        }

        [Fact]
        public void MonitorFor_PicksTheMonitorShowingMostOfTheRegion()
        {
            var right = new PixelRect(1920, 0, 2560, 1440);
            var monitors = new[] { Monitor, right };

            Assert.Equal(right, RecordingLayout.MonitorFor(new PixelRect(1800, 100, 800, 600), monitors));
            Assert.Equal(Monitor, RecordingLayout.MonitorFor(new PixelRect(1500, 100, 500, 600), monitors));
        }

        [Fact]
        public void MonitorFor_OffScreenRegion_UsesTheNearestMonitor()
        {
            var right = new PixelRect(1920, 0, 2560, 1440);

            Assert.Equal(right, RecordingLayout.MonitorFor(new PixelRect(5000, 200, 100, 100), new[] { Monitor, right }));
        }

        [Fact]
        public void ToolbarPosition_GoesCenteredAboveTheRegion()
        {
            var point = RecordingLayout.ToolbarPosition(new PixelRect(500, 300, 600, 400), Monitor, 200, 40, 12);

            Assert.Equal(new PixelPoint(700, 248), point);
        }

        [Fact]
        public void ToolbarPosition_GoesBelow_WhenThereIsNoRoomAbove()
        {
            var point = RecordingLayout.ToolbarPosition(new PixelRect(500, 10, 600, 400), Monitor, 200, 40, 12);

            Assert.Equal(new PixelPoint(700, 422), point);
        }

        [Fact]
        public void ToolbarPosition_GoesInsideTheTop_ForAMaximizedWindow()
        {
            var point = RecordingLayout.ToolbarPosition(Monitor, Monitor, 200, 40, 12);

            Assert.Equal(new PixelPoint(860, 12), point);
        }

        [Fact]
        public void ToolbarPosition_StaysOnTheMonitorHorizontally()
        {
            var point = RecordingLayout.ToolbarPosition(new PixelRect(-150, 300, 200, 400), Monitor, 300, 40, 12);

            Assert.Equal(0, point.X);
        }
    }
}
