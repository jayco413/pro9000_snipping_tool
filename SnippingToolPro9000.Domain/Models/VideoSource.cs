namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// What a size-targeted export needs to know about the part of a recording being exported.
    /// </summary>
    /// <param name="Length">How long the exported part is.</param>
    /// <param name="Width">Video width in pixels.</param>
    /// <param name="Height">Video height in pixels.</param>
    /// <param name="FrameRate">Frames per second; zero or less when unknown.</param>
    /// <param name="VideoBitrate">The source's video bitrate in bits per second; zero when unknown.</param>
    /// <param name="HasAudio">True when the recording has a sound track.</param>
    public sealed record VideoSource(TimeSpan Length, int Width, int Height, double FrameRate, long VideoBitrate, bool HasAudio);
}
