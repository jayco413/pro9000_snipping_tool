using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Capture;
using SnippingToolPro9000.Documents;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Editor;
using SnippingToolPro9000.Platform.Windowing;
using SnippingToolPro9000.Views;

namespace SnippingToolPro9000.Services
{
    /// <summary>
    /// Application-level flows: starting captures, routing results to editor windows, notifications and lifetime.
    /// </summary>
    public sealed class AppController
    {
        // Time for the hide animation of our own windows to finish before the desktop is captured.
        private static readonly TimeSpan HideSettleTime = TimeSpan.FromMilliseconds(300);
        private readonly AppServices _services;
        // Editors in activation order: the last one is the window the user used most recently.
        private readonly List<EditorWindow> _editors = new();
        private readonly SessionManager _session;
        private SettingsWindow? _settingsWindow;
        private bool _capturing;
        private bool _exiting;

        public AppController(AppServices services, SessionManager session)
        {
            _services = services;
            _session = session;
        }

        public TrayIconController? Tray { get; set; }

        /// <summary>Shows the most recent window, or the previous session's windows when none is open.</summary>
        public void OpenEditor()
        {
            var editor = _editors.LastOrDefault() ?? OpenFirstEditor();
            editor.ShowAndActivate();
        }

        /// <summary>Opens a new, empty window (Ctrl+Shift+N).</summary>
        public void NewWindow()
        {
            var editor = CreateEditor();
            editor.ShowAndActivate();
        }

        public void OpenFile(string path, EditorWindow? origin = null)
        {
            var editor = TargetEditor(origin);
            editor.ShowAndActivate();
            editor.OpenFile(path);
        }

        /// <summary>Moves a tab into a new window, placed at <paramref name="at"/> when given (a tab torn off).</summary>
        public void MoveToNewWindow(EditorWindow source, SnipDocument document, PixelPoint? at)
        {
            var target = CreateEditor(addEmptyTab: false);
            target.Width = source.ActualWidth;
            target.Height = source.ActualHeight;
            if (at is { } point)
            {
                PlaceUnderPointer(target, source, point);
            }
            else
            {
                target.WindowStartupLocation = WindowStartupLocation.Manual;
                target.Left = source.Left + 32;
                target.Top = source.Top + 32;
            }

            source.DetachDocument(document);
            target.AddDocument(document);
            target.ShowAndActivate();
        }

        /// <summary>
        /// Finishes a tab dragged out of its strip: dropped on another editor it joins that window's tabs; dropped
        /// anywhere else it becomes a new window there (or, as the only tab, simply moves its window there).
        /// </summary>
        public void DropTab(EditorWindow source, SnipDocument document, PixelPoint point)
        {
            var hwnd = RootWindowLocator.RootWindowAt(point);
            var target = _editors.FirstOrDefault(e => e != source && e.IsVisible && e.Handle == hwnd);
            if (target != null)
            {
                var index = target.DropIndexAt(point);
                source.DetachDocument(document);
                target.AddDocument(document, index);
                target.ShowAndActivate();
                return;
            }

            if (source.Documents.Count == 1)
            {
                if (source.WindowState == WindowState.Maximized)
                {
                    source.WindowState = WindowState.Normal;
                }

                PlaceUnderPointer(source, source, point);
                return;
            }

            MoveToNewWindow(source, document, point);
        }

        /// <summary>
        /// True when closing <paramref name="editor"/> should keep its tabs for next time instead of asking about
        /// unsaved ones: it is the last window and "continue previous session" is on.
        /// </summary>
        public bool KeepsSessionOnClose(EditorWindow editor) =>
            _services.Settings.ContinuePreviousSession && _editors.All(e => e == editor || !e.IsLoaded);

