using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Capture;

namespace SnippingToolPro9000.Editor
{
    /// <summary>
    /// The markup canvas: base snip, shapes, ink, text actions, ruler and crop, with zoom and undo/redo.
    /// </summary>
    public partial class EditorSurface : UserControl
    {
        private Rect _crop;
        private bool _suppressInkHistory;
        private bool _rulerPlaced;
        private string _penColor = "#FF000000";
        private double _penSize = 4;
        private string _highlighterColor = "#FFFFFF00";
        private double _highlighterSize = 16;

        public EditorSurface()
        {
            InitializeComponent();
            Ink.StrokeCollected += OnStrokeCollected;
            Ink.StrokeErasing += OnStrokeErasing;
            Ink.PreviewMouseLeftButtonDown += OnInkPreviewMouse;
            Ink.PreviewMouseMove += OnInkPreviewMouse;
            Shapes.ActionCreated += (_, action) => History.Push(action);
            Shapes.SelectionChanged += (_, _) => ShapeSelectionChanged?.Invoke(this, EventArgs.Empty);
            SetTool(EditorTool.None);
        }

        public event EventHandler? ZoomChanged;

        public event EventHandler? ToolChanged;

        public event EventHandler? ShapeSelectionChanged;

        public UndoRedoStack History { get; } = new();

        public BitmapSource? Image { get; private set; }

        public bool HasImage => Image != null;

        public EditorTool Tool { get; private set; }

        public double ZoomLevel => Zoom.ScaleX;

        public Rect CropRect => _crop;

        public bool RulerVisible => Ruler.IsActive;

        public ShapeLayer ShapeLayer => Shapes;

        public TextActionsLayer TextActions => TextLayer;

        /// <summary>OCR words for the current image, once recognized (null until then).</summary>
        public IReadOnlyList<OcrWord>? Words { get; private set; }

        public void Load(BitmapSource image)
        {
            ArgumentNullException.ThrowIfNull(image);
            Image = image;
            Words = null;
            BaseImage.Source = image;
            Layers.Width = image.PixelWidth;
            Layers.Height = image.PixelHeight;
            _suppressInkHistory = true;
            Ink.Strokes.Clear();
            _suppressInkHistory = false;
            Shapes.ClearAll();
            Ruler.Visibility = Visibility.Collapsed;
            _rulerPlaced = false;
            _crop = new Rect(0, 0, image.PixelWidth, image.PixelHeight);
            SetViewport(_crop);
            SetTool(EditorTool.None);
            History.Clear();
            Dispatcher.BeginInvoke(FitToWindow, DispatcherPriority.Loaded);
        }

        /// <summary>
        /// Rebuilds a snip saved with the session: base image, ink, shapes and crop. The restored state has no undo
        /// history; the caller decides whether it still counts as unsaved.
        /// </summary>
        public void Restore(BitmapSource image, StrokeCollection? ink, IReadOnlyList<ShapeSpec> shapes, Rect? crop)
        {
            Load(image);
            if (ink != null)
            {
                Ink.Strokes.Add(ink);
            }

            if (shapes.Count > 0)
            {
                Shapes.AddShapes(shapes);
                Shapes.Deselect();
            }

            var bounds = new Rect(0, 0, image.PixelWidth, image.PixelHeight);
            if (crop is { } c && bounds.Contains(c) && c.Width >= 1 && c.Height >= 1)
            {
                SetCrop(c);
            }

            History.Clear();
        }

        /// <summary>The pen and highlighter strokes, for saving with the session.</summary>
        public StrokeCollection InkStrokes => Ink.Strokes;

