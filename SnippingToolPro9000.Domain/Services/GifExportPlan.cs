namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// The frames to sample from a recording and how to play them back as a GIF.
    /// </summary>
    public sealed record GifExportPlan(IReadOnlyList<TimeSpan> FrameTimes, int DelayCentiseconds, int MaxWidth, bool WasTruncated);
}
