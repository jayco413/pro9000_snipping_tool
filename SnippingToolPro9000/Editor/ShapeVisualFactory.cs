using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Editor
{
    /// <summary>
    /// Builds the WPF element that renders a <see cref="ShapeSpec"/> on a canvas.
    /// </summary>
    public static class ShapeVisualFactory
    {
        public static FrameworkElement Create(ShapeSpec spec)
        {
            ArgumentNullException.ThrowIfNull(spec);
            var stroke = BrushFactory.ToBrush(spec.StrokeColor);
            var fill = spec.FillColor == null ? null : BrushFactory.ToBrush(spec.FillColor);
            FrameworkElement element = spec.Kind switch
            {
                ShapeKind.Rectangle => new Rectangle { Stroke = stroke, Fill = fill, StrokeThickness = spec.Thickness, StrokeLineJoin = PenLineJoin.Round },
                ShapeKind.Ellipse => new Ellipse { Stroke = stroke, Fill = fill, StrokeThickness = spec.Thickness },
                ShapeKind.Redaction => new Rectangle { Fill = fill ?? Brushes.Black },
                ShapeKind.Line => new Line
                {
                    X1 = spec.X1, Y1 = spec.Y1, X2 = spec.X2, Y2 = spec.Y2,
                    Stroke = stroke, StrokeThickness = spec.Thickness,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                },
                ShapeKind.Arrow => new Path
                {
                    Data = ArrowPath(spec),
                    Stroke = stroke, StrokeThickness = spec.Thickness,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
                },
                ShapeKind.Emoji => new Viewbox
                {
                    Stretch = Stretch.Uniform,
                    Child = new TextBlock { Text = spec.Text ?? "🙂", FontFamily = new FontFamily("Segoe UI Emoji") },
                },
                _ => throw new ArgumentOutOfRangeException(nameof(spec)),
            };

            if (spec.Kind is not (ShapeKind.Line or ShapeKind.Arrow))
            {
                Canvas.SetLeft(element, spec.Left);
                Canvas.SetTop(element, spec.Top);
                element.Width = Math.Max(1, spec.Width);
                element.Height = Math.Max(1, spec.Height);
            }

            element.IsHitTestVisible = false;
            return element;
        }

        private static Geometry ArrowPath(ShapeSpec spec)
        {
            var (left, right) = ArrowGeometry.Barbs(spec.X1, spec.Y1, spec.X2, spec.Y2, spec.Thickness);
            var end = new Point(spec.X2, spec.Y2);
            var geometry = new PathGeometry();
            geometry.Figures.Add(new PathFigure(new Point(spec.X1, spec.Y1), new[] { new LineSegment(end, true) }, false));
            geometry.Figures.Add(new PathFigure(new Point(left.X, left.Y), new PathSegment[] { new LineSegment(end, true), new LineSegment(new Point(right.X, right.Y), true) }, false));
            geometry.Freeze();
            return geometry;
        }
    }
}
