namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// Starting values for compressing a recording to a size.
    /// </summary>
    public static class VideoSizeDefaults
    {
        public const double TargetMegabytes = 25;

        /// <summary>Sizes offered as one-click choices, in megabytes.</summary>
        public static IReadOnlyList<double> Presets { get; } = [10, 25, 50, 100];
    }
}
