using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Capture
{
    /// <summary>
    /// Reads the pointer position in physical screen pixels.
    /// </summary>
    public sealed class CursorReader
    {
        public PixelPoint GetPosition() =>
            NativeMethods.GetCursorPos(out var p) ? new PixelPoint(p.X, p.Y) : default;
    }
}
