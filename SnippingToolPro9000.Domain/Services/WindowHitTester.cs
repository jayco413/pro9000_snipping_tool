using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Picks the window under the pointer in Window capture mode.
    /// </summary>
    public static class WindowHitTester
    {
        /// <summary>
        /// Returns the first window containing <paramref name="point"/>. <paramref name="windowsTopmostFirst"/> must be in z-order.
        /// </summary>
        public static WindowInfo? FindAt(IReadOnlyList<WindowInfo> windowsTopmostFirst, PixelPoint point)
        {
            ArgumentNullException.ThrowIfNull(windowsTopmostFirst);
            return windowsTopmostFirst.FirstOrDefault(w => !w.Bounds.IsEmpty && w.Bounds.Contains(point));
        }
    }
}
