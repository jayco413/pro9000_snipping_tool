using System.Windows;
using System.Windows.Threading;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Process;
using SnippingToolPro9000.Platform.Storage;
using SnippingToolPro9000.Services;

namespace SnippingToolPro9000
{
    /// <summary>
    /// Entry point: single-instance check, composition, tray icon, global input and the startup request.
    /// </summary>
    public partial class App : Application
    {
        private const int ForwardAttempts = 3;
        private static readonly TimeSpan TempFileMaxAge = TimeSpan.FromDays(1);
        private SingleInstanceChannel? _instance;
        private TrayIconController? _tray;
        private InputRegistrar? _input;
        private AppController? _controller;

        /// <summary>The shared services. Set once during startup, before any window is created.</summary>
        public static AppServices Services { get; private set; } = null!;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _instance = new SingleInstanceChannel("SnippingToolPro9000");
            if (!_instance.IsPrimary)
            {
                // Hand the request to the running copy. Never run as a second full instance: that would register a
                // second tray icon and keyboard hook. The primary may still be starting, so try a few times.
                var args = e.Args.Length == 0 ? new[] { "--open" } : e.Args;
                var sent = false;
                for (var attempt = 0; attempt < ForwardAttempts && !sent; attempt++)
                {
                    sent = _instance.TrySend(args);
                }

                if (!sent)
                {
                    MessageBox.Show("Snipping Tool Pro 9000 is already running but isn't responding. Close it from the notification area and try again.", "Snipping Tool Pro 9000", MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                Shutdown();
                return;
            }

            DispatcherUnhandledException += OnUnhandledException;
            try
            {
                StartPrimary(e.Args);
            }
            catch (Exception ex)
            {
                // Without this the process would keep the single-instance lock with no tray icon or hotkeys.
                MessageBox.Show($"Snipping Tool Pro 9000 couldn't start.\n\n{ex.Message}", "Snipping Tool Pro 9000", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        /// <summary>Turns on the screenshot keys once for this user if the installer was told to take them over.</summary>
        private static void ApplyInstallerKeyDefaults(AppServices services)
        {
            // Saving defaults over a settings file that merely couldn't be read would wipe the user's real settings.
            if (services.SettingsStore.LastLoadFailed || !InstallerKeyDefaults.Apply(services.Settings.Clone(), InstallerFlags.TakeOverScreenshotKeys()))
            {
                return;
            }

            try
            {
                services.UpdateSettings(s => InstallerKeyDefaults.Apply(s, true));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The settings file is busy (OneDrive, antivirus at sign-in). The change is already in memory, so the
                // keys work this time and saving is tried again next start, rather than refusing to start.
            }
        }

        private void StartPrimary(string[] startupArgs)
        {
            var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";
            var configuration = AppConfigurationLoader.Load(AppContext.BaseDirectory, environment);
            Services = new AppServices(new JsonFileSettingsStore(), configuration);
            ApplyInstallerKeyDefaults(Services);

            ThemeManager.Apply(Services.Settings.Theme);

            // Only one instance runs, so nothing of ours can be using day-old temp files (unsaved recordings, share copies).
            DefaultFolders.CleanTemp(Services.Clock.Now.ToUniversalTime() - TempFileMaxAge);

            _controller = new AppController(Services, new SessionManager(new SessionStore(), Services.Clock));
            _tray = new TrayIconController(_controller);
            _controller.Tray = _tray;
            _input = new InputRegistrar(Services, _controller);
            _input.Apply();
            Services.SettingsChanged += (_, _) =>
            {
                ThemeManager.Apply(Services.Settings.Theme);
                _input.Apply();
            };

            _instance!.Listen(args => Dispatcher.BeginInvoke(() => Handle(args)));
            Handle(startupArgs);
            if (_input.FailedHotkeys.Count > 0)
            {
                _tray.Notify("Some shortcuts are unavailable", string.Join(", ", _input.FailedHotkeys));
            }
        }

        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            // Signing out or shutting down: keep open tabs for next time, as Notepad does.
            _controller?.SaveSessionForShutdown();
            base.OnSessionEnding(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _input?.Dispose();
            _tray?.Dispose();
            _instance?.Dispose();
            base.OnExit(e);
        }

        private void Handle(IReadOnlyList<string> args)
        {
            if (_controller == null)
            {
                return;
            }

            var request = CommandLineParser.Parse(args);
            if (request.FilePath != null && File.Exists(request.FilePath))
            {
                _controller.OpenFile(request.FilePath);
                return;
            }

            switch (request.Action)
            {
                case OverlayAction.Snip:
                    _ = _controller.StartCaptureAsync(OverlayAction.Snip, request.Mode ?? Services.Settings.LastCaptureMode, 0, null);
                    break;
                case OverlayAction.Record:
                    _ = _controller.StartCaptureAsync(OverlayAction.Record, request.Mode ?? CaptureMode.Rectangle, 0, null);
                    break;
                case OverlayAction.TextExtractor:
                    _controller.StartTextExtractor();
                    break;
                case OverlayAction.ColorPicker:
                    _controller.StartColorPicker();
                    break;
                default:
                    if (!request.Background)
                    {
                        _controller.OpenEditor();
                    }

                    break;
            }
        }

        private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            // Last-resort boundary: report and keep the tray app alive rather than losing the user's open snips.
            MessageBox.Show($"Something went wrong.\n\n{e.Exception.Message}", "Snipping Tool Pro 9000", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
