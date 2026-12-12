using System.Runtime.InteropServices;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Capture
{
    /// <summary>
    /// Lists attached monitors in physical pixel coordinates.
    /// </summary>
    public sealed class MonitorEnumerator
    {
        public IReadOnlyList<MonitorInfo> GetMonitors()
        {
            var monitors = new List<MonitorInfo>();
            NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr handle, IntPtr hdc, ref NativeMethods.Rect rect, IntPtr data) =>
            {
                var info = new NativeMethods.MonitorInfoEx { Size = Marshal.SizeOf<NativeMethods.MonitorInfoEx>(), DeviceName = string.Empty };
                if (NativeMethods.GetMonitorInfo(handle, ref info))
                {
                    var r = info.Monitor;
                    monitors.Add(new MonitorInfo(info.DeviceName, new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top), (info.Flags & NativeMethods.MonitorInfoPrimary) != 0));
                }

                return true;
            }, IntPtr.Zero);
            return monitors;
        }
    }
}
