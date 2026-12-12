using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Windowing
{
    /// <summary>
    /// Hides our own toolbars and borders from screen capture so they do not appear in recordings.
    /// </summary>
    public static class CaptureExclusion
    {
        public static bool Exclude(IntPtr hwnd) => NativeMethods.SetWindowDisplayAffinity(hwnd, NativeMethods.WdaExcludeFromCapture);
    }
}
