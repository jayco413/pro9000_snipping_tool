using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Windowing
{
    /// <summary>
    /// Controls the caption color Windows paints behind a window that draws its own title bar.
    /// </summary>
    public static class CaptionColor
    {
        /// <summary>
        /// Stops Windows painting the accent color ("Show accent color on title bars") across the caption of an active
        /// window. With the frame extended into the client area, that band covers only the system caption height, so it
        /// cuts across a taller custom title bar. The accent window border is kept. Windows 10 does not support the
        /// attribute and is left unchanged.
        /// </summary>
        /// <returns>True when Windows accepted the setting.</returns>
        public static bool Suppress(IntPtr hwnd)
        {
            uint none = NativeMethods.DwmwaColorNone;
            return NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DwmwaCaptionColor, ref none, sizeof(uint)) == 0;
        }
    }
}
