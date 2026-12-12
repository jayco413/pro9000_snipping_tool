using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Editor
{
    /// <summary>
    /// Canvas holding editor shapes (rectangles, ellipses, lines, arrows, emoji, redaction boxes).
    /// Shapes can be drawn, selected, moved, resized, restyled and deleted; every change is reported as an undoable action.
    /// </summary>
    public sealed class ShapeLayer : Canvas
    {
        private const double HandleSize = 10;
        private readonly Dictionary<Guid, ShapeSpec> _specs = new();
        private readonly Dictionary<Guid, FrameworkElement> _visuals = new();
        private readonly List<Guid> _order = new();
        private readonly Rectangle _selectionBox = new() { Stroke = Brushes.DodgerBlue, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }, IsHitTestVisible = false };
        private readonly Rectangle _startHandle = CreateHandle();
        private readonly Rectangle _endHandle = CreateHandle();
        private DragMode _drag;
        private Point _dragOrigin;
        private ShapeSpec? _dragBefore;
        private Guid? _drawingId;
        private bool _chromeHidden;

        public ShapeLayer()
        {
            Children.Add(_selectionBox);
            Children.Add(_startHandle);
            Children.Add(_endHandle);
            UpdateChrome();
        }

        private enum DragMode
        {
            None,
            Drawing,
            Moving,
            ResizingStart,
            ResizingEnd,
        }

        /// <summary>Raised for every completed change so the editor can push it onto the undo stack.</summary>
        public event EventHandler<IUndoableAction>? ActionCreated;

        public event EventHandler? SelectionChanged;

        public ShapeKind DrawKind { get; set; } = ShapeKind.Rectangle;

        public string StrokeColor { get; set; } = "#FFE81123";

        public string? FillColor { get; set; }

        public double Thickness { get; set; } = 4;

        public Guid? Selected { get; private set; }

        public ShapeSpec? SelectedSpec => Selected is { } id ? _specs[id] : null;

        public int Count => _specs.Count;

        /// <summary>Every shape, bottom to top.</summary>
        public IReadOnlyList<ShapeSpec> Specs => _order.Select(id => _specs[id]).ToList();

        /// <summary>Adds a shape as one undoable action and selects it.</summary>
        public Guid AddShape(ShapeSpec spec, bool select = true)
        {
            var id = Guid.NewGuid();
            Put(id, spec);
            if (select)
            {
                Select(id);
            }

            ActionCreated?.Invoke(this, new DelegateAction(() => Remove(id), () => Put(id, spec)));
            return id;
        }

        /// <summary>Adds several shapes as a single undoable action (used by Quick Redact).</summary>
        public void AddShapes(IReadOnlyList<ShapeSpec> specs)
        {
            var items = specs.Select(s => (Id: Guid.NewGuid(), Spec: s)).ToList();
            foreach (var (id, spec) in items)
            {
                Put(id, spec);
            }

            ActionCreated?.Invoke(this, new DelegateAction(
                () => items.ForEach(i => Remove(i.Id)),
                () => items.ForEach(i => Put(i.Id, i.Spec))));
        }

        public bool DeleteSelected()
        {
            if (Selected is not { } id)
            {
                return false;
            }

            DeleteWithUndo(id);
            return true;
        }

        /// <summary>Removes the topmost shape under <paramref name="p"/> (eraser tool).</summary>
        public bool EraseAt(Point p)
        {
            var id = HitTestShape(p);
            if (id == null)
            {
                return false;
            }

            DeleteWithUndo(id.Value);
            return true;
        }

        /// <summary>Applies the current colors and thickness to the selected shape.</summary>
        public void ApplyStyleToSelected()
        {
            if (Selected is not { } id)
            {
                return;
            }

            var before = _specs[id];
            if (before.Kind is ShapeKind.Emoji or ShapeKind.Redaction)
            {
                return;
            }

            var after = before with { StrokeColor = StrokeColor, FillColor = before.Kind is ShapeKind.Line or ShapeKind.Arrow ? null : FillColor, Thickness = Thickness };
            if (after == before)
            {
                return;
            }

            Put(id, after);
            ActionCreated?.Invoke(this, new DelegateAction(() => Put(id, before), () => Put(id, after)));
        }

        public void Deselect() => Select(null);

        public void ClearAll()
        {
            foreach (var id in _order.ToList())
            {
                Remove(id);
            }

            Select(null);
        }

        /// <summary>Hides selection chrome while the image is rendered for export.</summary>
        public void SetChromeHidden(bool hidden)
        {
            _chromeHidden = hidden;
            UpdateChrome();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            var p = e.GetPosition(this);
            _dragOrigin = p;
            if (Selected is { } selected && HitHandle(p) is { } handle)
            {
                _drag = handle;
                _dragBefore = _specs[selected];
            }
            else if (HitTestShape(p) is { } hit)
            {
                Select(hit);
                _drag = DragMode.Moving;
                _dragBefore = _specs[hit];
            }
            else if (DrawKind is ShapeKind.Emoji or ShapeKind.Redaction)
            {
                Select(null);
                return;
            }
            else
            {
                Select(null);
                var id = Guid.NewGuid();
                Put(id, new ShapeSpec(DrawKind, p.X, p.Y, p.X, p.Y, StrokeColor, DrawKind is ShapeKind.Line or ShapeKind.Arrow ? null : FillColor, Thickness));
                _drawingId = id;
                _drag = DragMode.Drawing;
            }

            CaptureMouse();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_drag == DragMode.None || e.LeftButton != MouseButtonState.Pressed)
            {
                Cursor = Selected != null && HitHandle(e.GetPosition(this)) != null ? Cursors.SizeNWSE
                    : HitTestShape(e.GetPosition(this)) != null ? Cursors.SizeAll : Cursors.Cross;
                return;
            }

            var p = e.GetPosition(this);
            var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
            switch (_drag)
            {
                case DragMode.Drawing when _drawingId is { } id:
                    var drawing = _specs[id];
                    var end = shift ? Constrain(drawing.X1, drawing.Y1, p, drawing.Kind) : p;
                    Put(id, drawing with { X2 = end.X, Y2 = end.Y });
                    break;
                case DragMode.Moving when Selected is { } id && _dragBefore != null:
                    Put(id, _dragBefore.MoveBy(p.X - _dragOrigin.X, p.Y - _dragOrigin.Y));
                    break;
                case DragMode.ResizingEnd when Selected is { } id && _dragBefore != null:
                    var e2 = shift ? Constrain(_dragBefore.X1, _dragBefore.Y1, p, _dragBefore.Kind) : p;
                    Put(id, _dragBefore with { X2 = e2.X, Y2 = e2.Y });
                    break;
                case DragMode.ResizingStart when Selected is { } id && _dragBefore != null:
                    var s2 = shift ? Constrain(_dragBefore.X2, _dragBefore.Y2, p, _dragBefore.Kind) : p;
                    Put(id, _dragBefore with { X1 = s2.X, Y1 = s2.Y });
                    break;
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            ReleaseMouseCapture();
            var mode = _drag;
            _drag = DragMode.None;
            if (mode == DragMode.Drawing && _drawingId is { } newId)
            {
                _drawingId = null;
                var spec = _specs[newId];
                if (spec.IsDegenerate)
                {
                    Remove(newId);
                    return;
                }

                Select(newId);
                ActionCreated?.Invoke(this, new DelegateAction(() => Remove(newId), () => Put(newId, spec)));
            }
            else if (mode is DragMode.Moving or DragMode.ResizingStart or DragMode.ResizingEnd && Selected is { } id && _dragBefore is { } before)
            {
                var after = _specs[id];
                if (after != before)
                {
                    ActionCreated?.Invoke(this, new DelegateAction(() => Put(id, before), () => Put(id, after)));
                }
            }

            _dragBefore = null;
        }

        private void DeleteWithUndo(Guid id)
        {
            var spec = _specs[id];
            var index = _order.IndexOf(id);
            Remove(id);
            ActionCreated?.Invoke(this, new DelegateAction(() => Put(id, spec, index), () => Remove(id)));
        }

        private void Put(Guid id, ShapeSpec spec, int? index = null)
        {
            if (_visuals.Remove(id, out var old))
            {
                Children.Remove(old);
            }
            else
            {
                if (index is { } i && i >= 0 && i <= _order.Count)
                {
                    _order.Insert(i, id);
                }
                else
                {
                    _order.Add(id);
                }
            }

            _specs[id] = spec;
            var visual = ShapeVisualFactory.Create(spec);
            _visuals[id] = visual;

            // Keep z-order stable: shapes in creation order, selection chrome always on top.
            Children.Insert(Math.Min(_order.IndexOf(id), Children.Count), visual);
            UpdateChrome();
        }

        private void Remove(Guid id)
        {
            if (_visuals.Remove(id, out var visual))
            {
                Children.Remove(visual);
            }

            _specs.Remove(id);
            _order.Remove(id);
            if (Selected == id)
            {
                Select(null);
            }

            UpdateChrome();
        }

        private void Select(Guid? id)
        {
            if (Selected == id)
            {
                return;
            }

            Selected = id;
            UpdateChrome();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateChrome()
        {
            var spec = SelectedSpec;
            var visible = spec != null && !_chromeHidden ? Visibility.Visible : Visibility.Collapsed;
            _selectionBox.Visibility = visible;
            _startHandle.Visibility = visible;
            _endHandle.Visibility = visible;
            if (spec == null)
            {
                return;
            }

            var pad = (spec.Thickness / 2) + 3;
            SetLeft(_selectionBox, spec.Left - pad);
            SetTop(_selectionBox, spec.Top - pad);
            _selectionBox.Width = spec.Width + (2 * pad);
            _selectionBox.Height = spec.Height + (2 * pad);
            SetLeft(_startHandle, spec.X1 - (HandleSize / 2));
            SetTop(_startHandle, spec.Y1 - (HandleSize / 2));
            SetLeft(_endHandle, spec.X2 - (HandleSize / 2));
            SetTop(_endHandle, spec.Y2 - (HandleSize / 2));
        }

        private DragMode? HitHandle(Point p)
        {
            if (SelectedSpec is not { } spec)
            {
                return null;
            }

            static bool Near(Point p, double x, double y) => Math.Abs(p.X - x) <= HandleSize && Math.Abs(p.Y - y) <= HandleSize;
            return Near(p, spec.X2, spec.Y2) ? DragMode.ResizingEnd : Near(p, spec.X1, spec.Y1) ? DragMode.ResizingStart : null;
        }

        private Guid? HitTestShape(Point p)
        {
            for (var i = _order.Count - 1; i >= 0; i--)
            {
                var spec = _specs[_order[i]];
                var tolerance = (spec.Thickness / 2) + 6;
                bool hit = spec.Kind is ShapeKind.Line or ShapeKind.Arrow
                    ? DistanceToSegment(p, new Point(spec.X1, spec.Y1), new Point(spec.X2, spec.Y2)) <= tolerance
                    : new Rect(spec.Left - tolerance, spec.Top - tolerance, spec.Width + (2 * tolerance), spec.Height + (2 * tolerance)).Contains(p);
                if (hit)
                {
                    return _order[i];
                }
            }

            return null;
        }

        private static double DistanceToSegment(Point p, Point a, Point b)
        {
            var ab = b - a;
            var lengthSquared = ab.LengthSquared;
            if (lengthSquared < 1e-9)
            {
                return (p - a).Length;
            }

            var t = Math.Clamp(Vector.Multiply(p - a, ab) / lengthSquared, 0, 1);
            return (p - (a + (t * ab))).Length;
        }

        /// <summary>
        /// Shift-drag: squares and circles for boxes, 45-degree steps for lines and arrows.
        /// </summary>
        private static Point Constrain(double x1, double y1, Point p, ShapeKind kind)
        {
            var dx = p.X - x1;
            var dy = p.Y - y1;
            if (kind is ShapeKind.Line or ShapeKind.Arrow)
            {
                var angle = Math.Round(Math.Atan2(dy, dx) / (Math.PI / 4)) * (Math.PI / 4);
                var length = Math.Sqrt((dx * dx) + (dy * dy));
                return new Point(x1 + (length * Math.Cos(angle)), y1 + (length * Math.Sin(angle)));
            }

            var size = Math.Max(Math.Abs(dx), Math.Abs(dy));
            return new Point(x1 + (Math.Sign(dx == 0 ? 1 : dx) * size), y1 + (Math.Sign(dy == 0 ? 1 : dy) * size));
        }

        private static Rectangle CreateHandle() => new()
        {
            Width = HandleSize,
            Height = HandleSize,
            Fill = Brushes.White,
            Stroke = Brushes.DodgerBlue,
            StrokeThickness = 1.5,
            IsHitTestVisible = false,
        };
    }
}