        public void SetTool(EditorTool tool)
        {
            if (Tool == EditorTool.Crop && tool != EditorTool.Crop)
            {
                CancelCrop();
            }

            Tool = tool;
            var inking = tool is EditorTool.Pen or EditorTool.Highlighter or EditorTool.Eraser;
            Ink.IsHitTestVisible = inking;
            Ink.EditingMode = tool switch
            {
                EditorTool.Pen or EditorTool.Highlighter => InkCanvasEditingMode.Ink,
                EditorTool.Eraser => InkCanvasEditingMode.EraseByStroke,
                _ => InkCanvasEditingMode.None,
            };
            ApplyInkAttributes();
            Shapes.IsHitTestVisible = tool == EditorTool.Shapes;
            Shapes.Background = tool == EditorTool.Shapes ? Brushes.Transparent : null;
            if (tool != EditorTool.Shapes)
            {
                Shapes.Deselect();
            }

            TextLayer.Visibility = tool == EditorTool.TextActions ? Visibility.Visible : Visibility.Collapsed;
            if (tool == EditorTool.Crop)
            {
                BeginCrop();
            }

            ToolChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetPen(string color, double size)
        {
            _penColor = color;
            _penSize = size;
            ApplyInkAttributes();
        }

        public void SetHighlighter(string color, double size)
        {
            _highlighterColor = color;
            _highlighterSize = size;
            ApplyInkAttributes();
        }

        public void SetWords(IReadOnlyList<OcrWord> words)
        {
            Words = words;
            if (Image != null)
            {
                TextLayer.SetWords(words, new Size(Image.PixelWidth, Image.PixelHeight));
            }
        }

        /// <summary>Covers the matches with opaque boxes as a single undoable step.</summary>
        public int Redact(IReadOnlyList<SensitiveTextMatch> matches)
        {
            var boxes = matches
                .SelectMany(m => m.Words)
                .Select(w => new ShapeSpec(ShapeKind.Redaction, w.Bounds.X - 2, w.Bounds.Y - 2, w.Bounds.Right + 2, w.Bounds.Bottom + 2, "#FF000000", "#FF000000", 0))
                .ToList();
            if (boxes.Count > 0)
            {
                Shapes.AddShapes(boxes);
            }

            return boxes.Count;
        }

        public void InsertEmoji(string emoji)
        {
            if (Image == null)
            {
                return;
            }

            var size = Math.Clamp(Math.Min(_crop.Width, _crop.Height) / 4, 32, 160);
            var x = _crop.X + ((_crop.Width - size) / 2);
            var y = _crop.Y + ((_crop.Height - size) / 2);
            Shapes.AddShape(new ShapeSpec(ShapeKind.Emoji, x, y, x + size, y + size, "#FF000000", null, 0, emoji));
        }

        public void ToggleRuler()
        {
            if (Image == null)
            {
                return;
            }

            if (!_rulerPlaced)
            {
                Ruler.Center(new Size(Image.PixelWidth, Image.PixelHeight));
                _rulerPlaced = true;
            }

            Ruler.Visibility = Ruler.IsActive ? Visibility.Collapsed : Visibility.Visible;
        }

        public bool Undo()
        {
            _suppressInkHistory = true;
            try
            {
                return History.Undo();
            }
            finally
            {
                _suppressInkHistory = false;
            }
        }

        public bool Redo()
        {
            _suppressInkHistory = true;
            try
            {
                return History.Redo();
            }
            finally
            {
                _suppressInkHistory = false;
            }
        }

        public void ApplyCrop()
        {
            if (Tool != EditorTool.Crop)
            {
                return;
            }

            var r = Cropper.CropRect;
            var next = new Rect(Math.Round(r.X), Math.Round(r.Y), Math.Max(1, Math.Round(r.Width)), Math.Max(1, Math.Round(r.Height)));
            var previous = _crop;
            Cropper.Visibility = Visibility.Collapsed;
            Tool = EditorTool.None;
            if (next != previous)
            {
                _crop = next;
                History.Push(new DelegateAction(() => SetCrop(previous), () => SetCrop(next)));
            }

            SetViewport(_crop);
            SetTool(EditorTool.None);
            FitToWindow();
        }

        public void SetZoom(double zoom)
        {
            zoom = Math.Clamp(zoom, ZoomCalculator.MinZoom, ZoomCalculator.MaxZoom);
            Zoom.ScaleX = Zoom.ScaleY = zoom;
            RenderOptions.SetBitmapScalingMode(BaseImage, zoom >= 2 ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ZoomIn() => SetZoom(ZoomCalculator.ZoomIn(ZoomLevel));

        public void ZoomOut() => SetZoom(ZoomCalculator.ZoomOut(ZoomLevel));

        public void ActualSize() => SetZoom(1);

        public void FitToWindow()
        {
            if (Image == null)
            {
                return;
            }

            SetZoom(ZoomCalculator.FitToWindow(Viewport.Width, Viewport.Height, Scroller.ViewportWidth - 48, Scroller.ViewportHeight - 48));
        }

        /// <summary>
        /// Flattens image, shapes and ink into one bitmap, cropped to the crop rectangle.
        /// </summary>
        public BitmapSource? RenderComposite()
        {
            if (Image == null)
            {
                return null;
            }

            var hidden = new List<(UIElement Element, Visibility Visibility)>();
            foreach (UIElement element in new UIElement[] { TextLayer, Ruler, Cropper })
            {
                hidden.Add((element, element.Visibility));
                element.Visibility = Visibility.Collapsed;
            }

            Shapes.SetChromeHidden(true);
            Layers.UpdateLayout();
            try
            {
                var width = Image.PixelWidth;
                var height = Image.PixelHeight;
                var bounds = new Rect(0, 0, width, height);
                var visual = new DrawingVisual();
                using (var dc = visual.RenderOpen())
                {
                    var brush = new VisualBrush(Layers)
                    {
                        Stretch = Stretch.None,
                        AlignmentX = AlignmentX.Left,
                        AlignmentY = AlignmentY.Top,
                        ViewboxUnits = BrushMappingMode.Absolute,
                        Viewbox = bounds,
                        ViewportUnits = BrushMappingMode.Absolute,
                        Viewport = bounds,
                    };
                    dc.DrawRectangle(brush, null, bounds);
                }

                var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                target.Render(visual);
                var crop = new Int32Rect((int)_crop.X, (int)_crop.Y, (int)_crop.Width, (int)_crop.Height);
                return ImageNormalizer.To96Dpi(new CroppedBitmap(target, crop));
            }
            finally
            {
                foreach (var (element, visibility) in hidden)
                {
                    element.Visibility = visibility;
                }

                Shapes.SetChromeHidden(false);
            }
        }

        private void BeginCrop()
        {
            if (Image == null)
            {
                return;
            }

            var full = new Rect(0, 0, Image.PixelWidth, Image.PixelHeight);
            Ink.IsHitTestVisible = false;
            SetViewport(full);
            Cropper.Begin(full, _crop);
            Cropper.Visibility = Visibility.Visible;
            FitToWindow();
        }

        private void CancelCrop()
        {
            Cropper.Visibility = Visibility.Collapsed;
            SetViewport(_crop);
        }

        private void SetCrop(Rect crop)
        {
            _crop = crop;
            SetViewport(crop);
        }

        private void SetViewport(Rect r)
        {
            Viewport.Width = r.Width;
            Viewport.Height = r.Height;
            Canvas.SetLeft(Layers, -r.X);
            Canvas.SetTop(Layers, -r.Y);
        }

        private void ApplyInkAttributes()
        {
            var highlighter = Tool == EditorTool.Highlighter;
            var color = BrushFactory.ToColor(highlighter ? _highlighterColor : _penColor, Colors.Black);
            var size = highlighter ? _highlighterSize : _penSize;
            Ink.DefaultDrawingAttributes = new DrawingAttributes
            {
                Color = color,
                Width = highlighter ? Math.Max(2, size / 3) : size,
                Height = size,
                IsHighlighter = highlighter,
                StylusTip = highlighter ? StylusTip.Rectangle : StylusTip.Ellipse,
                FitToCurve = !highlighter,
                IgnorePressure = false,
            };
        }

        private void OnStrokeCollected(object sender, InkCanvasStrokeCollectedEventArgs e)
        {
            var stroke = e.Stroke;
            Ruler.TrySnap(stroke);
            History.Push(new DelegateAction(
                () => Ink.Strokes.Remove(stroke),
                () => Ink.Strokes.Add(stroke)));
        }

        private void OnStrokeErasing(object sender, InkCanvasStrokeErasingEventArgs e)
        {
            if (_suppressInkHistory)
            {
                return;
            }

            var stroke = e.Stroke;
            History.Push(new DelegateAction(
                () => Ink.Strokes.Add(stroke),
                () => Ink.Strokes.Remove(stroke)));
        }

        private void OnInkPreviewMouse(object sender, MouseEventArgs e)
        {
            // The eraser also removes shapes, which live on a layer under the ink canvas.
            if (Tool == EditorTool.Eraser && e.LeftButton == MouseButtonState.Pressed)
            {
                Shapes.EraseAt(e.GetPosition(Shapes));
            }
        }

        private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Image == null || (Ruler.IsActive && Ruler.IsMouseOver))
            {
                // Over the ruler the wheel rotates it instead.
                return;
            }

            e.Handled = true;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                // Shift+wheel pans sideways, since the plain wheel now zooms.
                Scroller.ScrollToHorizontalOffset(Scroller.HorizontalOffset - e.Delta);
                return;
            }

            var before = ZoomLevel;
            var after = e.Delta > 0 ? ZoomCalculator.ZoomIn(before) : ZoomCalculator.ZoomOut(before);
            if (Math.Abs(after - before) < 1e-6)
            {
                return;
            }

            var pointer = e.GetPosition(Scroller);
            var (h, v) = (Scroller.HorizontalOffset, Scroller.VerticalOffset);
            SetZoom(after);
            Scroller.UpdateLayout();
            Scroller.ScrollToHorizontalOffset(ZoomCalculator.AnchoredOffset(h, pointer.X, before, after));
            Scroller.ScrollToVerticalOffset(ZoomCalculator.AnchoredOffset(v, pointer.Y, before, after));
        }
    }
}
