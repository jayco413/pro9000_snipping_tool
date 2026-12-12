namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// Immutable description of an editor shape in image coordinates. Undo history stores these snapshots.
    /// </summary>
    /// <param name="Kind">The shape type.</param>
    /// <param name="X1">Start X (drag origin; top-left for boxes).</param>
    /// <param name="Y1">Start Y.</param>
    /// <param name="X2">End X (drag end; arrowhead for arrows).</param>
    /// <param name="Y2">End Y.</param>
    /// <param name="StrokeColor">Outline color as #AARRGGBB.</param>
    /// <param name="FillColor">Fill color as #AARRGGBB, or null for no fill.</param>
    /// <param name="Thickness">Outline thickness in pixels.</param>
    /// <param name="Text">Glyph text for <see cref="ShapeKind.Emoji"/>.</param>
    public sealed record ShapeSpec(
        ShapeKind Kind,
        double X1,
        double Y1,
        double X2,
        double Y2,
        string StrokeColor,
        string? FillColor,
        double Thickness,
        string? Text = null)
    {
        public double Left => Math.Min(X1, X2);

        public double Top => Math.Min(Y1, Y2);

        public double Width => Math.Abs(X2 - X1);

        public double Height => Math.Abs(Y2 - Y1);

        public ShapeSpec MoveBy(double dx, double dy) => this with { X1 = X1 + dx, Y1 = Y1 + dy, X2 = X2 + dx, Y2 = Y2 + dy };

        /// <summary>
        /// True when the shape is too small to keep (an accidental click rather than a drag).
        /// </summary>
        public bool IsDegenerate => Kind is ShapeKind.Line or ShapeKind.Arrow
            ? Math.Sqrt((Width * Width) + (Height * Height)) < 3
            : Width < 3 || Height < 3;
    }
}
