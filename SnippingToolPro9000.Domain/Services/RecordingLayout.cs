using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Which overlay modes a screen recording offers, and where its outline and toolbar go around the recorded area.
    /// </summary>
    public static class RecordingLayout
    {
        /// <summary>The modes a recording can be started in, in toolbar order.</summary>
        public static IReadOnlyList<CaptureMode> Modes { get; } = new[] { CaptureMode.Rectangle, CaptureMode.Window, CaptureMode.FullScreen };

        public static bool SupportsMode(CaptureMode mode) => mode is CaptureMode.Rectangle or CaptureMode.Window or CaptureMode.FullScreen;

        /// <summary>The mode itself when a recording supports it; otherwise <see cref="CaptureMode.Rectangle"/>.</summary>
        public static CaptureMode NormalizeMode(CaptureMode mode) => SupportsMode(mode) ? mode : CaptureMode.Rectangle;

        /// <summary>The outline's bounds: <paramref name="region"/> grown by <paramref name="thickness"/> on every side.</summary>
        public static PixelRect Outline(PixelRect region, int thickness) =>
            new(region.X - thickness, region.Y - thickness, region.Width + (2 * thickness), region.Height + (2 * thickness));

        /// <summary>
        /// The monitor that shows most of <paramref name="region"/>; when none does, the one nearest to its center.
        /// </summary>
        public static PixelRect MonitorFor(PixelRect region, IReadOnlyList<PixelRect> monitors)
        {
            ArgumentNullException.ThrowIfNull(monitors);
            if (monitors.Count == 0)
            {
                throw new ArgumentException("At least one monitor is required.", nameof(monitors));
            }

            var best = monitors[0];
            long bestArea = -1;
            foreach (var monitor in monitors)
            {
                var overlap = region.Intersect(monitor);
                long area = (long)overlap.Width * overlap.Height;
                if (area > bestArea)
                {
                    best = monitor;
                    bestArea = area;
                }
            }

            if (bestArea > 0)
            {
                return best;
            }

            var cx = region.X + (region.Width / 2);
            var cy = region.Y + (region.Height / 2);
            return monitors.MinBy(m => Distance(m, cx, cy))!;
        }

        /// <summary>
        /// Top-left of a <paramref name="width"/> x <paramref name="height"/> toolbar centered above
        /// <paramref name="region"/>, or below it, or just inside its top edge when the monitor has no room for either.
        /// It is kept horizontally on <paramref name="monitor"/>.
        /// </summary>
        public static PixelPoint ToolbarPosition(PixelRect region, PixelRect monitor, int width, int height, int gap)
        {
            var x = region.X + ((region.Width - width) / 2);
            int y;
            if (region.Y - height - gap >= monitor.Y)
            {
                y = region.Y - height - gap;
            }
            else if (region.Bottom + height + gap <= monitor.Bottom)
            {
                y = region.Bottom + gap;
            }
            else
            {
                y = Math.Max(region.Y, monitor.Y) + gap;
            }

            x = Math.Clamp(x, monitor.X, Math.Max(monitor.X, monitor.Right - width));
            return new PixelPoint(x, y);
        }

        private static long Distance(PixelRect r, int x, int y)
        {
            long dx = x < r.X ? r.X - x : x > r.Right ? x - r.Right : 0;
            long dy = y < r.Y ? r.Y - y : y > r.Bottom ? y - r.Bottom : 0;
            return (dx * dx) + (dy * dy);
        }
    }
}
