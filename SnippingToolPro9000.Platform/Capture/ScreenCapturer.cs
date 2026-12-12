using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Capture
{
    /// <summary>
    /// Takes a GDI snapshot of every monitor. The process must be per-monitor DPI aware (v2) so coordinates are physical pixels.
    /// </summary>
    public sealed class ScreenCapturer
    {
        public PixelRect VirtualScreenBounds() => new(
            NativeMethods.GetSystemMetrics(NativeMethods.SmXVirtualScreen),
            NativeMethods.GetSystemMetrics(NativeMethods.SmYVirtualScreen),
            NativeMethods.GetSystemMetrics(NativeMethods.SmCxVirtualScreen),
            NativeMethods.GetSystemMetrics(NativeMethods.SmCyVirtualScreen));

        public CapturedScreen CaptureVirtualScreen()
        {
            var bounds = VirtualScreenBounds();
            return new CapturedScreen(CaptureRegion(bounds), bounds);
        }

        /// <summary>
        /// Captures a region of the desktop (screen pixel coordinates) as a frozen 96-DPI bitmap.
        /// </summary>
        public BitmapSource CaptureRegion(PixelRect region)
        {
            var screenDc = NativeMethods.GetDC(IntPtr.Zero);
            var memDc = NativeMethods.CreateCompatibleDC(screenDc);
            var hBitmap = NativeMethods.CreateCompatibleBitmap(screenDc, region.Width, region.Height);
            var old = NativeMethods.SelectObject(memDc, hBitmap);
            try
            {
                // CAPTUREBLT includes layered (translucent) windows such as menus and tooltips.
                if (!NativeMethods.BitBlt(memDc, 0, 0, region.Width, region.Height, screenDc, region.X, region.Y, NativeMethods.SrcCopy | NativeMethods.CaptureBlt))
                {
                    throw new InvalidOperationException("Screen capture failed (BitBlt).");
                }

                var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(hBitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                var converted = new FormatConvertedBitmap(source, System.Windows.Media.PixelFormats.Bgra32, null, 0);
                var result = ImageNormalizer.To96Dpi(converted);
                return result;
            }
            finally
            {
                NativeMethods.SelectObject(memDc, old);
                NativeMethods.DeleteObject(hBitmap);
                NativeMethods.DeleteDC(memDc);
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }
}
