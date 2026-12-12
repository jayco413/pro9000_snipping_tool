namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// A top-level window that can be picked in Window capture mode.
    /// </summary>
    public sealed record WindowInfo(long Handle, string Title, PixelRect Bounds);
}
