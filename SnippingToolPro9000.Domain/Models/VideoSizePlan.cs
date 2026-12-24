namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// The encoder settings chosen so a video fits a file size.
    /// </summary>
    /// <param name="Width">Output width in pixels (even).</param>
    /// <param name="Height">Output height in pixels (even).</param>
    /// <param name="FrameRate">Output frames per second.</param>
    /// <param name="VideoBitrate">Video bitrate in bits per second.</param>
    /// <param name="AudioBitrate">Audio bitrate in bits per second; zero when there is no sound track.</param>
    /// <param name="Fits">False when even the smallest settings would not fit the size.</param>
    public sealed record VideoSizePlan(int Width, int Height, double FrameRate, long VideoBitrate, long AudioBitrate, bool Fits);
}
