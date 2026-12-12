using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace SnippingToolPro9000.Editor
{
    /// <summary>
    /// On-canvas ruler (Ctrl+R). Drag to move, mouse wheel to rotate. Pen strokes drawn along its top edge snap to a straight line.
    /// </summary>
    public sealed class RulerLayer : Canvas
    {
        private const double RulerLength = 900;
        private const double RulerHeight = 72;
        private const double SnapDistance = 28;
        private readonly RulerBody _body = new() { Width = RulerLength, Height = RulerHeight };
        private readonly RotateTransform _rotate = new(0, RulerLength / 2, RulerHeight / 2);
        private readonly TranslateTransform _translate = new();
        private Point? _dragStart;
        private Point _translateStart;

        public RulerLayer()
        {
            var transforms = new TransformGroup();
            transforms.Children.Add(_rotate);
            transforms.Children.Add(_translate);
            _body.RenderTransform = transforms;
            _body.Cursor = Cursors.SizeAll;
            Children.Add(_body);
            _body.MouseLeftButtonDown += OnBodyDown;
            _body.MouseMove += OnBodyMove;
            _body.MouseLeftButtonUp += (_, _) =>
            {
                _dragStart = null;
                _body.ReleaseMouseCapture();
            };
            _body.MouseWheel += (_, e) =>
            {
                _rotate.Angle = (_rotate.Angle + (e.Delta > 0 ? 1 : -1) * ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 1 : 5) + 360) % 360;
                _body.Angle = _rotate.Angle;
                _body.InvalidateVisual();
                e.Handled = true;
            };
        }

        public bool IsActive => Visibility == Visibility.Visible;

        /// <summary>Places the ruler across the middle of the visible image area.</summary>
        public void Center(Size imageSize)
        {
            _translate.X = (imageSize.Width - RulerLength) / 2;
            _translate.Y = (imageSize.Height - RulerHeight) / 2;
        }

        /// <summary>
        /// If the stroke was drawn along the ruler's top edge, returns it straightened onto that edge.
        /// </summary>
        public bool TrySnap(Stroke stroke)
        {
            if (!IsActive || stroke.StylusPoints.Count < 2)
            {
                return false;
            }

            var transform = _body.RenderTransform;
            var a = transform.Transform(new Point(0, 0));
            var b = transform.Transform(new Point(RulerLength, 0));
            var direction = b - a;
            direction.Normalize();
            var normal = new Vector(-direction.Y, direction.X);
            var points = stroke.StylusPoints.Select(sp => new Point(sp.X, sp.Y)).ToList();
            var averageDistance = points.Average(p => Math.Abs(Vector.Multiply(p - a, normal)));
            if (averageDistance > SnapDistance)
            {
                return false;
            }

            // Strokes drawn against the ruler sit just outside the edge, offset by half the pen width.
            var offset = -(stroke.DrawingAttributes.Width / 2);
            var projections = points.Select(p => Vector.Multiply(p - a, direction)).ToList();
            var start = a + (direction * projections.Min()) + (normal * offset);
            var end = a + (direction * projections.Max()) + (normal * offset);
            stroke.StylusPoints = new StylusPointCollection(new[] { new StylusPoint(start.X, start.Y), new StylusPoint(end.X, end.Y) });
            return true;
        }

        private void OnBodyDown(object sender, MouseButtonEventArgs e)
        {
            _dragStart = e.GetPosition(this);
            _translateStart = new Point(_translate.X, _translate.Y);
            _body.CaptureMouse();
            e.Handled = true;
        }

        private void OnBodyMove(object sender, MouseEventArgs e)
        {
            if (_dragStart is not { } start || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            var p = e.GetPosition(this);
            _translate.X = _translateStart.X + (p.X - start.X);
            _translate.Y = _translateStart.Y + (p.Y - start.Y);
        }
    }
}
