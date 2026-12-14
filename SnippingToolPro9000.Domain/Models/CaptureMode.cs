namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// The shape of region the user selects in the capture overlay.
    /// </summary>
    public enum CaptureMode
    {
        Rectangle,
        Window,
        FullScreen,
        Freeform,

        /// <summary>Click inside a window; it is scrolled top to bottom and stitched into one tall image.</summary>
        Scrolling,
    }
}
