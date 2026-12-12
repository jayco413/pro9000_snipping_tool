using System.Diagnostics;
using System.Runtime.InteropServices;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Capture
{
    /// <summary>
    /// Lists visible top-level windows in z-order (topmost first) for Window capture mode.
    /// </summary>
    public sealed class WindowEnumerator
    {
        private static readonly HashSet<string> IgnoredClasses = new(StringComparer.Ordinal) { "Progman", "WorkerW" };

        public IReadOnlyList<WindowInfo> GetWindows()
        {
            var ownPid = (uint)Environment.ProcessId;
            var windows = new List<WindowInfo>();
            var buffer = new char[512];
            NativeMethods.EnumWindows((hwnd, _) =>
            {
                if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd))
                {
                    return true;
                }

                NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
                if (pid == ownPid)
                {
                    return true;
                }

                // Cloaked windows are on other virtual desktops or are suspended UWP frames; they are not on screen.
                if (NativeMethods.DwmGetWindowAttribute(hwnd, NativeMethods.DwmwaCloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                {
                    return true;
                }

                var len = NativeMethods.GetClassName(hwnd, buffer, buffer.Length);
                if (IgnoredClasses.Contains(new string(buffer, 0, len)))
                {
                    return true;
                }

                var bounds = GetBounds(hwnd);
                if (bounds.Width < 2 || bounds.Height < 2)
                {
                    return true;
                }

                len = NativeMethods.GetWindowText(hwnd, buffer, buffer.Length);
                windows.Add(new WindowInfo(hwnd.ToInt64(), new string(buffer, 0, len), bounds));
                return true;
            }, IntPtr.Zero);
            return windows;
        }

        /// <summary>
        /// Visible bounds without the invisible resize border Windows 10/11 adds around windows.
        /// </summary>
        private static PixelRect GetBounds(IntPtr hwnd)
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
    }
}
