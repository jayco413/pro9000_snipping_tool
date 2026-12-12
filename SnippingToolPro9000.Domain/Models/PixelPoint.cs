namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// A point in physical screen pixels (virtual-desktop coordinates).
    /// </summary>
    public readonly record struct PixelPoint(int X, int Y);
}
