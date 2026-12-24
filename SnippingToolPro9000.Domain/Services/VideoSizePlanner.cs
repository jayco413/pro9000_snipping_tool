using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Chooses bitrates, size and frame rate so a re-encoded video comes out at or under a file size.
    /// Sizes are in decimal megabytes (1 MB = 1,000,000 bytes), so a file that fits is also under the
    /// same number of binary megabytes.
    /// </summary>
    public static class VideoSizePlanner
    {
        public const long BytesPerMegabyte = 1_000_000;

        /// <summary>The share of the size given to audio and video; the rest covers the MP4 container and encoder overshoot.</summary>
        public const double Headroom = 0.92;

        /// <summary>Below this the video is unwatchable, so the size is treated as too small.</summary>
        public const long MinVideoBitrate = 100_000;

        public const long HighAudioBitrate = 128_000;

        /// <summary>The lowest AAC bitrate the Windows encoder accepts.</summary>
        public const long LowAudioBitrate = 96_000;

        /// <summary>
        /// Video bits per pixel per frame wanted before the picture is made smaller to keep it sharp (or the source's
        /// own figure, when that is lower).
        /// </summary>
        public const double MinBitsPerPixel = 0.05;

        /// <summary>The picture is not made smaller than this height to save space.</summary>
        public const int MinHeight = 360;

        /// <summary>The frame rate dropped to when the picture is already at its smallest.</summary>
        public const double ReducedFrameRate = 15;

        private const double DefaultFrameRate = 30;

        /// <summary>A file under this share of the size wastes quality, so it is encoded once more with a bigger budget.</summary>
        public const double GoodEnoughShare = 0.85;

        /// <summary>The largest budget scale; the encoder often undershoots on screen recordings, which mostly stay still.</summary>
        public const double MaxBudgetScale = 2.0;

        public const double MinMegabytes = 0.1;

        public const double MaxMegabytes = 100_000;

        public static long ToBytes(double megabytes) => (long)Math.Floor(megabytes * BytesPerMegabyte);

        public static bool IsValidMegabytes(double megabytes) => megabytes is >= MinMegabytes and <= MaxMegabytes;

        /// <summary>
        /// Reads a size typed by the user, such as "25", "7.5" or "25 MB", in <paramref name="culture"/> or the
        /// invariant culture.
        /// </summary>
        public static bool TryParseMegabytes(string? text, IFormatProvider culture, out double megabytes)
        {
            megabytes = 0;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var trimmed = text.Trim();
            if (trimmed.EndsWith("mb", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed[..^2].TrimEnd();
            }

            const System.Globalization.NumberStyles styles = System.Globalization.NumberStyles.Float;
            return (double.TryParse(trimmed, styles, culture, out megabytes) || double.TryParse(trimmed, styles, System.Globalization.CultureInfo.InvariantCulture, out megabytes))
                && IsValidMegabytes(megabytes);
        }

        /// <summary>
        /// Plans an export of <paramref name="source"/> that fits <paramref name="targetBytes"/>.
        /// <paramref name="budgetScale"/> shrinks the budget when an earlier attempt came out too large.
        /// </summary>
        public static VideoSizePlan Plan(VideoSource source, long targetBytes, double budgetScale = 1.0)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetBytes);
            if (source.Length <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(source), "The video must have a length.");
            }

            var seconds = source.Length.TotalSeconds;
            var totalBitrate = targetBytes * 8.0 * Headroom * Math.Clamp(budgetScale, 0.01, MaxBudgetScale) / seconds;
            var audioBitrate = !source.HasAudio ? 0 : totalBitrate >= 1_000_000 ? HighAudioBitrate : LowAudioBitrate;
            var videoBitrate = (long)(totalBitrate - audioBitrate);
            if (source.VideoBitrate > 0)
            {
                // A higher bitrate than the source's would only make the file bigger, not better.
                videoBitrate = Math.Min(videoBitrate, source.VideoBitrate);
            }

            var frameRate = source.FrameRate > 0 ? source.FrameRate : DefaultFrameRate;
            var (width, height) = (Even(source.Width), Even(source.Height));
            // Never ask for more bits per pixel than the source had: it would shrink a picture that already looked fine.
            var wantedBitsPerPixel = source.VideoBitrate > 0
                ? Math.Min(MinBitsPerPixel, BitsPerPixel(source.VideoBitrate, width, height, frameRate))
                : MinBitsPerPixel;
            if (BitsPerPixel(videoBitrate, width, height, frameRate) < wantedBitsPerPixel)
            {
                // Shrink the picture until each pixel gets enough bits, down to the smallest height.
                var minHeight = Math.Min(height, MinHeight);
                var scale = Math.Sqrt(videoBitrate / (width * (double)height * frameRate * wantedBitsPerPixel));
                var scaledHeight = Math.Max(minHeight, Even((int)(height * scale)));
                width = Math.Max(2, Even((int)Math.Round(source.Width * (scaledHeight / (double)source.Height))));
                height = scaledHeight;
                if (BitsPerPixel(videoBitrate, width, height, frameRate) < wantedBitsPerPixel && frameRate > ReducedFrameRate)
                {
                    frameRate = ReducedFrameRate;
                }
            }

            return new VideoSizePlan(width, height, frameRate, Math.Max(0, videoBitrate), audioBitrate, videoBitrate >= MinVideoBitrate);
        }

        /// <summary>The smallest size, in whole megabytes, that <paramref name="source"/> can be fitted into.</summary>
        public static int MinimumMegabytes(VideoSource source)
        {
            ArgumentNullException.ThrowIfNull(source);
            var bitrate = MinVideoBitrate + (source.HasAudio ? LowAudioBitrate : 0);
            return (int)Math.Ceiling(bitrate * source.Length.TotalSeconds / 8 / Headroom / BytesPerMegabyte);
        }

        /// <summary>
        /// The budget scale for the next attempt after one came out at <paramref name="actualBytes"/>: smaller when
        /// it was too big, bigger when it wasted much of the size.
        /// </summary>
        public static double NextBudgetScale(double budgetScale, long targetBytes, long actualBytes) =>
            actualBytes <= 0 ? budgetScale : Math.Clamp(budgetScale * targetBytes / actualBytes * 0.95, 0.01, MaxBudgetScale);

        /// <summary>
        /// True when a file of <paramref name="actualBytes"/> that fits is close enough to the size, or
        /// <paramref name="plan"/> already uses the source's full bitrate so more budget would not help.
        /// </summary>
        public static bool IsGoodEnough(VideoSource source, VideoSizePlan plan, long targetBytes, long actualBytes)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(plan);
            return actualBytes >= targetBytes * GoodEnoughShare
                || (source.VideoBitrate > 0 && plan.VideoBitrate >= source.VideoBitrate && plan.Width == Even(source.Width));
        }

        private static double BitsPerPixel(long bitrate, int width, int height, double frameRate) =>
            bitrate / (width * (double)height * frameRate);

        private static int Even(int value) => Math.Max(2, value & ~1);
    }
}
