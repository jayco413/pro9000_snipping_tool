namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// A start/end window inside a recording. Construction validates the range against the media duration.
    /// </summary>
    public sealed record TrimRange
    {
        public TrimRange(TimeSpan start, TimeSpan end, TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(duration), "Duration must be positive.");
            }

            if (start < TimeSpan.Zero || end > duration || end <= start)
            {
                throw new ArgumentOutOfRangeException(nameof(end), "Trim range must satisfy 0 <= start < end <= duration.");
            }

            Start = start;
            End = end;
            Duration = duration;
        }

        public TimeSpan Start { get; }

        public TimeSpan End { get; }

        public TimeSpan Duration { get; }

        public TimeSpan Length => End - Start;

        /// <summary>True when the range covers the whole recording, so no trimming is needed.</summary>
        public bool IsFull => Start == TimeSpan.Zero && End == Duration;

        public static TrimRange Full(TimeSpan duration) => new(TimeSpan.Zero, duration, duration);
    }
}
