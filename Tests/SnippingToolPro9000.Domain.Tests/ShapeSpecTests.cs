using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ShapeSpecTests
    {
        [Fact]
        public void Bounds_AreNormalizedFromEitherCorner()
        {
            var shape = new ShapeSpec(ShapeKind.Rectangle, 50, 80, 10, 20, "#FFFF0000", null, 2);

            Assert.Equal(10, shape.Left);
            Assert.Equal(20, shape.Top);
            Assert.Equal(40, shape.Width);
            Assert.Equal(60, shape.Height);
        }

        [Fact]
        public void MoveBy_ShiftsBothEndpoints()
        {
            var shape = new ShapeSpec(ShapeKind.Arrow, 0, 0, 10, 10, "#FF000000", null, 2).MoveBy(5, -5);

            Assert.Equal((5d, -5d, 15d, 5d), (shape.X1, shape.Y1, shape.X2, shape.Y2));
        }

        [Fact]
        public void IsDegenerate_UsesLengthForLinesAndBothSidesForBoxes()
        {
            Assert.False(new ShapeSpec(ShapeKind.Line, 0, 0, 10, 0, "#FF000000", null, 2).IsDegenerate);
            Assert.True(new ShapeSpec(ShapeKind.Line, 0, 0, 1, 1, "#FF000000", null, 2).IsDegenerate);
            Assert.True(new ShapeSpec(ShapeKind.Ellipse, 0, 0, 100, 2, "#FF000000", null, 2).IsDegenerate);
            Assert.False(new ShapeSpec(ShapeKind.Ellipse, 0, 0, 100, 20, "#FF000000", null, 2).IsDegenerate);
        }
    }
}
