using System.Windows;
using Microsoft.Win32;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Storage;
using SnippingToolPro9000.Services;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Exports the recording (or the trim selection) as an animated GIF, to a file or the clipboard.
    /// </summary>
    public partial class GifExportWindow : Window
    {
        private readonly AppServices _services;
        private readonly string _videoPath;
        private readonly TrimRange _range;
        private readonly int _width;
        private readonly int _height;
        private CancellationTokenSource? _cts;

        public GifExportWindow(AppServices services, string videoPath, TrimRange range, int width, int height)
        {
            InitializeComponent();
            _services = services;
            _videoPath = videoPath;
            _range = range;
            _width = Math.Max(2, width);
            _height = Math.Max(2, height);
            InfoText.Text = range.Length > GifExportPlanner.MaxLength
                ? $"GIFs can be up to {GifExportPlanner.MaxLength.TotalSeconds:0} seconds long. The first {GifExportPlanner.MaxLength.TotalSeconds:0} seconds of the selection will be exported."
                : $"Exports {range.Length.TotalSeconds:0.0} seconds as a looping GIF.";
            Closed += (_, _) => _cts?.Cancel();
        }

        private GifQuality Quality => HighQuality.IsChecked == true ? GifQuality.High : GifQuality.Low;

        private async void OnSave(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "GIF|*.gif",
                FileName = Path.ChangeExtension(_services.FileNamer.RecordingName(), ".gif"),
                InitialDirectory = _services.RecordingsFolder,
            };
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            if (await ExportAsync() is { } bytes)
            {
                await File.WriteAllBytesAsync(dialog.FileName, bytes);
                StatusText.Text = $"Saved to {dialog.FileName}";
            }
        }

        private async void OnCopy(object sender, RoutedEventArgs e)
        {
            if (await ExportAsync() is { } bytes)
            {
                var path = DefaultFolders.NewTempFile(Path.ChangeExtension(_services.FileNamer.RecordingName(), ".gif"));
                await File.WriteAllBytesAsync(path, bytes);
                _services.Clipboard.SetFile(path);
                StatusText.Text = "GIF copied to the clipboard.";
            }
        }

        private void OnClose(object sender, RoutedEventArgs e) => Close();

        private async Task<byte[]?> ExportAsync()
        {
            SetBusy(true);
            _cts = new CancellationTokenSource();
            try
            {
                var progress = new Progress<double>(p =>
                {
                    Progress.Value = p;
                    StatusText.Text = $"Creating GIF… {p:P0}";
                });
                return await _services.GifExporter.ExportAsync(_videoPath, _range, Quality, _width, _height, progress, _cts.Token);
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or FormatException or System.Runtime.InteropServices.COMException)
            {
                StatusText.Text = $"Couldn't create the GIF: {ex.Message}";
                return null;
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void SetBusy(bool busy)
        {
            Progress.Visibility = busy ? Visibility.Visible : Visibility.Hidden;
            Progress.Value = 0;
            SaveButton.IsEnabled = CopyButton.IsEnabled = LowQuality.IsEnabled = HighQuality.IsEnabled = !busy;
        }
    }
}
