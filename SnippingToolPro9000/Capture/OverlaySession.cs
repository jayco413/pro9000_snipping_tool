using System.Windows;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Capture;
using SnippingToolPro9000.Platform.Windowing;
using SnippingToolPro9000.Views;

namespace SnippingToolPro9000.Capture
{
    /// <summary>
    /// One capture overlay run: a frozen desktop, one overlay window per monitor, and the shared mode/action state.
    /// </summary>
    public sealed class OverlaySession
    {
        private readonly TaskCompletionSource<OverlayResult?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly List<OverlayWindow> _windows = new();

        public OverlaySession(CapturedScreen screen, IReadOnlyList<MonitorInfo> monitors, IReadOnlyList<WindowInfo> windows, OverlayAction action, CaptureMode mode, PixelPoint cursor)
        {
            Screen = screen;
            Monitors = monitors;
            Windows = windows;
            Action = action;
            Mode = action == OverlayAction.Record && mode is not (CaptureMode.Rectangle or CaptureMode.FullScreen) ? CaptureMode.Rectangle : mode;
            ToolbarMonitor = monitors.FirstOrDefault(m => m.Bounds.Contains(cursor)) ?? monitors.First(m => m.IsPrimary);
        }

        public event EventHandler? StateChanged;

        public CapturedScreen Screen { get; }

        public IReadOnlyList<MonitorInfo> Monitors { get; }

        public IReadOnlyList<WindowInfo> Windows { get; }

        public MonitorInfo ToolbarMonitor { get; }

        public OverlayAction Action { get; private set; }

        public CaptureMode Mode { get; private set; }

        /// <summary>
        /// Shows the overlays and waits for a selection; null means the user canceled.
        /// </summary>
        public Task<OverlayResult?> RunAsync()
        {
            foreach (var monitor in Monitors)
            {
                var window = new OverlayWindow(this, monitor);
                _windows.Add(window);
                window.Show();
            }

            var primary = _windows.FirstOrDefault(w => w.Monitor == ToolbarMonitor) ?? _windows[0];
            WindowPlacement.ForceForeground(new System.Windows.Interop.WindowInteropHelper(primary).Handle);
            primary.Activate();
            primary.Focus();
            return _completion.Task;
        }

        public void SetMode(CaptureMode mode)
        {
            Mode = mode;
            if (Action is OverlayAction.ColorPicker or OverlayAction.TextExtractor)
            {
                Action = OverlayAction.Snip;
            }

            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetAction(OverlayAction action)
        {
            // Toggling the active auxiliary tool off returns to snipping.
            Action = Action == action ? OverlayAction.Snip : action;
            if (Action == OverlayAction.TextExtractor)
            {
                Mode = CaptureMode.Rectangle;
            }

            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Complete(OverlayResult result) => Finish(result);

        public void Cancel() => Finish(null);

        private void Finish(OverlayResult? result)
        {
            if (_completion.Task.IsCompleted)
            {
                return;
            }

            // Complete first: closing a window raises its Closed handler, which calls Cancel() and re-enters here.
            var windows = _windows.ToList();
            _windows.Clear();
            _completion.TrySetResult(result);
            foreach (var window in windows)
            {
                window.Close();
            }
        }
    }
}
