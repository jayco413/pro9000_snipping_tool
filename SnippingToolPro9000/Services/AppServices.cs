using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Capture;
using SnippingToolPro9000.Platform.Imaging;
using SnippingToolPro9000.Platform.Input;
using SnippingToolPro9000.Platform.Media;
using SnippingToolPro9000.Platform.Ocr;
using SnippingToolPro9000.Platform.Sharing;
using SnippingToolPro9000.Platform.Storage;

namespace SnippingToolPro9000.Services
{
    /// <summary>
    /// Composition root: the single set of service instances shared by every window.
    /// </summary>
    public sealed class AppServices
    {
        public AppServices(ISettingsStore settingsStore, AppConfiguration configuration)
        {
            SettingsStore = settingsStore;
            Configuration = configuration;
            ScrollingCapturer = new ScrollingCapturer(ScreenCapturer, new ScrollInput());
            Settings = settingsStore.Load();
        }

        public event EventHandler? SettingsChanged;

        public ISettingsStore SettingsStore { get; }

        public AppConfiguration Configuration { get; }

        public AppSettings Settings { get; private set; }

        public IClock Clock { get; } = new SystemClock();

        public ScreenCapturer ScreenCapturer { get; } = new();

        public MonitorEnumerator Monitors { get; } = new();

        public WindowEnumerator Windows { get; } = new();

        public ScrollTargetLocator ScrollTargets { get; } = new();

        public ScrollingCapturer ScrollingCapturer { get; }

        public CursorReader Cursor { get; } = new();

        public SnipImageBuilder ImageBuilder { get; } = new();

        public ImageFileWriter ImageWriter { get; } = new();

        public ClipboardService Clipboard { get; } = new();

        public OcrService Ocr { get; } = new();

        public ShareService Share { get; } = new();

        public VideoTrimmer Trimmer { get; } = new();

        public GifExporter GifExporter { get; } = new();

        public CaptureFileNamer FileNamer => new(Clock);

        public string ScreenshotsFolder => string.IsNullOrWhiteSpace(Settings.ScreenshotsFolder) ? DefaultFolders.Screenshots : Settings.ScreenshotsFolder;

        public string RecordingsFolder => string.IsNullOrWhiteSpace(Settings.RecordingsFolder) ? DefaultFolders.Recordings : Settings.RecordingsFolder;

        /// <summary>
        /// Applies a change to the settings, persists it and notifies listeners.
        /// </summary>
        public void UpdateSettings(Action<AppSettings> change)
        {
            var copy = Settings.Clone();
            change(copy);
            Settings = copy;
            SettingsStore.Save(copy);
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
