using System.Diagnostics;
using System.Runtime.InteropServices;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Windowing
{
    /// <summary>Whether a window still exists and is on screen.</summary>
    public enum WindowVisibility
    {
        Visible,
        Minimized,
        Closed,
    }

    /// <summary>
    /// Reads where a top-level window is on screen, in physical pixels.
    /// </summary>
    public static class WindowBounds
    {
        /// <summary>
        /// Visible bounds without the invisible resize border Windows 10/11 adds around windows.
        /// </summary>
        public static PixelRect Get(IntPtr hwnd)
        {
            if (NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DwmwaExtendedFrameBounds, out NativeMethods.Rect r, Marshal.SizeOf<NativeMethods.Rect>()) != 0)
            {
                if (!NativeMethods.GetWindowRect(hwnd, out r))
                {
                    Debug.WriteLine($"GetWindowRect failed for {hwnd}");
                    return default;
                }
            }

            return new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        }

        /// <summary>
        /// Makes a window draw itself again, frame included. A window recording only receives a picture when the
        /// window changes, so this gives it a first one for a window that is sitting still.
        /// </summary>
        public static void Repaint(long handle)
        {
            var hwnd = new IntPtr(handle);
            // A changed frame also makes the window's frame redraw, which a plain redraw does not always do.
            NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate | NativeMethods.SwpFrameChanged);
            NativeMethods.RedrawWindow(hwnd, IntPtr.Zero, IntPtr.Zero,
                NativeMethods.RdwInvalidate | NativeMethods.RdwAllChildren | NativeMethods.RdwFrame | NativeMethods.RdwUpdateNow);
        }

        /// <summary>The window's state and, when it is visible, its bounds.</summary>
        public static WindowVisibility Read(long handle, out PixelRect bounds)
        {
            var hwnd = new IntPtr(handle);
            bounds = default;
            if (!NativeMethods.IsWindow(hwnd))
            {
                return WindowVisibility.Closed;
            }

            if (NativeMethods.IsIconic(hwnd) || !NativeMethods.IsWindowVisible(hwnd))
            {
                return WindowVisibility.Minimized;
            }

            bounds = Get(hwnd);
            return bounds.Width < 2 || bounds.Height < 2 ? WindowVisibility.Minimized : WindowVisibility.Visible;
        }
    }
}
