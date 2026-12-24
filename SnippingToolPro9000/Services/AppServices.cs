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
            ScrollingCapturer = new ScrollingCapturer(ScreenCapturer, new ScrollInput(), ScrollTrace(), ScrollFrameFolder());
            Settings = settingsStore.Load();
        }

        /// <summary>Name of the environment variable that, when set to a file path, logs scrolling-capture steps there.</summary>
        public const string ScrollTraceVariable = "SNIPPINGTOOLPRO9000_SCROLL_TRACE";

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

        public VideoCompressor VideoCompressor { get; } = new();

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

        /// <summary>With a scroll trace, the frames of every step are saved beside it, in "&lt;trace&gt;.frames".</summary>
        private static string? ScrollFrameFolder()
        {
            var path = Environment.GetEnvironmentVariable(ScrollTraceVariable);
            return string.IsNullOrWhiteSpace(path) ? null : path + ".frames";
        }

        private static Action<string>? ScrollTrace()
        {
            var path = Environment.GetEnvironmentVariable(ScrollTraceVariable);
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            return line =>
            {
                try
                {
                    File.AppendAllText(path, $"{DateTime.Now:HH:mm:ss.fff} {line}{Environment.NewLine}");
                }
                catch (IOException)
                {
                    // Diagnostics only: never let a trace file break a capture.
                }
                catch (UnauthorizedAccessException)
                {
                }
            };
        }
    }
}
