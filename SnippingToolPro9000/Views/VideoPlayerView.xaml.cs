using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Plays a recording and provides the start/end selection used by Trim and Export GIF.
    /// </summary>
    public partial class VideoPlayerView : UserControl
    {
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
        private bool _playing;
        private bool _seeking;
        private bool _updatingPosition;

        public VideoPlayerView()
        {
            InitializeComponent();
            _timer.Tick += (_, _) => SyncPosition();
        }

        public event EventHandler<TrimRange>? TrimSaveRequested;

        public event EventHandler<string>? PlaybackFailed;

        public string? Path { get; private set; }

        public TimeSpan Duration { get; private set; }

        public int VideoWidth => Player.NaturalVideoWidth;

        public int VideoHeight => Player.NaturalVideoHeight;

        public bool IsTrimming => TrimPanel.Visibility == Visibility.Visible;

        /// <summary>The selected trim range, or the whole video when trim is not open.</summary>
        public TrimRange? Selection
        {
            get
            {
                if (Duration <= TimeSpan.Zero)
                {
                    return null;
                }

                if (!IsTrimming)
                {
                    return TrimRange.Full(Duration);
                }

                var start = TimeSpan.FromSeconds(TrimStart.Value);
                var end = TimeSpan.FromSeconds(TrimEnd.Value);
                return end > start ? new TrimRange(start, end > Duration ? Duration : end, Duration) : null;
            }
        }

        public void Load(string path)
        {
            Unload();
            Path = path;
            Duration = TimeSpan.Zero;
            Player.Source = new Uri(path);
            Player.Play();
            Player.Pause();
            TrimPanel.Visibility = Visibility.Collapsed;
        }

        /// <summary>Releases the file so it can be moved, trimmed or deleted.</summary>
        public void Unload()
        {
            _timer.Stop();
            Player.Stop();
            Player.Close();
            Player.Source = null;
            _playing = false;
            PlayButton.Content = "";
        }

        public void TogglePlay()
        {
            if (Player.Source == null)
            {
                return;
            }

            if (_playing)
            {
                Player.Pause();
                _timer.Stop();
            }
            else
            {
                if (Position.Value >= Position.Maximum - 0.05)
                {
                    Player.Position = TimeSpan.Zero;
                }

                Player.Play();
                _timer.Start();
            }

            _playing = !_playing;
            PlayButton.Content = _playing ? "" : "";
        }

        /// <summary>Pauses playback, for example when the user switches to another tab.</summary>
        public void Pause()
        {
            if (!_playing)
            {
                return;
            }

            Player.Pause();
            _timer.Stop();
            _playing = false;
            PlayButton.Content = "\uE768";
        }

        public void ShowTrim()
        {
            if (Duration <= TimeSpan.Zero)
            {
                return;
            }

            TrimStart.Maximum = TrimEnd.Maximum = Duration.TotalSeconds;
            TrimStart.Value = 0;
            TrimEnd.Value = Duration.TotalSeconds;
            TrimPanel.Visibility = Visibility.Visible;
            UpdateTrimText();
        }

        private void OnMediaOpened(object sender, RoutedEventArgs e)
        {
            Duration = Player.NaturalDuration.HasTimeSpan ? Player.NaturalDuration.TimeSpan : TimeSpan.Zero;
            Position.Maximum = Math.Max(0.1, Duration.TotalSeconds);
            SyncPosition();
        }

        private void OnMediaEnded(object sender, RoutedEventArgs e)
        {
            _playing = false;
            _timer.Stop();
            Player.Pause();
            PlayButton.Content = "";
            SyncPosition();
        }

        private void OnMediaFailed(object? sender, ExceptionRoutedEventArgs e) => PlaybackFailed?.Invoke(this, e.ErrorException.Message);

        private void OnPlayPause(object sender, RoutedEventArgs e) => TogglePlay();

        private void OnSeekStarted(object sender, DragStartedEventArgs e) => _seeking = true;

        private void OnSeekCompleted(object sender, DragCompletedEventArgs e)
        {
            _seeking = false;
            Player.Position = TimeSpan.FromSeconds(Position.Value);
        }

        private void OnPositionChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_updatingPosition && !_seeking)
            {
                Player.Position = TimeSpan.FromSeconds(e.NewValue);
            }

            TimeText.Text = $"{Format(TimeSpan.FromSeconds(Position.Value))} / {Format(Duration)}";
        }

        private void SyncPosition()
        {
            if (_seeking)
            {
                return;
            }

            _updatingPosition = true;
            Position.Value = Player.Position.TotalSeconds;
            _updatingPosition = false;
            TimeText.Text = $"{Format(Player.Position)} / {Format(Duration)}";
        }

        private void OnTrimChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!IsLoaded || !IsTrimming)
            {
                return;
            }

            // Keep at least a tenth of a second between the handles and preview the frame being moved.
            if (ReferenceEquals(sender, TrimStart) && TrimStart.Value > TrimEnd.Value - 0.1)
            {
                TrimStart.Value = Math.Max(0, TrimEnd.Value - 0.1);
            }
            else if (ReferenceEquals(sender, TrimEnd) && TrimEnd.Value < TrimStart.Value + 0.1)
            {
                TrimEnd.Value = Math.Min(TrimEnd.Maximum, TrimStart.Value + 0.1);
            }

            Player.Position = TimeSpan.FromSeconds(((Slider)sender).Value);
            UpdateTrimText();
        }

        private void UpdateTrimText()
        {
            TrimStartText.Text = Format(TimeSpan.FromSeconds(TrimStart.Value));
            TrimEndText.Text = Format(TimeSpan.FromSeconds(TrimEnd.Value));
            TrimLengthText.Text = $"Length {Format(TimeSpan.FromSeconds(TrimEnd.Value - TrimStart.Value))}";
        }

        private void OnSaveTrim(object sender, RoutedEventArgs e)
        {
            if (Selection is { } range)
            {
                TrimSaveRequested?.Invoke(this, range);
            }
        }

        private void OnCancelTrim(object sender, RoutedEventArgs e) => TrimPanel.Visibility = Visibility.Collapsed;

        private static string Format(TimeSpan time) =>
            time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss\.f", System.Globalization.CultureInfo.InvariantCulture) : time.ToString(@"m\:ss\.f", System.Globalization.CultureInfo.InvariantCulture);
    }
}
