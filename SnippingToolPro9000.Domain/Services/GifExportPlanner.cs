using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Decides which frames go into a GIF export. GIFs are limited to 30 seconds;
    /// longer clips export their first 30 seconds.
    /// </summary>
    public static class GifExportPlanner
    {
        public static TimeSpan MaxLength { get; } = TimeSpan.FromSeconds(30);

        public static GifExportPlan Plan(TrimRange range, GifQuality quality)
        {
            ArgumentNullException.ThrowIfNull(range);
            var (fps, maxWidth) = quality == GifQuality.High ? (15, 1280) : (8, 640);
            var length = range.Length > MaxLength ? MaxLength : range.Length;
            var step = TimeSpan.FromSeconds(1.0 / fps);
            var times = new List<TimeSpan>();
            for (var t = TimeSpan.Zero; t < length; t += step)
            {
                times.Add(range.Start + t);
            }

            if (times.Count == 0)
            {
                times.Add(range.Start);
            }

            return new GifExportPlan(times, (int)Math.Round(100.0 / fps), maxWidth, range.Length > MaxLength);
        }
    }
}
