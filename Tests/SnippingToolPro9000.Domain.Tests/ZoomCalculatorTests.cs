using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ZoomCalculatorTests
    {
        [Theory]
        [InlineData(1.0, 1.25)]
        [InlineData(0.96, 1.0)]
        [InlineData(8.0, 8.0)]
        public void ZoomIn_MovesToNextStep(double current, double expected)
        {
            Assert.Equal(expected, ZoomCalculator.ZoomIn(current));
        }

        [Theory]
        [InlineData(1.0, 0.75)]
        [InlineData(0.96, 0.75)]
        [InlineData(0.1, 0.1)]
        public void ZoomOut_MovesToPreviousStep(double current, double expected)
        {
            Assert.Equal(expected, ZoomCalculator.ZoomOut(current));
        }

        [Theory]
        [InlineData(2000, 1000, 1000, 1000, 0.5)]
        [InlineData(100, 100, 1000, 1000, 1.0)]
        [InlineData(100000, 10, 100, 100, 0.1)]
        [InlineData(0, 10, 100, 100, 1.0)]
        public void FitToWindow_ShrinksButNeverEnlarges(double cw, double ch, double vw, double vh, double expected)
        {
            Assert.Equal(expected, ZoomCalculator.FitToWindow(cw, ch, vw, vh), 6);
        }

        [Theory]
        [InlineData(0, 100, 1.0, 2.0, 100)]
        [InlineData(50, 100, 1.0, 2.0, 200)]
        [InlineData(200, 100, 2.0, 1.0, 50)]
        [InlineData(0, 100, 2.0, 1.0, 0)]
        [InlineData(30, 10, 0, 1.0, 30)]
        public void AnchoredOffset_KeepsPointUnderPointer(double offset, double pointer, double oldZoom, double newZoom, double expected)
        {
            Assert.Equal(expected, ZoomCalculator.AnchoredOffset(offset, pointer, oldZoom, newZoom), 6);
        }
    }
}
