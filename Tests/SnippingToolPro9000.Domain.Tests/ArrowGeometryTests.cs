using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ArrowGeometryTests
    {
        [Fact]
        public void Barbs_PointBackFromTheTipSymmetrically()
        {
            var (left, right) = ArrowGeometry.Barbs(0, 0, 100, 0, 2);

            Assert.True(left.X < 100 && right.X < 100);
            Assert.Equal(left.X, right.X, 6);
            Assert.Equal(-left.Y, right.Y, 6);
        }

        [Fact]
        public void Barbs_GrowWithStrokeThickness()
        {
            var (thin, _) = ArrowGeometry.Barbs(0, 0, 100, 0, 1);
            var (thick, _) = ArrowGeometry.Barbs(0, 0, 100, 0, 10);

            Assert.True(100 - thick.X > 100 - thin.X);
        }
    }
}
