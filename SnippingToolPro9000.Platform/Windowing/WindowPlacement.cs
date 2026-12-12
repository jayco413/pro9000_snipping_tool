using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Windowing
{
    /// <summary>
    /// Window positioning and style helpers that work in physical pixels.
    /// </summary>
    public static class WindowPlacement
    {
        public static void SetBounds(IntPtr hwnd, PixelRect bounds) =>
            NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);

        /// <summary>
        /// Brings a window to the foreground even when another app owns it, so the overlay receives keyboard input
        /// after a capture started from a hotkey or the tray.
        /// </summary>
        public static void ForceForeground(IntPtr hwnd)
        {
            var foreground = NativeMethods.GetForegroundWindow();
            if (foreground == hwnd)
            {
                return;
            }

            var foregroundThread = NativeMethods.GetWindowThreadProcessId(foreground, IntPtr.Zero);
            var currentThread = NativeMethods.GetCurrentThreadId();
            var attached = foregroundThread != 0 && foregroundThread != currentThread
                && NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);
            try
            {
                NativeMethods.SetForegroundWindow(hwnd);
            }
            finally
            {
                if (attached)
                {
                    NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
                }
            }
        }

        /// <summary>
        /// Makes a window ignore the mouse (clicks fall through) and stay out of Alt+Tab.
        /// </summary>
        public static void MakeClickThrough(IntPtr hwnd)
        {
            var style = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GwlExStyle).ToInt64();
            style |= NativeMethods.WsExTransparent | NativeMethods.WsExLayered | NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate;
            NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GwlExStyle, new IntPtr(style));
        }
    }
}
