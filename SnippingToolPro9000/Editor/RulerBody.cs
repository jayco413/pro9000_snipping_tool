using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SnippingToolPro9000.Editor
{
    /// <summary>
    /// The ruler graphic: translucent body, tick marks every 10 px and the current angle.
    /// </summary>
    public sealed class RulerBody : FrameworkElement
    {
        private static readonly Brush Body = Freeze(new SolidColorBrush(Color.FromArgb(0xD8, 0x30, 0x30, 0x30)));
        private static readonly Pen Tick = Freeze(new Pen(Brushes.White, 1));

        public double Angle { get; set; }

        protected override void OnRender(DrawingContext drawingContext)
        {
            ArgumentNullException.ThrowIfNull(drawingContext);
            drawingContext.DrawRoundedRectangle(Body, null, new Rect(0, 0, ActualWidth, ActualHeight), 4, 4);
            for (var x = 10; x < ActualWidth; x += 10)
            {
                var length = x % 100 == 0 ? 22 : x % 50 == 0 ? 15 : 8;
                drawingContext.DrawLine(Tick, new Point(x + 0.5, 0), new Point(x + 0.5, length));
            }

            var text = new FormattedText(
                $"{Angle:0}°",
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                14,
                Brushes.White,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
            drawingContext.DrawText(text, new Point((ActualWidth - text.Width) / 2, ActualHeight - text.Height - 8));
        }

        private static T Freeze<T>(T freezable)
            where T : Freezable
        {
            freezable.Freeze();
            return freezable;
        }
    }
}
