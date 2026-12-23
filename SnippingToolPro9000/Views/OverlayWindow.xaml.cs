using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Capture;
using SnippingToolPro9000.Domain.Models;
using CaptureMode = SnippingToolPro9000.Domain.Models.CaptureMode;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Windowing;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Covers one monitor with the frozen desktop image and handles selection for every capture mode.
    /// </summary>
    public partial class OverlayWindow : Window
    {
        private const int MinSelectionPixels = 3;
        private readonly OverlaySession _session;
        private readonly List<Point> _freeform = new();
        private Point? _dragStart;
        private int _magnifierSamples = 11;

        public OverlayWindow(OverlaySession session, MonitorInfo monitor)
        {
            InitializeComponent();
            _session = session;
            Monitor = monitor;

            // Start on the target monitor (in rough DIPs) so the window is created with that monitor's DPI;
            // exact physical bounds are applied once the handle exists.
            Left = monitor.Bounds.X;
            Top = monitor.Bounds.Y;
            Width = monitor.Bounds.Width;
            Height = monitor.Bounds.Height;

            var local = monitor.Bounds.Offset(-session.Screen.Bounds.X, -session.Screen.Bounds.Y);
            var crop = new CroppedBitmap(session.Screen.Image, new Int32Rect(local.X, local.Y, local.Width, local.Height));
            crop.Freeze();
            ScreenImage.Source = crop;
            Toolbar.Visibility = monitor == session.ToolbarMonitor ? Visibility.Visible : Visibility.Collapsed;

            SourceInitialized += (_, _) => ApplyBounds();
            DpiChanged += (_, _) => Dispatcher.BeginInvoke(ApplyBounds);
            Loaded += (_, _) => RefreshState();
            SizeChanged += (_, _) =>
            {
                if (_dragStart == null)
                {
                    UpdateDim();
                }
            };
            session.StateChanged += OnSessionStateChanged;
            Closed += (_, _) => session.StateChanged -= OnSessionStateChanged;

            ScreenImage.MouseLeftButtonDown += OnMouseDown;
            ScreenImage.MouseMove += OnMouseMove;
            ScreenImage.MouseLeftButtonUp += OnMouseUp;
            MouseWheel += OnMouseWheel;
            KeyDown += OnKeyDown;

            // Alt+F4 closes a borderless window too; treat it as cancel so the session (and the app's capture lock) ends.
            Closed += (_, _) => _session.Cancel();
        }

        public MonitorInfo Monitor { get; }

        private double ScaleX => ActualWidth > 0 ? Monitor.Bounds.Width / ActualWidth : 1;

        private double ScaleY => ActualHeight > 0 ? Monitor.Bounds.Height / ActualHeight : 1;

        private Rect FullRect => new(0, 0, ActualWidth, ActualHeight);

        private void ApplyBounds()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                WindowPlacement.SetBounds(hwnd, Monitor.Bounds);
            }
        }

        private void OnSessionStateChanged(object? sender, EventArgs e) => RefreshState();

        private void RefreshState()
        {
            var action = _session.Action;
            var mode = _session.Mode;
            var recording = action == OverlayAction.Record;
            RectangleButton.IsChecked = action is OverlayAction.Snip or OverlayAction.Record && mode == CaptureMode.Rectangle;
            FreeformButton.IsChecked = action == OverlayAction.Snip && mode == CaptureMode.Freeform;
            WindowButton.IsChecked = action is OverlayAction.Snip or OverlayAction.Record && mode == CaptureMode.Window;
            ScrollingButton.IsChecked = action == OverlayAction.Snip && mode == CaptureMode.Scrolling;
            FullScreenButton.IsChecked = action is OverlayAction.Snip or OverlayAction.Record && mode == CaptureMode.FullScreen;
            TextExtractorButton.IsChecked = action == OverlayAction.TextExtractor;
            ColorPickerButton.IsChecked = action == OverlayAction.ColorPicker;
            var snipOnly = recording ? Visibility.Collapsed : Visibility.Visible;
            FreeformButton.Visibility = snipOnly;
            ScrollingButton.Visibility = snipOnly;
            TextExtractorButton.Visibility = snipOnly;
            ColorPickerButton.Visibility = snipOnly;
            ToolSeparator.Visibility = snipOnly;

            ResetSelection();
            UpdateDim();
        }

        /// <summary>Dims the whole monitor, except where the current mode shows the capture target undimmed.</summary>
        private void UpdateDim()
        {
            var action = _session.Action;
            var mode = _session.Mode;
            Magnifier.Visibility = action == OverlayAction.ColorPicker && IsMouseOver ? Visibility.Visible : Visibility.Collapsed;
            if (action == OverlayAction.ColorPicker)
            {
                Dim.Data = null;
            }
            else if (mode == CaptureMode.FullScreen && action != OverlayAction.TextExtractor)
            {
                // The monitor under the pointer is shown undimmed; the others stay dim.
                Dim.Data = IsMouseOver ? null : new RectangleGeometry(FullRect);
            }
            else
            {
                Dim.Data = new RectangleGeometry(FullRect);
            }

            UpdateHover(Mouse.GetPosition(this));
        }

        private void ResetSelection()
        {
            _dragStart = null;
            _freeform.Clear();
            FreeformLine.Points = new PointCollection();
            SelectionRect.Visibility = Visibility.Collapsed;
            SizeLabel.Visibility = Visibility.Collapsed;
            HoverRect.Visibility = Visibility.Collapsed;
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            var p = e.GetPosition(this);
            switch (EffectiveMode)
            {
                case CaptureMode.Rectangle:
                case CaptureMode.Freeform:
                    _dragStart = p;
                    _freeform.Clear();
                    _freeform.Add(p);
                    ScreenImage.CaptureMouse();
                    break;
            }

            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            var p = e.GetPosition(this);
            if (_session.Action == OverlayAction.ColorPicker)
            {
                UpdateMagnifier(p);
                return;
            }

            if (_dragStart is not { } start || e.LeftButton != MouseButtonState.Pressed)
            {
                UpdateHover(p);
                return;
            }

            if (EffectiveMode == CaptureMode.Freeform)
            {
                _freeform.Add(p);
                FreeformLine.Points.Add(p);
                if (FreeformLine.Points.Count == 1)
                {
                    FreeformLine.Points.Insert(0, start);
                }

                var geometry = FreeformGeometry(_freeform);
                Dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(FullRect), geometry);
                return;
            }

            var rect = new Rect(start, p);
            Canvas.SetLeft(SelectionRect, rect.X);
            Canvas.SetTop(SelectionRect, rect.Y);
            SelectionRect.Width = rect.Width;
            SelectionRect.Height = rect.Height;
            SelectionRect.Visibility = Visibility.Visible;
            Dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(FullRect), new RectangleGeometry(rect));
            var px = ToPixels(rect);
            SizeText.Text = $"{px.Width} × {px.Height}";
            SizeLabel.Visibility = Visibility.Visible;
            Canvas.SetLeft(SizeLabel, rect.X);
            Canvas.SetTop(SizeLabel, rect.Bottom + 6 > ActualHeight - 24 ? rect.Y - 26 : rect.Bottom + 6);
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            ScreenImage.ReleaseMouseCapture();
            var p = e.GetPosition(this);
            switch (_session.Action == OverlayAction.ColorPicker ? (CaptureMode?)null : EffectiveMode)
            {
                case null:
                    CompleteColorPick(p);
                    break;
                case CaptureMode.Rectangle when _dragStart is { } start:
                    var region = ToPixels(new Rect(start, p));
                    if (region.Width >= MinSelectionPixels && region.Height >= MinSelectionPixels)
                    {
                        Complete(CaptureMode.Rectangle, region, null);
                        return;
                    }

                    break;
                case CaptureMode.Freeform when _freeform.Count > 2:
                    var path = _freeform.Select(ToPixelPoint).ToList();
                    var bounds = PixelRect.Bounding(path);
                    if (bounds.Width >= MinSelectionPixels && bounds.Height >= MinSelectionPixels)
                    {
                        Complete(CaptureMode.Freeform, bounds, path);
                        return;
                    }

                    break;
                case CaptureMode.Window:
                    var window = WindowHitTester.FindAt(_session.Windows, ToPixelPoint(p));
                    if (window != null)
                    {
                        var clipped = window.Bounds.Intersect(_session.Screen.Bounds);
                        if (!clipped.IsEmpty)
                        {
                            // A recording follows the window itself, so it keeps the window's full bounds.
                            var area = _session.Action == OverlayAction.Record ? window.Bounds : clipped;
                            _session.Complete(new OverlayResult(_session.Action, CaptureMode.Window, area, null, Monitor, _session.Screen, null) { TargetWindow = window });
                            return;
                        }
                    }

                    break;
                case CaptureMode.FullScreen:
                    Complete(CaptureMode.FullScreen, Monitor.Bounds, null);
                    return;
                case CaptureMode.Scrolling:
                    if (FindScrollTarget(p) is { } target)
                    {
                        _session.Complete(new OverlayResult(_session.Action, CaptureMode.Scrolling, target.Bounds, null, Monitor, _session.Screen, null) { ScrollTarget = target });
                        return;
                    }

                    break;
            }

            RefreshState();
        }

        private void UpdateHover(Point p)
        {
            HoverRect.Visibility = Visibility.Collapsed;
            if (_session.Action == OverlayAction.ColorPicker || !IsMouseOver)
            {
                return;
            }

            if (EffectiveMode is CaptureMode.Window or CaptureMode.Scrolling)
            {
                var bounds = EffectiveMode == CaptureMode.Scrolling
                    ? FindScrollTarget(p)?.Bounds
                    : WindowHitTester.FindAt(_session.Windows, ToPixelPoint(p))?.Bounds;
                if (bounds is not { } target)
                {
                    Dim.Data = new RectangleGeometry(FullRect);
                    return;
                }

                var rect = ToDips(target);
                Canvas.SetLeft(HoverRect, rect.X);
                Canvas.SetTop(HoverRect, rect.Y);
                HoverRect.Width = rect.Width;
                HoverRect.Height = rect.Height;
                HoverRect.Visibility = Visibility.Visible;
                Dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(FullRect), new RectangleGeometry(rect));
            }
            else if (EffectiveMode == CaptureMode.FullScreen)
            {
                Dim.Data = null;
            }
        }

        private void UpdateMagnifier(Point p)
        {
            Magnifier.Visibility = Visibility.Visible;
            var center = ToPixelPoint(p);
            var half = _magnifierSamples / 2;
            var screen = _session.Screen;
            var sample = new PixelRect(center.X - half, center.Y - half, _magnifierSamples, _magnifierSamples)
                .Intersect(screen.Bounds)
                .Offset(-screen.Bounds.X, -screen.Bounds.Y);
            if (!sample.IsEmpty)
            {
                MagnifierImage.Source = new CroppedBitmap(screen.Image, new Int32Rect(sample.X, sample.Y, sample.Width, sample.Height));
            }

            MagnifierCenter.Width = MagnifierCenter.Height = 121.0 / _magnifierSamples;
            var color = ReadPixel(center);
            MagnifierSwatch.Background = new SolidColorBrush(color);
            MagnifierText.Text = ColorFormatter.Format(color.R, color.G, color.B, App.Services.Settings.ColorPickerFormat);

            var left = p.X + 20 + Magnifier.ActualWidth > ActualWidth ? p.X - 20 - Magnifier.ActualWidth : p.X + 20;
            var top = p.Y + 20 + Magnifier.ActualHeight > ActualHeight ? p.Y - 20 - Magnifier.ActualHeight : p.Y + 20;
            Canvas.SetLeft(Magnifier, left);
            Canvas.SetTop(Magnifier, top);
        }

        private Color ReadPixel(PixelPoint point)
        {
            var screen = _session.Screen;
            var x = Math.Clamp(point.X - screen.Bounds.X, 0, screen.Image.PixelWidth - 1);
            var y = Math.Clamp(point.Y - screen.Bounds.Y, 0, screen.Image.PixelHeight - 1);
            var pixel = new byte[4];
            screen.Image.CopyPixels(new Int32Rect(x, y, 1, 1), pixel, 4, 0);
            return Color.FromRgb(pixel[2], pixel[1], pixel[0]);
        }

        private void CompleteColorPick(Point p)
        {
            var point = ToPixelPoint(p);
            _session.Complete(new OverlayResult(OverlayAction.ColorPicker, _session.Mode, new PixelRect(point.X, point.Y, 1, 1), null, Monitor, _session.Screen, ReadPixel(point)));
        }

        private void Complete(CaptureMode mode, PixelRect region, IReadOnlyList<PixelPoint>? path) =>
            _session.Complete(new OverlayResult(_session.Action, mode, region, path, Monitor, _session.Screen, null));

        private CaptureMode EffectiveMode => _session.Action == OverlayAction.TextExtractor ? CaptureMode.Rectangle : _session.Mode;

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_session.Action != OverlayAction.ColorPicker)
            {
                return;
            }

            // Fewer samples = higher zoom. Keep the count odd so one pixel sits in the center.
            _magnifierSamples = Math.Clamp(_magnifierSamples + (e.Delta > 0 ? -2 : 2), 5, 31);
            UpdateMagnifier(e.GetPosition(this));
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
            if (e.Key == Key.Escape)
            {
                _session.Cancel();
            }
            else if (_session.Action == OverlayAction.ColorPicker && ctrl && (e.Key is Key.OemPlus or Key.Add or Key.OemMinus or Key.Subtract))
            {
                _magnifierSamples = Math.Clamp(_magnifierSamples + (e.Key is Key.OemPlus or Key.Add ? -2 : 2), 5, 31);
                UpdateMagnifier(Mouse.GetPosition(this));
            }
            else if (e.Key == Key.Enter && _session.Action == OverlayAction.ColorPicker)
            {
                CompleteColorPick(Mouse.GetPosition(this));
            }
            else if (Keyboard.Modifiers == ModifierKeys.Shift && e.Key is Key.Left or Key.Right)
            {
                // Shift+arrow cycles the modes the toolbar shows.
                var modes = _session.Action == OverlayAction.Record
                    ? RecordingLayout.Modes
                    : new[] { CaptureMode.Rectangle, CaptureMode.Freeform, CaptureMode.Window, CaptureMode.FullScreen, CaptureMode.Scrolling };
                var index = Math.Max(0, modes.ToList().IndexOf(_session.Mode));
                index = (index + (e.Key == Key.Right ? 1 : modes.Count - 1)) % modes.Count;
                _session.SetMode(modes[index]);
            }
        }

        // NOTE: mouse capture during a drag also raises enter/leave, so these must never reset an in-progress selection.
        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            if (_dragStart == null)
            {
                UpdateDim();
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_dragStart == null)
            {
                UpdateDim();
            }
        }

        private void OnRectangle(object sender, RoutedEventArgs e) => _session.SetMode(CaptureMode.Rectangle);

        private void OnFreeform(object sender, RoutedEventArgs e) => _session.SetMode(CaptureMode.Freeform);

        private void OnWindow(object sender, RoutedEventArgs e) => _session.SetMode(CaptureMode.Window);

        private void OnFullScreen(object sender, RoutedEventArgs e) => _session.SetMode(CaptureMode.FullScreen);

        private void OnScrolling(object sender, RoutedEventArgs e) => _session.SetMode(CaptureMode.Scrolling);

        /// <summary>The scrolling area of the window under <paramref name="p"/>, kept to what is on screen.</summary>
        private ScrollTarget? FindScrollTarget(Point p)
        {
            var point = ToPixelPoint(p);
            var window = WindowHitTester.FindAt(_session.Windows, point);
            if (window == null)
            {
                return null;
            }

            var target = App.Services.ScrollTargets.Find(window, point);
            var visible = target.Bounds.Intersect(_session.Screen.Bounds);
            return visible.IsEmpty || !visible.Contains(point) ? null : target with { Bounds = visible };
        }

        private void OnTextExtractor(object sender, RoutedEventArgs e) => _session.SetAction(OverlayAction.TextExtractor);

        private void OnColorPicker(object sender, RoutedEventArgs e) => _session.SetAction(OverlayAction.ColorPicker);

        private void OnClose(object sender, RoutedEventArgs e) => _session.Cancel();

        private static Geometry FreeformGeometry(IReadOnlyList<Point> points)
        {
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(points[0], true, true);
                ctx.PolyLineTo(points.Skip(1).ToList(), true, false);
            }

            geometry.Freeze();
            return geometry;
        }

        private PixelPoint ToPixelPoint(Point p) =>
            new(Monitor.Bounds.X + (int)Math.Round(p.X * ScaleX), Monitor.Bounds.Y + (int)Math.Round(p.Y * ScaleY));

        private PixelRect ToPixels(Rect r) =>
            PixelRect.FromCorners(ToPixelPoint(r.TopLeft), ToPixelPoint(r.BottomRight));

        private Rect ToDips(PixelRect r) =>
            new((r.X - Monitor.Bounds.X) / ScaleX, (r.Y - Monitor.Bounds.Y) / ScaleY, r.Width / ScaleX, r.Height / ScaleY);
    }
}
