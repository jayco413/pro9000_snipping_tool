using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Windowing;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Floating controls for a screen recording: start, pause/resume, stop, discard and audio toggles.
    /// </summary>
    public partial class RecordingToolbarWindow : Window
    {
        private readonly PixelRect _region;
        private readonly MonitorInfo _monitor;

        public RecordingToolbarWindow(PixelRect region, MonitorInfo monitor, bool microphone, bool systemAudio, bool hasMicrophone)
        {
            InitializeComponent();
            _region = region;
            _monitor = monitor;
            MicButton.IsChecked = microphone && hasMicrophone;
            MicButton.IsEnabled = hasMicrophone;
            MicButton.ToolTip = hasMicrophone ? "Microphone" : "No microphone found";
            SystemAudioButton.IsChecked = systemAudio;
            UpdateAudioGlyphs();
            Left = monitor.Bounds.X;
            Top = monitor.Bounds.Y;
            SourceInitialized += (_, _) => CaptureExclusion.Exclude(new WindowInteropHelper(this).Handle);
            Loaded += (_, _) => Place();
        }

        public event EventHandler? StartRequested;

        public event EventHandler? PauseToggled;

        public event EventHandler? StopRequested;

        public event EventHandler? DiscardRequested;

        public event EventHandler<bool>? MicrophoneToggled;

        public event EventHandler<bool>? SystemAudioToggled;

        public bool Microphone => MicButton.IsChecked == true;

        public bool SystemAudio => SystemAudioButton.IsChecked == true;

        public void SetState(RecordingToolbarState state)
        {
            StartButton.Visibility = state is RecordingToolbarState.Ready or RecordingToolbarState.Countdown ? Visibility.Visible : Visibility.Collapsed;
            StartButton.IsEnabled = state == RecordingToolbarState.Ready;
            var active = state is RecordingToolbarState.Recording or RecordingToolbarState.Paused or RecordingToolbarState.Finishing;
            TimerText.Visibility = PauseButton.Visibility = StopButton.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            PauseButton.Content = state == RecordingToolbarState.Paused ? "" : "";
            PauseButton.ToolTip = state == RecordingToolbarState.Paused ? "Resume" : "Pause";
            PauseButton.IsEnabled = StopButton.IsEnabled = DiscardButton.IsEnabled = state != RecordingToolbarState.Finishing;
            Dispatcher.BeginInvoke(Place);
        }

        public void SetCountdown(int seconds)
        {
            ((System.Windows.Controls.TextBlock)((System.Windows.Controls.StackPanel)StartButton.Content).Children[1]).Text = seconds > 0 ? seconds.ToString(System.Globalization.CultureInfo.InvariantCulture) : "Start";
        }

        public void SetElapsed(TimeSpan elapsed) =>
            TimerText.Text = elapsed.TotalHours >= 1 ? elapsed.ToString(@"h\:mm\:ss", System.Globalization.CultureInfo.InvariantCulture) : elapsed.ToString(@"m\:ss", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Centers the toolbar above the recording area (below it, or inside, when there is no room).</summary>
        private void Place()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            var dpi = VisualTreeHelper.GetDpi(this);
            var width = (int)Math.Ceiling(ActualWidth * dpi.DpiScaleX);
            var height = (int)Math.Ceiling(ActualHeight * dpi.DpiScaleY);
            const int gap = 12;
            var x = _region.X + ((_region.Width - width) / 2);
            int y;
            if (_region.Y - height - gap >= _monitor.Bounds.Y)
            {
                y = _region.Y - height - gap;
            }
            else if (_region.Bottom + height + gap <= _monitor.Bounds.Bottom)
            {
                y = _region.Bottom + gap;
            }
            else
            {
                y = _region.Y + gap;
            }

            x = Math.Clamp(x, _monitor.Bounds.X, Math.Max(_monitor.Bounds.X, _monitor.Bounds.Right - width));
            WindowPlacement.SetBounds(hwnd, new PixelRect(x, y, width, height));
        }

        private void UpdateAudioGlyphs()
        {
            MicButton.Content = MicButton.IsChecked == true ? "" : "";
            SystemAudioButton.Content = SystemAudioButton.IsChecked == true ? "" : "";
        }

        private void OnStart(object sender, RoutedEventArgs e) => StartRequested?.Invoke(this, EventArgs.Empty);

        private void OnPause(object sender, RoutedEventArgs e) => PauseToggled?.Invoke(this, EventArgs.Empty);

        private void OnStop(object sender, RoutedEventArgs e) => StopRequested?.Invoke(this, EventArgs.Empty);

        private void OnDiscard(object sender, RoutedEventArgs e) => DiscardRequested?.Invoke(this, EventArgs.Empty);

        private void OnMic(object sender, RoutedEventArgs e)
        {
            UpdateAudioGlyphs();
            MicrophoneToggled?.Invoke(this, Microphone);
        }

        private void OnSystemAudio(object sender, RoutedEventArgs e)
        {
            UpdateAudioGlyphs();
            SystemAudioToggled?.Invoke(this, SystemAudio);
        }

        private void OnDrag(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape)
            {
                DiscardRequested?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
