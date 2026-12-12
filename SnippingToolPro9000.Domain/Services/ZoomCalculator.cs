namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Zoom steps for the editor's zoom menu, Ctrl+plus/minus and the mouse wheel.
    /// </summary>
    public static class ZoomCalculator
    {
        public static IReadOnlyList<double> Steps { get; } = new[] { 0.1, 0.25, 0.5, 0.75, 1.0, 1.25, 1.5, 2.0, 3.0, 4.0, 5.0, 8.0 };

        public static double MinZoom => Steps[0];

        public static double MaxZoom => Steps[^1];

        public static double ZoomIn(double current) => Steps.FirstOrDefault(s => s > current + 1e-6, MaxZoom);

        public static double ZoomOut(double current) => Steps.LastOrDefault(s => s < current - 1e-6, MinZoom);

        /// <summary>
        /// Scale that fits the content in the viewport, never enlarging past 100% (small snips stay crisp).
        /// </summary>
        public static double FitToWindow(double contentWidth, double contentHeight, double viewportWidth, double viewportHeight)
        {
            if (contentWidth <= 0 || contentHeight <= 0 || viewportWidth <= 0 || viewportHeight <= 0)
            {
                return 1.0;
            }

            var scale = Math.Min(viewportWidth / contentWidth, viewportHeight / contentHeight);
            return Math.Clamp(scale, MinZoom, 1.0);
        }

        /// <summary>
        /// The scroll offset that keeps the content point under the pointer in place when the zoom changes, so wheel
        /// zoom grows and shrinks around the pointer rather than the top-left corner.
        /// </summary>
        /// <param name="offset">Scroll offset before the change, in viewport pixels.</param>
        /// <param name="pointer">Pointer position within the viewport.</param>
        /// <param name="oldZoom">Zoom before the change.</param>
        /// <param name="newZoom">Zoom after the change.</param>
        public static double AnchoredOffset(double offset, double pointer, double oldZoom, double newZoom)
        {
            if (oldZoom <= 0)
            {
                return offset;
            }

            return Math.Max(0, ((offset + pointer) * (newZoom / oldZoom)) - pointer);
        }
    }
}
