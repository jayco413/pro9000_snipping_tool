using System.Windows.Media.Imaging;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Platform.Capture
{
    /// <summary>
    /// A frozen image of the whole virtual desktop and the pixel bounds it covers.
    /// </summary>
    public sealed record CapturedScreen(BitmapSource Image, PixelRect Bounds);
}
