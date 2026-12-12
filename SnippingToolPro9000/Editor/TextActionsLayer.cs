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
    /// Text actions overlay: dims the snip, highlights recognized words and lets the user drag-select text.
    /// </summary>
    public sealed class TextActionsLayer : Canvas
    {
        private readonly Rectangle _dim = new() { Fill = new SolidColorBrush(Color.FromArgb(0x66, 0, 0, 0)), IsHitTestVisible = false };
        private readonly List<Rectangle> _wordBoxes = new();
        private IReadOnlyList<OcrWord> _words = Array.Empty<OcrWord>();
        private int? _anchor;
        private int? _focus;

        public TextActionsLayer()
        {
            Background = Brushes.Transparent;
            Cursor = Cursors.IBeam;
            Children.Add(_dim);
        }

        public event EventHandler? SelectionChanged;

        public bool HasSelection => _anchor != null && _focus != null;

        public IReadOnlyList<OcrWord> Words => _words;

        public void SetWords(IReadOnlyList<OcrWord> words, Size imageSize)
        {
            _words = words;
            _anchor = _focus = null;
            foreach (var box in _wordBoxes)
            {
                Children.Remove(box);
            }

            _wordBoxes.Clear();
            Width = imageSize.Width;
            Height = imageSize.Height;
            _dim.Width = imageSize.Width;
            _dim.Height = imageSize.Height;
            foreach (var word in words)
            {
                var box = new Rectangle
                {
                    Width = word.Bounds.Width + 4,
                    Height = word.Bounds.Height + 4,
                    RadiusX = 2,
                    RadiusY = 2,
                    IsHitTestVisible = false,
                };
                SetLeft(box, word.Bounds.X - 2);
                SetTop(box, word.Bounds.Y - 2);
                _wordBoxes.Add(box);
                Children.Add(box);
            }

            Paint();
        }

        public string SelectedText(bool removeLineBreaks) =>
            HasSelection ? OcrTextComposer.ComposeRange(_words, _anchor!.Value, _focus!.Value, removeLineBreaks) : string.Empty;

        public void SelectAll()
        {
            if (_words.Count == 0)
            {
                return;
            }

            _anchor = 0;
            _focus = _words.Count - 1;
            Paint();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ClearSelection()
        {
            _anchor = _focus = null;
            Paint();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            var index = NearestWord(e.GetPosition(this));
            _anchor = _focus = index;
            if (index != null)
            {
                CaptureMouse();
            }

            Paint();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_anchor == null || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            var index = NearestWord(e.GetPosition(this));
            if (index != null && index != _focus)
            {
                _focus = index;
                Paint();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            ReleaseMouseCapture();
        }

        private int? NearestWord(Point p)
        {
            int? best = null;
            var bestDistance = double.MaxValue;
            for (var i = 0; i < _words.Count; i++)
            {
                var b = _words[i].Bounds;
                var dx = Math.Max(Math.Max(b.X - p.X, 0), p.X - b.Right);
                var dy = Math.Max(Math.Max(b.Y - p.Y, 0), p.Y - b.Bottom);

                // Weight vertical distance more so dragging stays on the line under the pointer.
                var distance = (dx * dx) + (dy * dy * 4);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            return best;
        }

        private void Paint()
        {
            var low = HasSelection ? Math.Min(_anchor!.Value, _focus!.Value) : -1;
            var high = HasSelection ? Math.Max(_anchor!.Value, _focus!.Value) : -2;
            var normal = (Brush)Application.Current.Resources["WordHighlight"];
            var selected = (Brush)Application.Current.Resources["WordSelected"];
            for (var i = 0; i < _wordBoxes.Count; i++)
            {
                _wordBoxes[i].Fill = i >= low && i <= high ? selected : normal;
            }
        }
    }
}
