using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace SnippingToolPro9000.Editor
{
    /// <summary>
    /// Crop frame drawn over the full image: drag the corners or edges to resize, drag inside to move.
    /// </summary>
    public sealed class CropAdorner : Canvas
    {
        private const double Grab = 12;
        private const double MinSize = 8;
        private readonly Path _dim = new() { Fill = new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0)), IsHitTestVisible = false };
        private readonly Rectangle _frame = new() { Stroke = Brushes.White, StrokeThickness = 2, IsHitTestVisible = false };
        private readonly List<Rectangle> _corners = new();
        private Rect _rect;
        private Rect _bounds;
        private Rect _dragStartRect;
        private Point _dragStart;
        private HitZone _zone;

        public CropAdorner()
        {
            Background = Brushes.Transparent;
            Children.Add(_dim);
            Children.Add(_frame);
            for (var i = 0; i < 4; i++)
            {
                var corner = new Rectangle { Width = 14, Height = 14, Fill = Brushes.White, IsHitTestVisible = false };
                _corners.Add(corner);
                Children.Add(corner);
            }
        }

        [Flags]
        private enum HitZone
        {
            None = 0,
            Left = 1,
            Top = 2,
            Right = 4,
            Bottom = 8,
            Move = 16,
        }

        public Rect CropRect => _rect;

        public void Begin(Rect imageBounds, Rect current)
        {
            _bounds = imageBounds;
            _rect = current;
            Width = imageBounds.Width;
            Height = imageBounds.Height;
            Render();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            _dragStart = e.GetPosition(this);
            _dragStartRect = _rect;
            _zone = HitTest(_dragStart);
            if (_zone != HitZone.None)
            {
                CaptureMouse();
            }

            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var p = e.GetPosition(this);
            if (_zone == HitZone.None || e.LeftButton != MouseButtonState.Pressed)
            {
                Cursor = CursorFor(HitTest(p));
                return;
            }

            var dx = p.X - _dragStart.X;
            var dy = p.Y - _dragStart.Y;
            var r = _dragStartRect;
            if (_zone == HitZone.Move)
            {
                var x = Math.Clamp(r.X + dx, _bounds.Left, _bounds.Right - r.Width);
                var y = Math.Clamp(r.Y + dy, _bounds.Top, _bounds.Bottom - r.Height);
                _rect = new Rect(x, y, r.Width, r.Height);
            }
            else
            {
                double left = r.Left, top = r.Top, right = r.Right, bottom = r.Bottom;
                if (_zone.HasFlag(HitZone.Left))
                {
                    left = Math.Clamp(r.Left + dx, _bounds.Left, right - MinSize);
                }

                if (_zone.HasFlag(HitZone.Right))
                {
                    right = Math.Clamp(r.Right + dx, left + MinSize, _bounds.Right);
                }

                if (_zone.HasFlag(HitZone.Top))
                {
                    top = Math.Clamp(r.Top + dy, _bounds.Top, bottom - MinSize);
                }

                if (_zone.HasFlag(HitZone.Bottom))
                {
                    bottom = Math.Clamp(r.Bottom + dy, top + MinSize, _bounds.Bottom);
                }

                _rect = new Rect(new Point(left, top), new Point(right, bottom));
            }

            Render();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            _zone = HitZone.None;
            ReleaseMouseCapture();
        }

        private HitZone HitTest(Point p)
        {
            var zone = HitZone.None;
            var withinY = p.Y >= _rect.Top - Grab && p.Y <= _rect.Bottom + Grab;
            var withinX = p.X >= _rect.Left - Grab && p.X <= _rect.Right + Grab;
            if (withinY && Math.Abs(p.X - _rect.Left) <= Grab)
            {
                zone |= HitZone.Left;
            }
            else if (withinY && Math.Abs(p.X - _rect.Right) <= Grab)
            {
                zone |= HitZone.Right;
            }

            if (withinX && Math.Abs(p.Y - _rect.Top) <= Grab)
            {
                zone |= HitZone.Top;
            }
            else if (withinX && Math.Abs(p.Y - _rect.Bottom) <= Grab)
            {
                zone |= HitZone.Bottom;
            }

            return zone == HitZone.None && _rect.Contains(p) ? HitZone.Move : zone;
        }

        private static Cursor CursorFor(HitZone zone) => zone switch
        {
            HitZone.Move => Cursors.SizeAll,
            HitZone.Left or HitZone.Right => Cursors.SizeWE,
            HitZone.Top or HitZone.Bottom => Cursors.SizeNS,
            HitZone.Left | HitZone.Top or HitZone.Right | HitZone.Bottom => Cursors.SizeNWSE,
            HitZone.Right | HitZone.Top or HitZone.Left | HitZone.Bottom => Cursors.SizeNESW,
            _ => Cursors.Arrow,
        };

        private void Render()
        {
            _dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(_bounds), new RectangleGeometry(_rect));
            SetLeft(_frame, _rect.X);
            SetTop(_frame, _rect.Y);
            _frame.Width = _rect.Width;
            _frame.Height = _rect.Height;
            var points = new[] { _rect.TopLeft, _rect.TopRight, _rect.BottomLeft, _rect.BottomRight };
            for (var i = 0; i < 4; i++)
            {
                SetLeft(_corners[i], points[i].X - 7);
                SetTop(_corners[i], points[i].Y - 7);
            }
        }
    }
}
