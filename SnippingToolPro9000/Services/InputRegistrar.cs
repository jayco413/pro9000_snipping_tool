using System.Windows.Input;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Input;

namespace SnippingToolPro9000.Services
{
    /// <summary>
    /// Keeps global hotkeys and the screenshot-key hook (Print Screen, Windows+Shift+S / R) in step with the settings.
    /// </summary>
    public sealed class InputRegistrar : IDisposable
    {
        private readonly AppServices _services;
        private readonly AppController _controller;
        private readonly GlobalHotkeyManager _hotkeys = new();
        private readonly ScreenshotKeyHook _screenshotKeys = new();

        public InputRegistrar(AppServices services, AppController controller)
        {
            _services = services;
            _controller = controller;
            _screenshotKeys.Pressed += (_, action) =>
            {
                // Raised on the hook's thread, which must return quickly or Windows drops the hook: start on the UI thread.
                Action start = action == ScreenshotKeyAction.Record ? _controller.StartRecordingFromBackground : _controller.StartSnipFromBackground;
                System.Windows.Application.Current.Dispatcher.BeginInvoke(start);
            };
        }

        public IReadOnlyList<string> FailedHotkeys { get; private set; } = Array.Empty<string>();

        public void Apply()
        {
            _hotkeys.UnregisterAll();
            var failed = new List<string>();
            if (_services.Settings.GlobalHotkeysEnabled)
            {
                var config = _services.Configuration.Hotkeys;
                TryRegister(config.Snip, _controller.StartSnipFromBackground, failed);
                TryRegister(config.Record, _controller.StartRecordingFromBackground, failed);
                TryRegister(config.TextExtractor, _controller.StartTextExtractor, failed);
                TryRegister(config.ColorPicker, _controller.StartColorPicker, failed);
            }

            FailedHotkeys = failed;
            var settings = _services.Settings;
            _screenshotKeys.Configure(settings.UsePrintScreenKey, settings.UseWindowsSnippingShortcuts);
            if (settings.UsePrintScreenKey || settings.UseWindowsSnippingShortcuts)
            {
                _screenshotKeys.Install();
            }
            else
            {
                _screenshotKeys.Uninstall();
            }
        }

        public void Dispose()
        {
            _hotkeys.Dispose();
            _screenshotKeys.Dispose();
        }

        private void TryRegister(string text, Action handler, List<string> failed)
        {
            if (!HotkeyParser.TryParse(text, out var chord) || chord == null || !Enum.TryParse<Key>(chord.Key, true, out var key))
            {
                failed.Add($"{text} (invalid)");
                return;
            }

            var modifiers = HotkeyModifiers.None;
            modifiers |= chord.Control ? HotkeyModifiers.Control : 0;
            modifiers |= chord.Shift ? HotkeyModifiers.Shift : 0;
            modifiers |= chord.Alt ? HotkeyModifiers.Alt : 0;
            modifiers |= chord.Win ? HotkeyModifiers.Win : 0;
            if (!_hotkeys.Register(modifiers, key, handler))
            {
                failed.Add($"{chord} (in use by another app)");
            }
        }
    }
}
