using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Capture
{
    /// <summary>
    /// Finds the part of a window that a scrolling capture should scroll and photograph.
    /// </summary>
    public sealed class ScrollTargetLocator
    {
        // Deep enough for any real window tree; guards against a cycle in a misbehaving app's hierarchy.
        private const int MaxDepth = 32;

        /// <summary>
        /// Walks down the child windows of <paramref name="window"/> under <paramref name="point"/> and picks the
        /// scrolling area (see <see cref="ScrollTargetSelector"/>), clipped to the window's bounds and to the work area
        /// of the monitor under the point, so a taskbar covering part of the window is not captured as content.
        /// </summary>
        public ScrollTarget Find(WindowInfo window, PixelPoint point)
        {
            ArgumentNullException.ThrowIfNull(window);
            var chain = new List<WindowInfo> { window };
            var current = new IntPtr(window.Handle);
            for (var depth = 0; depth < MaxDepth; depth++)
            {
                var client = new NativeMethods.Point { X = point.X, Y = point.Y };
                if (!NativeMethods.ScreenToClient(current, ref client))
                {
                    break;
                }

                var child = NativeMethods.ChildWindowFromPointEx(current, client, NativeMethods.CwpSkipInvisible | NativeMethods.CwpSkipDisabled | NativeMethods.CwpSkipTransparent);
                if (child == IntPtr.Zero || child == current || !NativeMethods.GetWindowRect(child, out var r))
                {
                    break;
                }

                chain.Add(new WindowInfo(child.ToInt64(), string.Empty, new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top)));
                current = child;
            }

            var chosen = ScrollTargetSelector.Select(chain);
            var bounds = chosen.Bounds.Intersect(window.Bounds);
            if (WorkArea(point) is { } work && !bounds.Intersect(work).IsEmpty)
            {
                bounds = bounds.Intersect(work);
            }

            return new ScrollTarget(chosen.Handle, bounds.IsEmpty ? window.Bounds : bounds, point);
        }

        private static PixelRect? WorkArea(PixelPoint point)
        {
            var monitor = NativeMethods.MonitorFromPoint(new NativeMethods.Point { X = point.X, Y = point.Y }, NativeMethods.MonitorDefaultToNearest);
            var info = new NativeMethods.MonitorInfoEx { Size = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MonitorInfoEx>(), DeviceName = string.Empty };
            if (monitor == IntPtr.Zero || !NativeMethods.GetMonitorInfo(monitor, ref info))
            {
                return null;
            }

            var w = info.Work;
            return new PixelRect(w.Left, w.Top, w.Right - w.Left, w.Bottom - w.Top);
        }
    }
}
