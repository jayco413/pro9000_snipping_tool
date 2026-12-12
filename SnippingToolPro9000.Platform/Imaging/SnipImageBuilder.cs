using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Capture;

namespace SnippingToolPro9000.Platform.Imaging
{
    /// <summary>
    /// Cuts snips out of a desktop capture and applies the optional border.
    /// </summary>
    public sealed class SnipImageBuilder
    {
        /// <summary>
        /// Crops <paramref name="region"/> (virtual-desktop pixels) out of <paramref name="screen"/>.
        /// </summary>
        public BitmapSource Crop(CapturedScreen screen, PixelRect region)
        {
            ArgumentNullException.ThrowIfNull(screen);
            var local = region.Offset(-screen.Bounds.X, -screen.Bounds.Y).Intersect(new PixelRect(0, 0, screen.Image.PixelWidth, screen.Image.PixelHeight));
            if (local.IsEmpty)
            {
                throw new ArgumentException("Region does not overlap the captured screen.", nameof(region));
            }

            var cropped = new CroppedBitmap(screen.Image, new Int32Rect(local.X, local.Y, local.Width, local.Height));
            return ImageNormalizer.To96Dpi(cropped);
        }

        /// <summary>
        /// Crops the bounding box of a freeform path; pixels outside the path become transparent.
        /// </summary>
        public BitmapSource CropFreeform(CapturedScreen screen, IReadOnlyList<PixelPoint> path)
        {
            ArgumentNullException.ThrowIfNull(screen);
            ArgumentNullException.ThrowIfNull(path);
            var bounds = PixelRect.Bounding(path).Intersect(screen.Bounds);
            if (bounds.IsEmpty || path.Count < 3)
            {
                throw new ArgumentException("Freeform path is too small.", nameof(path));
            }

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(new Point(path[0].X - bounds.X, path[0].Y - bounds.Y), true, true);
                ctx.PolyLineTo(path.Skip(1).Select(p => new Point(p.X - bounds.X, p.Y - bounds.Y)).ToList(), true, true);
            }

            geometry.Freeze();
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.PushClip(geometry);
                dc.DrawImage(screen.Image, new Rect(screen.Bounds.X - bounds.X, screen.Bounds.Y - bounds.Y, screen.Image.PixelWidth, screen.Image.PixelHeight));
                dc.Pop();
            }

            return Render(visual, bounds.Width, bounds.Height);
        }

        /// <summary>
        /// Adds a solid border of <paramref name="thickness"/> pixels around the image (the image grows by 2 x thickness).
        /// </summary>
        public BitmapSource AddBorder(BitmapSource image, Color color, int thickness)
        {
            ArgumentNullException.ThrowIfNull(image);
            if (thickness <= 0)
            {
                return image;
            }

            var width = image.PixelWidth + (2 * thickness);
            var height = image.PixelHeight + (2 * thickness);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new SolidColorBrush(color), null, new Rect(0, 0, width, height));
                dc.DrawImage(image, new Rect(thickness, thickness, image.PixelWidth, image.PixelHeight));
            }

            return Render(visual, width, height);
        }

        public static BitmapSource Render(Visual visual, int width, int height)
        {
            var target = new RenderTargetBitmap(Math.Max(1, width), Math.Max(1, height), 96, 96, PixelFormats.Pbgra32);
            target.Render(visual);
            return ImageNormalizer.To96Dpi(target);
        }
    }
}
