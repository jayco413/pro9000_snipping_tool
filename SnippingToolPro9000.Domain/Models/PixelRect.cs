namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// An axis-aligned rectangle in physical pixels. Width and height are never negative.
    /// </summary>
    public readonly record struct PixelRect
    {
        public PixelRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = Math.Max(0, width);
            Height = Math.Max(0, height);
        }

        public int X { get; }

        public int Y { get; }

        public int Width { get; }

        public int Height { get; }

        public int Right => X + Width;

        public int Bottom => Y + Height;

        public bool IsEmpty => Width == 0 || Height == 0;

        /// <summary>
        /// Builds a rectangle from two drag corners in any order.
        /// </summary>
        public static PixelRect FromCorners(PixelPoint a, PixelPoint b)
        {
            var left = Math.Min(a.X, b.X);
            var top = Math.Min(a.Y, b.Y);
            return new PixelRect(left, top, Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        }

        /// <summary>
        /// Smallest rectangle containing every point; empty when there are no points.
        /// </summary>
        public static PixelRect Bounding(IEnumerable<PixelPoint> points)
        {
            ArgumentNullException.ThrowIfNull(points);
            var any = false;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (var p in points)
            {
                any = true;
                minX = Math.Min(minX, p.X);
                minY = Math.Min(minY, p.Y);
                maxX = Math.Max(maxX, p.X);
                maxY = Math.Max(maxY, p.Y);
            }

            return any ? new PixelRect(minX, minY, maxX - minX, maxY - minY) : default;
        }

        public bool Contains(PixelPoint point) =>
            point.X >= X && point.X < Right && point.Y >= Y && point.Y < Bottom;

        /// <summary>
        /// The overlapping area of two rectangles, or an empty rectangle when they do not overlap.
        /// </summary>
        public PixelRect Intersect(PixelRect other)
        {
            var left = Math.Max(X, other.X);
            var top = Math.Max(Y, other.Y);
            var right = Math.Min(Right, other.Right);
            var bottom = Math.Min(Bottom, other.Bottom);
            return right <= left || bottom <= top ? default : new PixelRect(left, top, right - left, bottom - top);
        }

        public PixelRect Offset(int dx, int dy) => new(X + dx, Y + dy, Width, Height);

        /// <summary>
        /// Shrinks width and height to even numbers, which H.264 encoders require.
        /// </summary>
        public PixelRect ToEvenSize() => new(X, Y, Width - (Width % 2), Height - (Height % 2));

        public override string ToString() => $"{X},{Y} {Width}x{Height}";
    }
}
