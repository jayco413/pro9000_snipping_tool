namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// The window a scrolling capture scrolls and photographs.
    /// </summary>
    /// <param name="Handle">The window (often a child window) that holds the scrolling content.</param>
    /// <param name="Bounds">The area captured on each step, in physical screen pixels.</param>
    /// <param name="Point">Where the user clicked; the mouse wheel is turned here.</param>
    public sealed record ScrollTarget(long Handle, PixelRect Bounds, PixelPoint Point);
}
