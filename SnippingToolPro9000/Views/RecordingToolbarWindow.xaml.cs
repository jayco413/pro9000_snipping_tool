using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Windowing;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Floating controls for a screen recording: start, pause/resume, stop, discard and audio toggles.
    /// </summary>
    public partial class RecordingToolbarWindow : Window
    {
        private PixelRect _region;
        private PixelRect _monitor;

        public RecordingToolbarWindow(PixelRect region, MonitorInfo monitor, bool microphone, bool systemAudio, bool hasMicrophone, bool hasSystemAudio)
        {
            InitializeComponent();
            _region = region;
            _monitor = monitor.Bounds;
            MicButton.IsChecked = microphone && hasMicrophone;
            MicButton.IsEnabled = hasMicrophone;
            MicButton.ToolTip = hasMicrophone ? "Microphone" : "No microphone found";
            SystemAudioButton.IsChecked = systemAudio && hasSystemAudio;
            SystemAudioButton.IsEnabled = hasSystemAudio;
            SystemAudioButton.ToolTip = hasSystemAudio ? "System audio" : "No audio output device found";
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

        /// <summary>Moves the toolbar to its place around <paramref name="region"/> on <paramref name="monitor"/>.</summary>
        public void SetRegion(PixelRect region, PixelRect monitor)
        {
            _region = region;
            _monitor = monitor;
            Place();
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
            var position = RecordingLayout.ToolbarPosition(_region, _monitor, width, height, 12);
            WindowPlacement.SetBounds(hwnd, new PixelRect(position.X, position.Y, width, height));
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
