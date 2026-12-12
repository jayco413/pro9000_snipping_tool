using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Windowing
{
    /// <summary>
    /// Finds the top-level window under a screen point. Used when a dragged tab is dropped, to tell which editor
    /// window (if any) is on top at the drop point. Click-through windows such as the drag preview are skipped by
    /// Windows itself.
    /// </summary>
    public static class RootWindowLocator
    {
        public static IntPtr RootWindowAt(PixelPoint point)
        {
            var hwnd = NativeMethods.WindowFromPoint(new NativeMethods.Point { X = point.X, Y = point.Y });
            return hwnd == IntPtr.Zero ? IntPtr.Zero : NativeMethods.GetAncestor(hwnd, NativeMethods.GaRoot);
        }
    }
}
