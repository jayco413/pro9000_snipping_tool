using System.Windows.Media;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Capture;

namespace SnippingToolPro9000.Capture
{
    /// <summary>
    /// What the user chose in the capture overlay.
    /// </summary>
    /// <param name="Action">The overlay action that was active when the selection finished.</param>
    /// <param name="Mode">The capture mode that produced <paramref name="Region"/>.</param>
    /// <param name="Region">Selected area in virtual-desktop pixels (bounding box for freeform).</param>
    /// <param name="FreeformPath">Freeform outline in virtual-desktop pixels, or null.</param>
    /// <param name="Monitor">Monitor the selection started on.</param>
    /// <param name="Screen">The frozen desktop image the selection refers to.</param>
    /// <param name="PickedColor">Color picked in color-picker mode.</param>
    public sealed record OverlayResult(
        OverlayAction Action,
        CaptureMode Mode,
        PixelRect Region,
        IReadOnlyList<PixelPoint>? FreeformPath,
        MonitorInfo Monitor,
        CapturedScreen Screen,
        Color? PickedColor)
    {
        /// <summary>The window to scroll, in scrolling mode; null otherwise.</summary>
        public ScrollTarget? ScrollTarget { get; init; }

        /// <summary>The window that was clicked, in window mode; null otherwise.</summary>
        public WindowInfo? TargetWindow { get; init; }
    }
}
