namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// What the app was asked to do on launch: open a file, start a capture, or just sit in the background.
    /// </summary>
    public sealed record StartupRequest(OverlayAction? Action, CaptureMode? Mode, string? FilePath, bool Background);
}