        /// <summary>Saves the windows' tabs as the session. Reports and returns false if that fails.</summary>
        public bool SaveSession(IReadOnlyList<EditorWindow> editors)
        {
            try
            {
                _session.Save(editors);
                return true;
            }
            catch (Exception ex)
            {
                // A UI boundary: whatever went wrong, the save has been rolled back and the callers keep the windows
                // open, so report it rather than crash.
                MessageBox.Show($"Your tabs couldn't be kept for next time, so they stay open.\n\n{ex.Message}\n\nTo close anyway, save or close the tabs, or turn off Continue previous session in Settings.", TabTitleFormatter.AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }

        /// <summary>
        /// Forgets the kept session once the last window has closed without keeping one (its unsaved tabs were already
        /// asked about), so it doesn't come back next time.
        /// </summary>
        public void ForgetSessionIfLast(EditorWindow editor)
        {
            if (!_editors.All(e => e == editor || !e.IsLoaded))
            {
                return;
            }

            try
            {
                _session.Clear();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Harmless: the old tabs come back next time and can be closed then.
            }
        }

        /// <summary>Windows is signing out or shutting down: keep the session without asking anything.</summary>
        public void SaveSessionForShutdown()
        {
            if (_services.Settings.ContinuePreviousSession && _editors.Count > 0 && SaveSession(_editors.ToList()))
            {
                foreach (var editor in _editors.ToList())
                {
                    editor.CloseWithoutPrompts();
                }
            }
        }

        public void OpenSettings(Window? owner = null)
        {
            if (_settingsWindow == null)
            {
                _settingsWindow = new SettingsWindow(_services);
                _settingsWindow.Closed += (_, _) => _settingsWindow = null;
                if (owner?.IsVisible == true)
                {
                    _settingsWindow.Owner = owner;
                }
            }

            _settingsWindow.Show();
            _settingsWindow.Activate();
        }

        public void StartSnipFromBackground() => _ = StartCaptureAsync(OverlayAction.Snip, _services.Settings.LastCaptureMode, 0, null);

        public void StartRecordingFromBackground() => _ = StartCaptureAsync(OverlayAction.Record, CaptureMode.Rectangle, 0, null);

        public void StartTextExtractor() => _ = StartCaptureAsync(OverlayAction.TextExtractor, CaptureMode.Rectangle, 0, null);

        public void StartColorPicker() => _ = StartCaptureAsync(OverlayAction.ColorPicker, CaptureMode.Rectangle, 0, null);

        /// <summary>
        /// Hides our windows, waits out any delay, shows the overlay and routes the result.
        /// <paramref name="origin"/> is the editor whose New button started the capture, if any.
        /// </summary>
        public async Task StartCaptureAsync(OverlayAction action, CaptureMode mode, int delaySeconds, EditorWindow? origin)
        {
            if (_capturing)
            {
                return;
            }

            _capturing = true;
            var hidden = Application.Current.Windows.OfType<Window>().Where(w => w.IsVisible).ToList();
            try
            {
                foreach (var window in hidden)
                {
                    window.Hide();
                }

                await Task.Delay(HideSettleTime + TimeSpan.FromSeconds(Math.Max(0, delaySeconds)));
                var screen = _services.ScreenCapturer.CaptureVirtualScreen();
                var session = new OverlaySession(screen, _services.Monitors.GetMonitors(), _services.Windows.GetWindows(), action, mode, _services.Cursor.GetPosition());
                var result = await session.RunAsync();
                if (result == null)
                {
                    RestoreWindows(hidden);
                    return;
                }

                switch (result.Action)
                {
                    case OverlayAction.Snip when result.ScrollTarget is { } target:
                        // Our windows stay hidden while the target scrolls, so they are not captured over it.
                        FinishSnip(await _services.ScrollingCapturer.CaptureAsync(target), origin, hidden);
                        break;
                    case OverlayAction.Snip:
                        HandleSnip(result, origin, hidden);
                        break;
                    case OverlayAction.Record:
                        await HandleRecordingAsync(result, origin, hidden);
                        break;
                    case OverlayAction.TextExtractor:
                        await HandleTextExtractAsync(result, origin, hidden);
                        break;
                    case OverlayAction.ColorPicker:
                        HandleColorPick(result, origin, hidden);
                        break;
                }
            }
            catch (Exception ex)
            {
                // Callers discard this task (hotkeys, tray, pipe), so this is the boundary that must report every failure.
                RestoreWindows(hidden);
                MessageBox.Show($"Capture failed.\n\n{ex.Message}", "Snipping Tool Pro 9000", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally
            {
                // Never leave the user's windows hidden, whatever path the capture took.
                RestoreWindows(hidden);
                _capturing = false;
            }
        }

        public void OnEditorClosed(EditorWindow editor)
        {
            _editors.Remove(editor);
            if (_editors.Count == 0 && !_services.Settings.RunInBackground && !_exiting)
            {
                Exit();
            }
        }

        public void Exit()
        {
            _exiting = true;
            try
            {
                if (_services.Settings.ContinuePreviousSession && _editors.Count > 0)
                {
                    if (!SaveSession(_editors.ToList()))
                    {
                        // Closing the windows now could lose unsaved tabs without asking; keep running instead.
                        return;
                    }

                    foreach (var editor in _editors.ToList())
                    {
                        editor.CloseWithoutPrompts();
                    }
                }

                foreach (var editor in _editors.ToList())
                {
                    editor.Close();
                    if (editor.IsVisible)
                    {
                        // The user canceled the "save changes?" prompt.
                        return;
                    }
                }

                Application.Current.Shutdown();
            }
            finally
            {
                _exiting = false;
            }
        }

        private void HandleSnip(OverlayResult result, EditorWindow? origin, List<Window> hidden)
        {
            var image = result.Mode == CaptureMode.Freeform && result.FreeformPath != null
                ? _services.ImageBuilder.CropFreeform(result.Screen, result.FreeformPath)
                : _services.ImageBuilder.Crop(result.Screen, result.Region);
            FinishSnip(image, origin, hidden);
        }

        /// <summary>Applies the snip settings (border, clipboard, auto-save) and opens the snip in the editor.</summary>
        private void FinishSnip(BitmapSource image, EditorWindow? origin, List<Window> hidden)
        {
            var settings = _services.Settings;
            if (settings.AddBorder)
            {
                image = _services.ImageBuilder.AddBorder(image, BrushFactory.ToColor(settings.BorderColor, Colors.Black), settings.BorderThickness);
            }

            _services.Clipboard.SetImage(image);
            string? savedPath = null;
            if (settings.AutoSaveScreenshots)
            {
                Directory.CreateDirectory(_services.ScreenshotsFolder);
                savedPath = CaptureFileNamer.MakeUnique(_services.ScreenshotsFolder, _services.FileNamer.ScreenshotName(), File.Exists);
                _services.ImageWriter.Save(image, savedPath);
            }

            var status = savedPath != null ? $"Copied to clipboard and saved to {savedPath}" : "Copied to clipboard";
            RestoreWindows(hidden);

            // Even when started from the keyboard with no window open, the snip opens in the editor: a notification
            // alone is easy to miss (Do Not Disturb hides it) and the snip then seems to have gone nowhere.
            ShowInEditor(image, savedPath, origin, status);
        }

        private void ShowInEditor(BitmapSource image, string? savedPath, EditorWindow? origin, string status)
        {
            var editor = TargetEditor(origin);
            editor.ShowAndActivate();
            editor.OpenImage(image, savedPath, status);
        }

        private async Task HandleRecordingAsync(OverlayResult result, EditorWindow? origin, List<Window> hidden)
        {
            var recording = await new RecordingController(_services).RunAsync(result);
            RestoreWindows(hidden);
            if (recording is not { } done)
            {
                return;
            }

            if (_services.Settings.AutoCopyRecordingChanges)
            {
                _services.Clipboard.SetFile(done.Path);
            }

            var editor = TargetEditor(origin);
            editor.ShowAndActivate();
            editor.OpenVideo(done.Path, !done.AutoSaved, done.AutoSaved ? $"Saved to {done.Path}" : "Recording ready. Save it to keep it.");
        }

        /// <summary>
        /// Text extractor: the text goes to the clipboard and into a text tab. Started from the background, a
        /// notification offers to open the tab instead, as a snip does.
        /// </summary>
        private async Task HandleTextExtractAsync(OverlayResult result, EditorWindow? origin, List<Window> hidden)
        {
            RestoreWindows(hidden);
            var image = _services.ImageBuilder.Crop(result.Screen, result.Region);
            var words = await _services.Ocr.RecognizeAsync(image);
            var text = OcrTextComposer.ComposeAll(words, _services.Settings.TextExtractorRemoveLineBreaks);
            if (text.Length == 0)
            {
                Tray?.Notify("Text extractor", "No text was found in the selected area.");
                return;
            }

            _services.Clipboard.SetText(text);
            ShowText(text, origin);
        }

        private void ShowText(string text, EditorWindow? origin)
        {
            var editor = TargetEditor(origin);
            editor.ShowAndActivate();
            editor.OpenText(text, "Text copied to clipboard");
        }

        /// <summary>Color picker: the color goes to the clipboard (in the chosen format) and into a color tab.</summary>
        private void HandleColorPick(OverlayResult result, EditorWindow? origin, List<Window> hidden)
        {
            RestoreWindows(hidden);
            if (result.PickedColor is not { } color)
            {
                return;
            }

            var value = ColorFormatter.Format(color.R, color.G, color.B, _services.Settings.ColorPickerFormat);
            _services.Clipboard.SetText(value);
            ShowColor(color, value, origin);
        }

        private void ShowColor(Color color, string value, EditorWindow? origin)
        {
            var editor = TargetEditor(origin);
            editor.ShowAndActivate();
            editor.OpenColor(color, $"Copied {value} to clipboard");
        }

        /// <summary>
        /// Picks the window a new capture goes to: the window it was started from, else the most recently used one.
        /// The capture gets a new tab there, unless "Open each capture in a new window" is on.
        /// </summary>
        private EditorWindow TargetEditor(EditorWindow? origin)
        {
            var candidate = origin != null && _editors.Contains(origin) ? origin : _editors.LastOrDefault();
            if (candidate == null)
            {
                return OpenFirstEditor();
            }

            return _services.Settings.MultipleWindows && candidate.HasCaptures ? CreateEditor() : candidate;
        }

        /// <summary>
        /// Opens the first window: the previous session's windows when there is one to continue, otherwise one empty
        /// window. Returns the window that should come to the front. A kept session is restored even if "Continue
        /// previous session" has since been turned off, because it can hold unsaved work that exists nowhere else.
        /// </summary>
        private EditorWindow OpenFirstEditor()
        {
            EditorWindow? last = null;
            foreach (var (saved, documents) in _session.Restore())
            {
                var editor = CreateEditor(addEmptyTab: false);
                editor.WindowStartupLocation = WindowStartupLocation.Manual;
                editor.Left = saved.Left;
                editor.Top = saved.Top;
                editor.Width = saved.Width;
                editor.Height = saved.Height;
                foreach (var doc in documents)
                {
                    editor.AddDocument(doc, activate: false);
                }

                editor.ActivateTab(documents[Math.Clamp(saved.ActiveIndex, 0, documents.Count - 1)]);
                editor.Show();
                if (saved.Maximized)
                {
                    editor.WindowState = WindowState.Maximized;
                }

                last = editor;
            }

            return last ?? CreateEditor();
        }

        private EditorWindow CreateEditor(bool addEmptyTab = true)
        {
            var editor = new EditorWindow(this, _services, addEmptyTab);
            editor.Activated += (_, _) =>
            {
                // Keep activation order so captures go to the window used last.
                _editors.Remove(editor);
                _editors.Add(editor);
            };
            _editors.Add(editor);
            return editor;
        }

        /// <summary>Places a window so the pointer sits over its first tab (DIPs from the pointer's monitor scale).</summary>
        private static void PlaceUnderPointer(EditorWindow window, Window reference, PixelPoint point)
        {
            var dpi = VisualTreeHelper.GetDpi(reference);
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = (point.X / dpi.DpiScaleX) - 80;
            window.Top = (point.Y / dpi.DpiScaleY) - 20;
        }

        /// <summary>
        /// Shows the windows hidden for a capture, once; the list is emptied so later calls do nothing.
        /// </summary>
        private static void RestoreWindows(List<Window> windows)
        {
            foreach (var window in windows)
            {
                if (Application.Current.Windows.OfType<Window>().Contains(window))
                {
                    window.Show();
                }
            }

            windows.Clear();
        }
    }
}
