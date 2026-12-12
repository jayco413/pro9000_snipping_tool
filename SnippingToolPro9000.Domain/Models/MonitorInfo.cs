namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// A physical display: its GDI device name (for example <c>\\.\DISPLAY1</c>) and pixel bounds.
    /// </summary>
    public sealed record MonitorInfo(string DeviceName, PixelRect Bounds, bool IsPrimary);
}
