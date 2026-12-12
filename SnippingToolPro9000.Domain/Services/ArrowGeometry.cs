namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Computes the two barb end points of an arrowhead drawn at the end of a line.
    /// </summary>
    public static class ArrowGeometry
    {
        private const double BarbAngleRadians = Math.PI / 6; // 30 degrees either side of the shaft

        public static ((double X, double Y) Left, (double X, double Y) Right) Barbs(
            double x1, double y1, double x2, double y2, double strokeThickness)
        {
            var length = Math.Max(12, strokeThickness * 4);
            var angle = Math.Atan2(y2 - y1, x2 - x1);
            var left = (x2 - (length * Math.Cos(angle - BarbAngleRadians)), y2 - (length * Math.Sin(angle - BarbAngleRadians)));
            var right = (x2 - (length * Math.Cos(angle + BarbAngleRadians)), y2 - (length * Math.Sin(angle + BarbAngleRadians)));
            return (left, right);
        }
    }
}
