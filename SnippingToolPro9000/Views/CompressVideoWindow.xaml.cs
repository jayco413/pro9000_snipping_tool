using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Media;
using SnippingToolPro9000.Platform.Storage;
using SnippingToolPro9000.Services;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Re-encodes the recording (or the trim selection) so the MP4 is at or under a size the user picks, to a file
    /// or the clipboard.
    /// </summary>
    public partial class CompressVideoWindow : Window
    {
        private readonly AppServices _services;
        private readonly string _videoPath;
        private readonly TrimRange _range;
        private VideoSource? _source;
        private CancellationTokenSource? _cts;
        private bool _busy;
        private bool _closeWhenStopped;

        public CompressVideoWindow(AppServices services, string videoPath, TrimRange range)
        {
            InitializeComponent();
            _services = services;
            _videoPath = videoPath;
            _range = range;
            foreach (var preset in VideoSizeDefaults.Presets)
            {
                var button = new Button { Style = (Style)FindResource("TextButton"), Content = $"{preset:0} MB", Margin = new Thickness(0, 0, 4, 0) };
                button.Click += (_, _) => SizeBox.Text = preset.ToString(CultureInfo.CurrentCulture);
                PresetPanel.Children.Add(button);
            }

            var what = range.IsFull ? "the recording" : "the trimmed part";
            InfoText.Text = $"Makes a copy of {what} ({FormatLength(range.Length)}, {CurrentSizeText()}) that is at or under the size you choose. "
                + "Smaller sizes lower the picture size and quality. 1 MB is 1,000,000 bytes.";
            SizeBox.Text = services.Settings.CompressTargetMegabytes.ToString(CultureInfo.CurrentCulture);
            Loaded += async (_, _) => await LoadSourceAsync();
            Closing += (_, e) =>
            {
                if (_busy)
                {
                    // Stop the encoder; the window closes once it has let go of its files.
                    e.Cancel = true;
                    _closeWhenStopped = true;
                    _cts?.Cancel();
                    StatusText.Text = "Stopping…";
                }
            };
        }

        private async Task LoadSourceAsync()
        {
            try
            {
                _source = await _services.VideoCompressor.ProbeAsync(_videoPath, _range);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            {
                StatusText.Text = $"Couldn't read the video: {ex.Message}";
            }

            UpdateEstimate();
        }

        private void OnSizeChanged(object sender, TextChangedEventArgs e) => UpdateEstimate();

        private bool TryGetTarget(out double megabytes) => VideoSizePlanner.TryParseMegabytes(SizeBox.Text, CultureInfo.CurrentCulture, out megabytes);

        private void UpdateEstimate()
        {
            if (!IsInitialized || EstimateText == null)
            {
                return;
            }

            var valid = TryGetTarget(out var megabytes);
            SaveButton.IsEnabled = CopyButton.IsEnabled = valid && !_busy;
            if (!valid)
            {
                EstimateText.Text = $"Enter a size between {VideoSizePlanner.MinMegabytes} and {VideoSizePlanner.MaxMegabytes:N0} MB.";
                return;
            }

            if (_source == null)
            {
                EstimateText.Text = string.Empty;
                return;
            }

            if (_range.IsFull && FileLength() is { } length && length <= VideoSizePlanner.ToBytes(megabytes))
            {
                EstimateText.Text = "The recording is already this small, so it is copied as it is.";
                return;
            }

            var plan = VideoSizePlanner.Plan(_source, VideoSizePlanner.ToBytes(megabytes));
            EstimateText.Text = plan.Fits
                ? $"About {plan.Width} × {plan.Height} at {plan.FrameRate:0} frames per second{(plan.AudioBitrate > 0 ? ", with sound" : string.Empty)}."
                : $"Too small for {FormatLength(_range.Length)} of video. Use at least {VideoSizePlanner.MinimumMegabytes(_source)} MB, or trim it shorter.";
            SaveButton.IsEnabled = CopyButton.IsEnabled = plan.Fits && !_busy;
        }

        private async void OnSave(object sender, RoutedEventArgs e)
        {
            if (!TryGetTarget(out var megabytes))
            {
                return;
            }

            Directory.CreateDirectory(_services.RecordingsFolder);
            var dialog = new SaveFileDialog
            {
                Filter = "MP4 video|*.mp4",
                FileName = $"{Path.GetFileNameWithoutExtension(_services.FileNamer.RecordingName())} ({megabytes.ToString("0.##", CultureInfo.CurrentCulture)} MB).mp4",
                InitialDirectory = _services.RecordingsFolder,
                AddExtension = true,
            };
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            if (string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(_videoPath), StringComparison.OrdinalIgnoreCase))
            {
                StatusText.Text = "Choose a different name: the recording that is open can't be replaced while it is compressed.";
                return;
            }

            if (await CompressAsync(dialog.FileName, megabytes) is { } result)
            {
                StatusText.Text = $"Saved {FormatBytes(result.Bytes)} to {dialog.FileName}";
            }
        }

        private async void OnCopy(object sender, RoutedEventArgs e)
        {
            if (!TryGetTarget(out var megabytes))
            {
                return;
            }

            var path = DefaultFolders.NewTempFile(_services.FileNamer.RecordingName());
            if (await CompressAsync(path, megabytes) is { } result)
            {
                _services.Clipboard.SetFile(path);
                StatusText.Text = $"Copied {FormatBytes(result.Bytes)} video to the clipboard.";
            }
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            if (_busy)
            {
                _cts?.Cancel();
                StatusText.Text = "Stopping…";
            }
            else
            {
                Close();
            }
        }

        private async Task<VideoCompressionResult?> CompressAsync(string outputPath, double megabytes)
        {
            _services.UpdateSettings(s => s.CompressTargetMegabytes = megabytes);
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var progress = new Progress<VideoCompressionProgress>(p =>
                {
                    Progress.Value = p.Fraction;
                    StatusText.Text = p.Attempt == 1
                        ? $"Compressing… {p.Fraction:P0}"
                        : $"Fine-tuning the size (try {p.Attempt})… {p.Fraction:P0}";
                });
                return await _services.VideoCompressor.CompressAsync(_videoPath, outputPath, _range, VideoSizePlanner.ToBytes(megabytes), progress, _cts.Token);
            }
            catch (OperationCanceledException)
            {
                StatusText.Text = "Stopped.";
                return null;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            {
                StatusText.Text = $"Couldn't compress the video: {ex.Message}";
                return null;
            }
            finally
            {
                SetBusy(false);
                if (_closeWhenStopped)
                {
                    Close();
                }
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            Progress.Visibility = busy ? Visibility.Visible : Visibility.Hidden;
            Progress.Value = 0;
            SizeBox.IsEnabled = PresetPanel.IsEnabled = !busy;
            CloseButton.Content = busy ? "Stop" : "Close";
            UpdateEstimate();
        }

        private long? FileLength()
        {
            try
            {
                return new FileInfo(_videoPath).Length;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        private string CurrentSizeText()
        {
            if (FileLength() is not { } length)
            {
                return "size unknown";
            }

            return _range.IsFull
                ? $"{FormatBytes(length)} now"
                : $"about {FormatBytes((long)(length * (_range.Length / _range.Duration)))} of the {FormatBytes(length)} recording";
        }

        private static string FormatBytes(long bytes) => $"{(bytes / (double)VideoSizePlanner.BytesPerMegabyte).ToString("0.0", CultureInfo.CurrentCulture)} MB";

        private static string FormatLength(TimeSpan length) => length.TotalMinutes >= 1
            ? $"{(int)length.TotalMinutes}:{length.Seconds:00} min"
            : $"{length.TotalSeconds.ToString("0.#", CultureInfo.CurrentCulture)} s";
    }
}
