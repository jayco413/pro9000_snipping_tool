using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using SnippingToolPro9000.Documents;
using SnippingToolPro9000.Domain.Models;
using CaptureMode = SnippingToolPro9000.Domain.Models.CaptureMode;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Editor;
using SnippingToolPro9000.Platform.Capture;
using SnippingToolPro9000.Platform.Imaging;
using SnippingToolPro9000.Platform.Storage;
using SnippingToolPro9000.Platform.Windowing;
using SnippingToolPro9000.Services;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// The main window: capture controls and a tab per capture. Each tab is a picture (markup editor), a video (player),
    /// extracted text or a picked color; the toolbars act on the active tab.
    /// </summary>
    public partial class EditorWindow : Window, ITabHost
    {
        private static readonly (CaptureMode Mode, string Label)[] Modes =
        {
            (CaptureMode.Rectangle, "Rectangle"),
            (CaptureMode.Window, "Window"),
            (CaptureMode.FullScreen, "Full screen"),
            (CaptureMode.Freeform, "Freeform"),
            (CaptureMode.Scrolling, "Scrolling window"),
        };

        // The padded border Windows adds around a maximized window's resize frame (SM_CXPADDEDBORDER at 100%).
        private const double MaximizedPadding = 4;

        private readonly AppController _controller;
        private readonly AppServices _services;
        private readonly TabList<SnipDocument> _tabs = new();
        private readonly Dictionary<SnipDocument, Action> _unsubscribe = new();
        private readonly DispatcherTimer _autoCopyTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };
        private SnipDocument? _shown;
        private SnipDocument? _autoCopyDocument;
        private bool _initializing = true;
        private bool _closingWithoutPrompts;
        private CaptureKind _kind = CaptureKind.Screenshot;
        private ShapeKind _shapeKind = ShapeKind.Rectangle;
        private string _penColor = ColorPalette.Pen[0];
        private string _highlighterColor = ColorPalette.Highlighter[0];
        private string _outlineColor = ColorPalette.Pen[2];
        private string _fillColor = ColorPalette.Fill[0];

        /// <param name="controller">Application flows.</param>
        /// <param name="services">Shared services.</param>
        /// <param name="addEmptyTab">False when the caller fills the window itself (moved or restored tabs).</param>
        public EditorWindow(AppController controller, AppServices services, bool addEmptyTab = true)
        {
            InitializeComponent();
            _controller = controller;
            _services = services;

            foreach (var (_, label) in Modes)
            {
                ModeCombo.Items.Add(label);
            }

            foreach (var seconds in DelayOptions.Seconds)
            {
                DelayCombo.Items.Add(DelayOptions.Label(seconds));
            }

            ModeCombo.SelectedIndex = Array.FindIndex(Modes, m => m.Mode == services.Settings.LastCaptureMode);
            DelayCombo.SelectedIndex = DelayOptions.Seconds.ToList().IndexOf(DelayOptions.Normalize(services.Settings.LastDelaySeconds));

            BuildSwatches(PenSwatches, ColorPalette.Pen, "pen", _penColor, c => { _penColor = c; ApplyInkOptions(); });
            BuildSwatches(HighlighterSwatches, ColorPalette.Highlighter, "hl", _highlighterColor, c => { _highlighterColor = c; ApplyInkOptions(); });
            BuildSwatches(OutlineSwatches, ColorPalette.Pen, "outline", _outlineColor, c => { _outlineColor = c; ApplyShapeOptions(true); });
            BuildSwatches(FillSwatches, ColorPalette.Fill, "fill", _fillColor, c => { _fillColor = c; ApplyShapeOptions(true); });
            foreach (var emoji in ColorPalette.Emoji)
            {
                var button = new Button { Content = emoji, FontFamily = new FontFamily("Segoe UI Emoji"), FontSize = 20, Width = 40, Height = 40, Margin = new Thickness(1), Padding = new Thickness(0) };
                button.Click += (_, _) =>
                {
                    EmojiPopup.IsOpen = false;
                    Active?.Surface.InsertEmoji(emoji);
                };
                EmojiPanel.Children.Add(button);
            }

            TabStrip.Attach(this, _tabs);
            _tabs.ActiveChanged += OnActiveChanged;
            _autoCopyTimer.Tick += (_, _) => AutoCopy();
            PreviewKeyDown += OnPreviewKeyDown;
            Drop += OnDrop;
            Closing += OnClosing;
            SourceInitialized += (_, _) => CaptionColor.Suppress(new WindowInteropHelper(this).Handle);
            StateChanged += (_, _) => FitMaximizedFrame();
            _services.SettingsChanged += OnSettingsChanged;
            Closed += (_, _) => _services.SettingsChanged -= OnSettingsChanged;

            UpdateEmptyHint();
            if (addEmptyTab)
            {
                AddDocument(NewDocument());
            }

            ShowMode();
            _initializing = false;
        }

        public IReadOnlyList<SnipDocument> Documents => _tabs.Items;

        public SnipDocument? ActiveDocument => _tabs.Active;

        /// <summary>True when any tab holds a capture (used by the "new window for each capture" setting).</summary>
        public bool HasCaptures => _tabs.Items.Any(d => !d.IsEmpty);

        public IntPtr Handle => new WindowInteropHelper(this).EnsureHandle();

        private SnipDocument? Active => _tabs.Active;

        private CaptureMode SelectedMode => ModeCombo.SelectedIndex >= 0 ? Modes[ModeCombo.SelectedIndex].Mode : CaptureMode.Rectangle;

        private int SelectedDelay => DelayCombo.SelectedIndex >= 0 ? DelayOptions.Seconds[DelayCombo.SelectedIndex] : 0;

        // ---------- opening content ----------

        public void OpenImage(BitmapSource image, string? filePath, string? status = null)
        {
            var doc = TargetDocument();
            doc.LoadImage(image, filePath);
            Present(doc, status ?? (filePath != null ? Path.GetFileName(filePath) : string.Empty));
            if (_services.Settings.TextRecognitionPreScan)
            {
                _ = PreScanTextAsync(doc);
            }
        }

        public void OpenVideo(string path, bool unsaved, string? status = null)
        {
            var doc = TargetDocument();
            doc.LoadVideo(path, unsaved);
            Present(doc, status ?? Path.GetFileName(path));
        }

        public void OpenText(string text, string? status = null)
        {
            var doc = TargetDocument();
            doc.LoadText(text);
            Present(doc, status ?? string.Empty);
            doc.TextView.FocusText();
        }

        public void OpenColor(Color color, string? status = null)
        {
            var doc = TargetDocument();
            doc.LoadColor(color);
            Present(doc, status ?? string.Empty);
        }

        public void OpenFile(string path)
        {
            try
            {
                if (MediaFileClassifier.IsVideo(path))
                {
                    OpenVideo(path, false);
                }
                else
                {
                    OpenImage(ImageNormalizer.LoadFile(path), path);
                }
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, $"Couldn't open {Path.GetFileName(path)}.\n\n{ex.Message}", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        public void ShowAndActivate()
        {
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            Show();
            Activate();
            Focus();
        }

        // ---------- tabs ----------

        /// <summary>Adds a tab (a new one, or one moved from another window or restored from the session).</summary>
        public void AddDocument(SnipDocument doc, int? index = null, bool activate = true)
        {
            var at = ContentHost.Children.IndexOf(TextBadge);
            foreach (var view in doc.Views)
            {
                ContentHost.Children.Insert(at++, view);
            }

            Subscribe(doc);
            _tabs.Insert(doc, index, activate);
            ShowMode();
        }

        /// <summary>
        /// Takes a tab out of this window without closing it, so it can be added to another one. A window left with no
        /// tabs closes.
        /// </summary>
        public void DetachDocument(SnipDocument doc)
        {
            RemoveDocument(doc);
            doc.IsActive = false;
            doc.Video.Pause();
            if (_tabs.Count == 0)
            {
                CloseWithoutPrompts();
            }
        }

        /// <summary>The insertion index for a tab dropped at a screen point (physical pixels).</summary>
        public int DropIndexAt(PixelPoint screenPoint) => TabStrip.IndexAtScreen(new Point(screenPoint.X, screenPoint.Y));

        /// <summary>Closes the window without save prompts or saving the session (its tabs were moved or saved already).</summary>
        public void CloseWithoutPrompts()
        {
            _closingWithoutPrompts = true;
            Close();
        }

        public void NewTab() => AddDocument(NewDocument());

        public void ActivateTab(SnipDocument document) => _tabs.Activate(document);

        public void CloseTab(SnipDocument document) => CloseTabs(new[] { document });

        public void CloseOtherTabs(SnipDocument document) => CloseTabs(_tabs.OthersThan(document));

        public void CloseTabsToRight(SnipDocument document) => CloseTabs(_tabs.RightOf(document));

        public void MoveTabToNewWindow(SnipDocument document) => _controller.MoveToNewWindow(this, document, null);

        public void MoveTab(int from, int to) => _tabs.Move(from, to);

        public void DropTab(SnipDocument document, PixelPoint screenPoint) => _controller.DropTab(this, document, screenPoint);

        /// <summary>Closes tabs one at a time, stopping if the user cancels a save prompt.</summary>
        private void CloseTabs(IReadOnlyList<SnipDocument> documents)
        {
            foreach (var doc in documents.ToList())
            {
                if (!ConfirmClose(doc))
                {
                    return;
                }

                RemoveDocument(doc);
                doc.Close();
            }

            if (_tabs.Count == 0)
            {
                // Every tab was closed (and asked about), so a kept session must not bring them back.
                _controller.ForgetSessionIfLast(this);
                CloseWithoutPrompts();
            }
        }

        private SnipDocument NewDocument() => new(_services.Clock);

        /// <summary>The tab a new capture goes into: the active tab when it is still empty, otherwise a new tab.</summary>
        private SnipDocument TargetDocument()
        {
            if (Active is { IsEmpty: true } empty)
            {
                return empty;
            }

            var doc = NewDocument();
            AddDocument(doc);
            return doc;
        }

        private void Present(SnipDocument doc, string status)
        {
            _tabs.Activate(doc);
            doc.Status = status;
            RefreshActive();
        }

        private void RemoveDocument(SnipDocument doc)
        {
            if (_unsubscribe.Remove(doc, out var unsubscribe))
            {
                unsubscribe();
            }

            foreach (var view in doc.Views)
            {
                ContentHost.Children.Remove(view);
            }

            if (ReferenceEquals(_autoCopyDocument, doc))
            {
                _autoCopyTimer.Stop();
                _autoCopyDocument = null;
            }

            if (ReferenceEquals(_shown, doc))
            {
                _shown = null;
            }

            _tabs.Remove(doc);
        }

        private void Subscribe(SnipDocument doc)
        {
            bool IsActive() => ReferenceEquals(doc, Active);
            EventHandler history = (_, _) => OnHistoryChanged(doc);
            EventHandler tool = (_, _) =>
            {
                if (IsActive())
                {
                    SyncToolUi();
                }
            };
            EventHandler zoom = (_, _) =>
            {
                if (IsActive())
                {
                    ZoomText.Text = $"{Math.Round(doc.Surface.ZoomLevel * 100)}%";
                }
            };
            EventHandler shapeSelection = (_, _) =>
            {
                if (IsActive())
                {
                    DeleteShapeButton.IsEnabled = doc.Surface.ShapeLayer.Selected != null;
                }
            };
            EventHandler textSelection = (_, _) =>
            {
                if (IsActive())
                {
                    CopySelectedTextButton.IsEnabled = doc.Surface.TextActions.HasSelection;
                }
            };
            EventHandler textChanged = (_, _) =>
            {
                if (IsActive())
                {
                    UpdateTextStats();
                }
            };
            EventHandler<TrimRange> trim = async (_, range) => await SaveTrimmedAsync(doc, range);
            EventHandler<string> playbackFailed = (_, message) => SetStatus(doc, $"Can't play this recording: {message}");
            EventHandler<string> copyColor = (_, value) =>
            {
                _services.Clipboard.SetText(value);
                SetStatus(doc, $"Copied {value}");
            };
            PropertyChangedEventHandler property = (_, e) =>
            {
                // Status and the text badge can be set by async work started in another window before the tab moved
                // here, so this window shows them whenever the document says they changed.
                if (!IsActive())
                {
                    return;
                }

                switch (e.PropertyName)
                {
                    case nameof(SnipDocument.Title):
                        UpdateTitle();
                        break;
                    case nameof(SnipDocument.Status):
                        StatusText.Text = doc.Status;
                        break;
                    case nameof(SnipDocument.TextBadgeVisible):
                        TextBadge.Visibility = Visible(doc.Kind == DocumentKind.Picture && doc.TextBadgeVisible);
                        break;
                }
            };

            doc.Surface.History.Changed += history;
            doc.Surface.ToolChanged += tool;
            doc.Surface.ZoomChanged += zoom;
            doc.Surface.ShapeSelectionChanged += shapeSelection;
            doc.Surface.TextActions.SelectionChanged += textSelection;
            doc.TextView.TextChanged += textChanged;
            doc.Video.TrimSaveRequested += trim;
            doc.Video.PlaybackFailed += playbackFailed;
            doc.ColorView.CopyRequested += copyColor;
            doc.PropertyChanged += property;
            _unsubscribe[doc] = () =>
            {
                doc.Surface.History.Changed -= history;
                doc.Surface.ToolChanged -= tool;
                doc.Surface.ZoomChanged -= zoom;
                doc.Surface.ShapeSelectionChanged -= shapeSelection;
                doc.Surface.TextActions.SelectionChanged -= textSelection;
                doc.TextView.TextChanged -= textChanged;
                doc.Video.TrimSaveRequested -= trim;
                doc.Video.PlaybackFailed -= playbackFailed;
                doc.ColorView.CopyRequested -= copyColor;
                doc.PropertyChanged -= property;
            };
        }

        private void OnActiveChanged(object? sender, EventArgs e)
        {
            if (_shown != null && !ReferenceEquals(_shown, Active))
            {
                _shown.IsActive = false;
                _shown.Video.Pause();
            }

            _shown = Active;
            if (_shown != null)
            {
                _shown.IsActive = true;
                RefreshActive();
            }
        }

        /// <summary>Points every toolbar, option and status line at the active tab.</summary>
        private void RefreshActive()
        {
            if (Active is not { } doc)
            {
                return;
            }

            ApplyInkOptions();
            ApplyShapeOptions(false);
            doc.Surface.ShapeLayer.DrawKind = _shapeKind;
            UndoButton.IsEnabled = doc.Surface.History.CanUndo;
            RedoButton.IsEnabled = doc.Surface.History.CanRedo;
            ZoomText.Text = $"{Math.Round(doc.Surface.ZoomLevel * 100)}%";
            DeleteShapeButton.IsEnabled = doc.Surface.ShapeLayer.Selected != null;
            CopySelectedTextButton.IsEnabled = doc.Surface.TextActions.HasSelection;
            StatusText.Text = doc.Status;
            UpdateTextStats();
            UpdateTitle();
            ShowMode();
        }

        // The window currently showing the tab updates its status bar from the document's change notification.
        private static void SetStatus(SnipDocument doc, string text) => doc.Status = text;

        private void UpdateTitle() => Title = TabTitleFormatter.WindowTitle(Active?.Title);

        private void UpdateTextStats() =>
            TextStatsText.Text = Active is { Kind: DocumentKind.Text } doc ? TextStatistics.Of(doc.TextView.Text).ToString() : string.Empty;

        private void ShowMode()
        {
            var active = Active;
            var kind = active?.Kind ?? DocumentKind.Empty;
            foreach (var doc in _tabs.Items)
            {
                var shown = ReferenceEquals(doc, active);
                doc.Surface.Visibility = Visible(shown && doc.Kind == DocumentKind.Picture);
                doc.Video.Visibility = Visible(shown && doc.Kind == DocumentKind.Video);
                doc.TextView.Visibility = Visible(shown && doc.Kind == DocumentKind.Text);
                doc.ColorView.Visibility = Visible(shown && doc.Kind == DocumentKind.Color);
            }

            EmptyState.Visibility = Visible(kind == DocumentKind.Empty);
            ImageBar.Visibility = Visible(kind == DocumentKind.Picture);
            VideoBar.Visibility = Visible(kind == DocumentKind.Video);
            TextBar.Visibility = Visible(kind == DocumentKind.Text);
            ColorBar.Visibility = Visible(kind == DocumentKind.Color);
            ModeCombo.Visibility = DelayCombo.Visibility = Visible(_kind == CaptureKind.Screenshot);
            SnipKindButton.IsChecked = _kind == CaptureKind.Screenshot;
            RecordKindButton.IsChecked = _kind == CaptureKind.Recording;
            TextKindButton.IsChecked = _kind == CaptureKind.Text;
            ColorKindButton.IsChecked = _kind == CaptureKind.Color;
            NewButton.ToolTip = _kind switch
            {
                CaptureKind.Recording => "New recording (Ctrl+N)",
                CaptureKind.Text => "New text extraction (Ctrl+N)",
                CaptureKind.Color => "Pick a color (Ctrl+N)",
                _ => "New snip (Ctrl+N)",
            };
            EmptyTitle.Text = _kind switch
            {
                CaptureKind.Recording => "Select New to start a screen recording.",
                CaptureKind.Text => "Select New, then drag around text to extract it.",
                CaptureKind.Color => "Select New, then click anywhere on screen to pick a color.",
                _ => "Press Ctrl+N to start a snip.",
            };
            TextBadge.Visibility = Visible(kind == DocumentKind.Picture && active!.TextBadgeVisible);
            SyncToolUi();
        }

        private static Visibility Visible(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

        private void UpdateEmptyHint()
        {
            var config = _services.Configuration.Hotkeys;
            var hint = _services.Settings.GlobalHotkeysEnabled
                ? $"From anywhere: {config.Snip} to snip, {config.Record} to record, {config.TextExtractor} for text extractor, {config.ColorPicker} for color picker."
                : "Global shortcuts are turned off in Settings.";
            if (_services.Settings.UsePrintScreenKey)
            {
                hint += " The Print Screen key also opens a snip.";
            }

            if (_services.Settings.UseWindowsSnippingShortcuts)
            {
                hint += " Windows+Shift+S snips and Windows+Shift+R records.";
            }

            EmptyHint.Text = hint;
        }

        private void OnSettingsChanged(object? sender, EventArgs e) => UpdateEmptyHint();

        /// <summary>
        /// A maximized window with an extended frame overhangs the screen by its resize border; pad the content so the
        /// tabs and status bar stay on screen.
        /// </summary>
        private void FitMaximizedFrame()
        {
            var frame = SystemParameters.WindowResizeBorderThickness;
            var overhang = new Thickness(frame.Left + MaximizedPadding, frame.Top + MaximizedPadding, frame.Right + MaximizedPadding, frame.Bottom + MaximizedPadding);
            Root.Margin = WindowState == WindowState.Maximized ? overhang : new Thickness(0);
        }

        // ---------- capture ----------
        private async void OnNew(object sender, RoutedEventArgs e) => await StartNewAsync();

        private Task StartNewAsync() => _kind switch
        {
            CaptureKind.Recording => _controller.StartCaptureAsync(OverlayAction.Record, SelectedMode, 0, this),
            CaptureKind.Text => _controller.StartCaptureAsync(OverlayAction.TextExtractor, CaptureMode.Rectangle, 0, this),
            CaptureKind.Color => _controller.StartCaptureAsync(OverlayAction.ColorPicker, CaptureMode.Rectangle, 0, this),
            _ => _controller.StartCaptureAsync(OverlayAction.Snip, SelectedMode, SelectedDelay, this),
        };

        private void SetKind(CaptureKind kind)
        {
            _kind = kind;
            ShowMode();
        }

        private void OnSnipKind(object sender, RoutedEventArgs e) => SetKind(CaptureKind.Screenshot);

        private void OnRecordKind(object sender, RoutedEventArgs e) => SetKind(CaptureKind.Recording);

        private void OnTextKind(object sender, RoutedEventArgs e) => SetKind(CaptureKind.Text);

        private void OnColorKind(object sender, RoutedEventArgs e) => SetKind(CaptureKind.Color);

        private void OnModeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_initializing)
            {
                var mode = SelectedMode;
                _services.UpdateSettings(s => s.LastCaptureMode = mode);
            }
        }

        private void OnDelayChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_initializing)
            {
                var delay = SelectedDelay;
                _services.UpdateSettings(s => s.LastDelaySeconds = delay);
            }
        }

        private void OnSettings(object sender, RoutedEventArgs e) => _controller.OpenSettings(this);

        private void OnOpenFile(object sender, RoutedEventArgs e) => OpenFileDialog();

        private void OpenFileDialog()
        {
            var dialog = new OpenFileDialog { Filter = MediaFileClassifier.OpenFileFilter, InitialDirectory = _services.ScreenshotsFolder, Multiselect = true };
            if (dialog.ShowDialog(this) == true)
            {
                foreach (var file in dialog.FileNames)
                {
                    _controller.OpenFile(file, this);
                }
            }
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                // Like Notepad, each dropped file gets its own tab.
                foreach (var file in files)
                {
                    OpenFile(file);
                }
            }
        }

        // ---------- tools ----------
        private void OnToolClick(object sender, RoutedEventArgs e)
        {
            if (Active is not { } doc)
            {
                return;
            }

            var tool = Enum.Parse<EditorTool>((string)((FrameworkElement)sender).Tag);
            _ = SelectToolAsync(doc, doc.Surface.Tool == tool ? EditorTool.None : tool);
        }

        private async Task SelectToolAsync(SnipDocument doc, EditorTool tool)
        {
            if (tool == EditorTool.TextActions && !await EnsureOcrAsync(doc))
            {
                SyncToolUi();
                return;
            }

            doc.Surface.SetTool(tool);
            if (tool == EditorTool.TextActions)
            {
                doc.TextBadgeVisible = false;
                TextBadge.Visibility = Visibility.Collapsed;
                var count = doc.Surface.Words?.Count ?? 0;
                TextStatus.Text = count == 0 ? "No text found." : $"{count} words found. Drag across words to select them.";
            }
        }

        private void SyncToolUi()
        {
            if (Active is not { } doc)
            {
                return;
            }

            var surface = doc.Surface;
            var tool = surface.Tool;
            PenButton.IsChecked = tool == EditorTool.Pen;
            HighlighterButton.IsChecked = tool == EditorTool.Highlighter;
            EraserButton.IsChecked = tool == EditorTool.Eraser;
            ShapesButton.IsChecked = tool == EditorTool.Shapes;
            CropButton.IsChecked = tool == EditorTool.Crop;
            TextActionsButton.IsChecked = tool == EditorTool.TextActions;
            RulerButton.IsChecked = surface.RulerVisible;
            PenOptions.Visibility = Visible(tool == EditorTool.Pen);
            HighlighterOptions.Visibility = Visible(tool == EditorTool.Highlighter);
            ShapeOptions.Visibility = Visible(tool == EditorTool.Shapes);
            CropOptions.Visibility = Visible(tool == EditorTool.Crop);
            TextOptions.Visibility = Visible(tool == EditorTool.TextActions);
            var showOptions = doc.Kind == DocumentKind.Picture && tool is EditorTool.Pen or EditorTool.Highlighter or EditorTool.Shapes or EditorTool.Crop or EditorTool.TextActions;
            OptionsBar.Visibility = Visible(showOptions);
            UpdateDimensions();
        }

        private void OnRuler(object sender, RoutedEventArgs e)
        {
            Active?.Surface.ToggleRuler();
            SyncToolUi();
        }

        private void OnInkOptionChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => ApplyInkOptions();

        private void ApplyInkOptions()
        {
            if (Active is not { } doc || PenSize == null || HighlighterSize == null)
            {
                return;
            }

            doc.Surface.SetPen(_penColor, PenSize.Value);
            doc.Surface.SetHighlighter(_highlighterColor, HighlighterSize.Value);
        }

        private void OnShapeKind(object sender, RoutedEventArgs e)
        {
            // The default shape's Checked fires while the XAML loads, before its Tag is set.
            if (((FrameworkElement)sender).Tag is not string tag)
            {
                return;
            }

            _shapeKind = Enum.Parse<ShapeKind>(tag);
            if (Active is { } doc)
            {
                doc.Surface.ShapeLayer.DrawKind = _shapeKind;
            }
        }

        private void OnShapeOptionChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => ApplyShapeOptions(true);

        private void ApplyShapeOptions(bool applyToSelection)
        {
            if (Active is not { } doc || FillOpacity == null || ShapeThickness == null)
            {
                return;
            }

            var layer = doc.Surface.ShapeLayer;
            layer.StrokeColor = _outlineColor;
            var fill = BrushFactory.ToColor(_fillColor, Colors.Transparent);
            layer.FillColor = fill.A == 0 ? null : BrushFactory.ToHex(Color.FromArgb((byte)Math.Round(FillOpacity.Value * 2.55), fill.R, fill.G, fill.B));
            layer.Thickness = ShapeThickness.Value;
            if (applyToSelection)
            {
                layer.ApplyStyleToSelected();
            }
        }

        private void OnEmojiButton(object sender, RoutedEventArgs e) => EmojiPopup.IsOpen = true;

        private void OnDeleteShape(object sender, RoutedEventArgs e) => Active?.Surface.ShapeLayer.DeleteSelected();

        private void OnApplyCrop(object sender, RoutedEventArgs e) => Active?.Surface.ApplyCrop();

        private void OnCancelCrop(object sender, RoutedEventArgs e) => Active?.Surface.SetTool(EditorTool.None);

        private void OnUndo(object sender, RoutedEventArgs e) => Active?.Surface.Undo();

        private void OnRedo(object sender, RoutedEventArgs e) => Active?.Surface.Redo();

        private void OnHistoryChanged(SnipDocument doc)
        {
            if (ReferenceEquals(doc, Active))
            {
                UndoButton.IsEnabled = doc.Surface.History.CanUndo;
                RedoButton.IsEnabled = doc.Surface.History.CanRedo;
                UpdateDimensions();
            }

            if (doc.Kind == DocumentKind.Picture && _services.Settings.AutoCopyScreenshotChanges && doc.Surface.History.IsDirty)
            {
                _autoCopyDocument = doc;
                _autoCopyTimer.Stop();
                _autoCopyTimer.Start();
            }
        }

        private void AutoCopy()
        {
            _autoCopyTimer.Stop();
            if (_autoCopyDocument?.Surface.RenderComposite() is { } image)
            {
                _services.Clipboard.SetImage(image);
            }

            _autoCopyDocument = null;
        }

        private void UpdateDimensions()
        {
            DimensionsText.Text = Active is { Kind: DocumentKind.Picture } doc && doc.Surface.HasImage
                ? $"{(int)doc.Surface.CropRect.Width} × {(int)doc.Surface.CropRect.Height} px"
                : string.Empty;
        }

        // ---------- text actions ----------
        private async Task<bool> EnsureOcrAsync(SnipDocument doc)
        {
            if (doc.Surface.Words != null)
            {
                return true;
            }

            if (doc.Surface.Image is not { } image)
            {
                return false;
            }

            var generation = ++doc.OcrGeneration;
            SetStatus(doc, "Recognizing text…");
            try
            {
                var words = await _services.Ocr.RecognizeAsync(image);
                if (generation != doc.OcrGeneration || doc.IsClosed)
                {
                    return false;
                }

                doc.Surface.SetWords(words);
                SetStatus(doc, string.Empty);
                return true;
            }
            catch (InvalidOperationException ex)
            {
                SetStatus(doc, ex.Message);
                return false;
            }
        }

        private async Task PreScanTextAsync(SnipDocument doc)
        {
            if (await EnsureOcrAsync(doc) && doc.Surface.Words is { Count: > 0 } && doc.Surface.Tool != EditorTool.TextActions)
            {
                doc.TextBadgeVisible = true;
            }
        }

        private void OnTextBadge(object sender, RoutedEventArgs e)
        {
            if (Active is { } doc)
            {
                _ = SelectToolAsync(doc, EditorTool.TextActions);
            }
        }

        private void OnCopyAllText(object sender, RoutedEventArgs e)
        {
            if (Active is not { } doc)
            {
                return;
            }

            var text = OcrTextComposer.ComposeAll(doc.Surface.Words ?? Array.Empty<OcrWord>(), _services.Settings.TextExtractorRemoveLineBreaks);
            if (text.Length > 0)
            {
                _services.Clipboard.SetText(text);
                SetStatus(doc, "All text copied.");
            }
        }

        private void OnCopySelectedText(object sender, RoutedEventArgs e) => CopySelectedText();

        private bool CopySelectedText()
        {
            if (Active is not { } doc)
            {
                return false;
            }

            var text = doc.Surface.TextActions.SelectedText(_services.Settings.TextExtractorRemoveLineBreaks);
            if (text.Length == 0)
            {
                return false;
            }

            _services.Clipboard.SetText(text);
            SetStatus(doc, "Text copied.");
            return true;
        }

        private void OnQuickRedact(object sender, RoutedEventArgs e)
        {
            var menu = MenuFactory.Create(RedactButton);
            menu.Items.Add(MenuFactory.Item("Redact email addresses and phone numbers", () => Redact(null)));
            menu.Items.Add(MenuFactory.Item("Redact email addresses", () => Redact(SensitiveTextKind.Email)));
            menu.Items.Add(MenuFactory.Item("Redact phone numbers", () => Redact(SensitiveTextKind.PhoneNumber)));
            menu.IsOpen = true;
        }

        private void Redact(SensitiveTextKind? only)
        {
            if (Active is not { } doc)
            {
                return;
            }

            var matches = SensitiveTextDetector.Detect(doc.Surface.Words ?? Array.Empty<OcrWord>())
                .Where(m => only == null || m.Kind == only)
                .ToList();
            var count = doc.Surface.Redact(matches);
            TextStatus.Text = count == 0 ? "Nothing to redact." : $"Redacted {matches.Count} item(s). Use Undo to restore.";
        }

        // ---------- output ----------
        private void OnSave(object sender, RoutedEventArgs e)
        {
            if (Active is { } doc)
            {
                Save(doc);
            }
        }

        private bool Save(SnipDocument doc) => doc.Kind switch
        {
            DocumentKind.Picture => SaveImage(doc),
            DocumentKind.Video => SaveVideo(doc),
            DocumentKind.Text => SaveText(doc),
            _ => false,
        };

        private bool SaveImage(SnipDocument doc)
        {
            if (doc.Surface.RenderComposite() is not { } image)
            {
                return false;
            }

            Directory.CreateDirectory(_services.ScreenshotsFolder);
            var dialog = new SaveFileDialog
            {
                Filter = ImageFileWriter.SaveFilter,
                FileName = _services.FileNamer.ScreenshotName(),
                InitialDirectory = _services.ScreenshotsFolder,
                AddExtension = true,
            };
            if (dialog.ShowDialog(this) != true)
            {
                return false;
            }

            _services.ImageWriter.Save(image, dialog.FileName);
            doc.MarkSaved(dialog.FileName);
            SetStatus(doc, $"Saved to {dialog.FileName}");
            return true;
        }

        private bool SaveVideo(SnipDocument doc)
        {
            Directory.CreateDirectory(_services.RecordingsFolder);
            var dialog = new SaveFileDialog
            {
                Filter = "MP4 video|*.mp4",
                FileName = Path.GetFileName(doc.VideoPath) ?? string.Empty,
                InitialDirectory = _services.RecordingsFolder,
                AddExtension = true,
            };
            if (dialog.ShowDialog(this) != true || doc.VideoPath is not { } source)
            {
                return false;
            }

            if (!string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(source), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(source, dialog.FileName, true);
            }

            doc.MarkSaved(dialog.FileName);
            SetStatus(doc, $"Saved to {dialog.FileName}");
            return true;
        }

        private bool SaveText(SnipDocument doc)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Text file|*.txt",
                FileName = Path.ChangeExtension(_services.FileNamer.ScreenshotName(), ".txt"),
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                AddExtension = true,
            };
            if (dialog.ShowDialog(this) != true)
            {
                return false;
            }

            File.WriteAllText(dialog.FileName, doc.TextView.Text);
            doc.MarkSaved(dialog.FileName);
            SetStatus(doc, $"Saved to {dialog.FileName}");
            return true;
        }

        private void OnCopy(object sender, RoutedEventArgs e) => Copy();

        private void Copy()
        {
            if (Active is not { } doc)
            {
                return;
            }

            switch (doc.Kind)
            {
                case DocumentKind.Video when doc.VideoPath != null:
                    _services.Clipboard.SetFile(doc.VideoPath);
                    SetStatus(doc, "Recording copied.");
                    break;
                case DocumentKind.Text:
                    var text = doc.TextView.SelectedText.Length > 0 ? doc.TextView.SelectedText : doc.TextView.Text;
                    if (text.Length > 0)
                    {
                        _services.Clipboard.SetText(text);
                        SetStatus(doc, doc.TextView.SelectedText.Length > 0 ? "Selection copied." : "All text copied.");
                    }

                    break;
                case DocumentKind.Color when doc.PickedColor is { } color:
                    var value = ColorFormatter.Format(color.R, color.G, color.B, _services.Settings.ColorPickerFormat);
                    _services.Clipboard.SetText(value);
                    SetStatus(doc, $"Copied {value}");
                    break;
                case DocumentKind.Picture:
                    if (doc.Surface.Tool == EditorTool.TextActions && CopySelectedText())
                    {
                        return;
                    }

                    if (doc.Surface.RenderComposite() is { } image)
                    {
                        _services.Clipboard.SetImage(image);
                        SetStatus(doc, "Copied to clipboard.");
                    }

                    break;
            }
        }

        private void OnShare(object sender, RoutedEventArgs e)
        {
            if (Active is not { } doc)
            {
                return;
            }

            var path = doc.Kind switch
            {
                DocumentKind.Video => doc.VideoPath,
                DocumentKind.Text => WriteTempText(doc),
                DocumentKind.Picture => WriteTempImage(doc),
                _ => null,
            };
            if (path != null)
            {
                _services.Share.ShareFile(Handle, path, Path.GetFileName(path));
            }
        }

        private string? WriteTempImage(SnipDocument doc)
        {
            if (doc.Surface.RenderComposite() is not { } image)
            {
                return null;
            }

            var path = DefaultFolders.NewTempFile(_services.FileNamer.ScreenshotName());
            _services.ImageWriter.Save(image, path);
            return path;
        }

        private string WriteTempText(SnipDocument doc)
        {
            var path = DefaultFolders.NewTempFile(Path.ChangeExtension(_services.FileNamer.ScreenshotName(), ".txt"));
            File.WriteAllText(path, doc.TextView.Text);
            return path;
        }

        private void Print(SnipDocument doc)
        {
            if (doc.Surface.RenderComposite() is not { } image)
            {
                return;
            }

            var dialog = new PrintDialog();
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            var scale = Math.Min(1, Math.Min(dialog.PrintableAreaWidth / image.PixelWidth, dialog.PrintableAreaHeight / image.PixelHeight));
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawImage(image, new Rect(0, 0, image.PixelWidth * scale, image.PixelHeight * scale));
            }

            dialog.PrintVisual(visual, TabTitleFormatter.AppName);
        }

        private void EditInPaint(SnipDocument doc)
        {
            if (WriteTempImage(doc) is { } path)
            {
                Process.Start(new ProcessStartInfo("mspaint.exe", $"\"{path}\"") { UseShellExecute = true });
            }
        }

        private void OpenFolder(string folder)
        {
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        }

        private void OnZoomMenu(object sender, RoutedEventArgs e)
        {
            if (Active is not { } doc)
            {
                return;
            }

            var surface = doc.Surface;
            var menu = MenuFactory.Create(ZoomButton);
            menu.Items.Add(MenuFactory.Item("Zoom in", surface.ZoomIn, "Ctrl+Plus"));
            menu.Items.Add(MenuFactory.Item("Zoom out", surface.ZoomOut, "Ctrl+Minus"));
            menu.Items.Add(MenuFactory.Item("Actual size", surface.ActualSize, "Ctrl+1"));
            menu.Items.Add(MenuFactory.Item("Fit to window", surface.FitToWindow, "Ctrl+0"));
            menu.IsOpen = true;
        }

        private void OnMore(object sender, RoutedEventArgs e)
        {
            if (Active is not { } doc)
            {
                return;
            }

            var menu = MenuFactory.Create((UIElement)sender);
            if (doc.Kind is DocumentKind.Picture or DocumentKind.Video or DocumentKind.Text)
            {
                menu.Items.Add(MenuFactory.Item("Save as", () => Save(doc), "Ctrl+S"));
            }

            menu.Items.Add(MenuFactory.Item("Open file", OpenFileDialog, "Ctrl+O"));
            if (doc.Kind == DocumentKind.Picture)
            {
                menu.Items.Add(MenuFactory.Item("Print", () => Print(doc), "Ctrl+P"));
                menu.Items.Add(MenuFactory.Item("Edit with Paint", () => EditInPaint(doc)));
                menu.Items.Add(MenuFactory.Item("Open Screenshots folder", () => OpenFolder(_services.ScreenshotsFolder)));
            }
            else if (doc.Kind == DocumentKind.Video)
            {
                menu.Items.Add(MenuFactory.Item("Open Screen Recordings folder", () => OpenFolder(_services.RecordingsFolder)));
            }

            menu.Items.Add(new Separator());
            menu.Items.Add(MenuFactory.Item("New tab", NewTab, "Ctrl+T"));
            menu.Items.Add(MenuFactory.Item("New window", () => _controller.NewWindow(), "Ctrl+Shift+N"));
            menu.Items.Add(new Separator());
            menu.Items.Add(MenuFactory.Item("Settings", () => _controller.OpenSettings(this)));
            menu.Items.Add(MenuFactory.Item("Send feedback", () => Process.Start(new ProcessStartInfo(_services.Configuration.FeedbackUrl) { UseShellExecute = true })));
            menu.IsOpen = true;
        }

        // ---------- video ----------
        private void OnTrim(object sender, RoutedEventArgs e) => Active?.Video.ShowTrim();

        private void OnExportGif(object sender, RoutedEventArgs e)
        {
            if (Active is not { VideoPath: { } path } doc || doc.Video.Selection is not { } range)
            {
                return;
            }

            new GifExportWindow(_services, path, range, doc.Video.VideoWidth, doc.Video.VideoHeight) { Owner = this }.ShowDialog();
        }

        /// <summary>
        /// Shows the video tools' labels only while the centered tools clear the buttons on the right; a narrow window
        /// keeps just their icons (and tooltips).
        /// </summary>
        private void OnVideoBarSizeChanged(object sender, SizeChangedEventArgs e)
        {
            var labels = new[] { TrimLabel, ExportGifLabel, CompressLabel };
            foreach (var label in labels)
            {
                label.Visibility = Visibility.Visible;
            }

            VideoTools.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            VideoActions.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var fits = (VideoBar.ActualWidth - VideoTools.DesiredSize.Width) / 2 >= VideoActions.DesiredSize.Width;
            foreach (var label in labels)
            {
                label.Visibility = fits ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void OnCompress(object sender, RoutedEventArgs e)
        {
            if (Active is not { VideoPath: { } path } doc || doc.Video.Selection is not { } range)
            {
                return;
            }

            doc.Video.Pause();
            new CompressVideoWindow(_services, path, range) { Owner = this }.ShowDialog();
        }

                private async Task SaveTrimmedAsync(SnipDocument doc, TrimRange range)
        {
            if (doc.VideoPath is not { } source)
            {
                return;
            }

            Directory.CreateDirectory(_services.RecordingsFolder);
            var dialog = new SaveFileDialog
            {
                Filter = "MP4 video|*.mp4",
                FileName = _services.FileNamer.RecordingName(),
                InitialDirectory = _services.RecordingsFolder,
                AddExtension = true,
            };
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            var sourceWasUnsaved = doc.VideoIsUnsaved;
            var overwritesSource = string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(source), StringComparison.OrdinalIgnoreCase);
            var temp = Path.Combine(DefaultFolders.Temp, $"trim-{Guid.NewGuid():N}.mp4");
            try
            {
                var progress = new Progress<double>(p => SetStatus(doc, $"Trimming… {p:P0}"));
                await _services.Trimmer.TrimAsync(source, temp, range, progress);
                if (doc.IsClosed)
                {
                    // The user already chose where to save: finish that even though the tab has gone.
                    File.Copy(temp, dialog.FileName, true);
                    return;
                }

                if (overwritesSource)
                {
                    // The player holds the file open, so it has to let go before the copy can replace it.
                    doc.ReleaseVideo();
                }

                File.Copy(temp, dialog.FileName, true);
                doc.LoadVideo(dialog.FileName, false);
                SetStatus(doc, $"Trimmed recording saved to {dialog.FileName}");
                if (ReferenceEquals(doc, Active))
                {
                    RefreshActive();
                }

                if (_services.Settings.AutoCopyRecordingChanges)
                {
                    _services.Clipboard.SetFile(dialog.FileName);
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
            {
                if (!doc.IsClosed && doc.VideoPath == null && File.Exists(source))
                {
                    // Keep the user's recording loaded (and its unsaved state) when the save didn't happen.
                    doc.LoadVideo(source, sourceWasUnsaved);
                }

                SetStatus(doc, $"Trim failed: {ex.Message}");
            }
            finally
            {
                TryDelete(temp);
            }
        }

        // ---------- keyboard & lifetime ----------
        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            var modifiers = Keyboard.Modifiers;
            var ctrl = modifiers.HasFlag(ModifierKeys.Control);
            var shift = modifiers.HasFlag(ModifierKeys.Shift);
            var alt = modifiers == ModifierKeys.Alt;
            var ctrlAlt = modifiers == (ModifierKeys.Control | ModifierKeys.Alt);
            var doc = Active;
            var hasImage = doc is { Kind: DocumentKind.Picture } && doc.Surface.HasImage;
            var surface = doc?.Surface;
            var handled = true;
            switch (key)
            {
                // Tabs (common tabbed-editor shortcuts; Ctrl+N stays "new snip").
                case Key.T when ctrl && !shift:
                    NewTab();
                    break;
                case Key.N when ctrl && shift:
                    _controller.NewWindow();
                    break;
                case Key.W when ctrl && shift:
                    Close();
                    break;
                case Key.W or Key.F4 when ctrl && doc != null:
                    CloseTab(doc);
                    break;
                case Key.Tab when ctrl:
                case Key.PageDown or Key.PageUp when ctrl:
                    if (shift || key == Key.PageUp)
                    {
                        _tabs.ActivatePrevious();
                    }
                    else
                    {
                        _tabs.ActivateNext();
                    }

                    break;
                // AltGr arrives as Ctrl+Alt: in a text box AltGr+digit types a character ({, [, ]) on many layouts.
                case >= Key.D1 and <= Key.D9 when ctrlAlt && Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase:
                    _tabs.ActivateAt(TabList<SnipDocument>.ShortcutIndex(key - Key.D0, _tabs.Count));
                    break;

                // Capture and output.
                case Key.N when ctrl || alt:
                    _ = StartNewAsync();
                    break;
                case Key.M when alt:
                    ModeCombo.IsDropDownOpen = true;
                    break;
                case Key.D when alt:
                    DelayCombo.SelectedIndex = DelayOptions.Seconds.ToList().IndexOf(DelayOptions.Next(SelectedDelay));
                    if (doc != null)
                    {
                        SetStatus(doc, $"Delay: {DelayOptions.Label(SelectedDelay)}");
                    }

                    break;
                case Key.S when ctrl && doc is { IsEmpty: false }:
                    Save(doc);
                    break;
                case Key.O when ctrl:
                    OpenFileDialog();
                    break;
                case Key.C when ctrl && doc is { IsEmpty: false } && !(doc.Kind == DocumentKind.Color && Keyboard.FocusedElement is TextBox):
                    Copy();
                    break;

                // Picture editing.
                case Key.Z when ctrl && !shift && hasImage:
                    surface!.Undo();
                    break;
                case Key.Y when ctrl && hasImage:
                case Key.Z when ctrl && shift && hasImage:
                    surface!.Redo();
                    break;
                case Key.P when ctrl && hasImage:
                    Print(doc!);
                    break;
                case Key.R when ctrl && hasImage:
                    surface!.ToggleRuler();
                    SyncToolUi();
                    break;
                case Key.A when ctrl && hasImage && surface!.Tool == EditorTool.TextActions:
                    surface.TextActions.SelectAll();
                    break;
                case Key.OemPlus or Key.Add when ctrl && hasImage:
                    surface!.ZoomIn();
                    break;
                case Key.OemMinus or Key.Subtract when ctrl && hasImage:
                    surface!.ZoomOut();
                    break;
                case Key.D0 or Key.NumPad0 when ctrl && !ctrlAlt && hasImage:
                    surface!.FitToWindow();
                    break;
                case Key.D1 or Key.NumPad1 when ctrl && !ctrlAlt && hasImage:
                    surface!.ActualSize();
                    break;
                case Key.Delete when hasImage && surface!.Tool == EditorTool.Shapes:
                    surface.ShapeLayer.DeleteSelected();
                    break;
                case Key.Enter when hasImage && surface!.Tool == EditorTool.Crop:
                    surface.ApplyCrop();
                    break;
                case Key.Escape when hasImage && surface!.Tool != EditorTool.None:
                    surface.SetTool(EditorTool.None);
                    break;
                case Key.Space when doc is { Kind: DocumentKind.Video }:
                    doc.Video.TogglePlay();
                    break;
                default:
                    handled = false;
                    break;
            }

            e.Handled = handled;
        }

        /// <summary>
        /// Asks whether to save a tab before it closes, when the settings say to. Returns false if the user cancels
        /// (or a save they asked for did not happen).
        /// </summary>
        private bool ConfirmClose(SnipDocument doc)
        {
            if (!TabClosePolicy.ShouldAsk(doc.Kind, doc.IsDirty, _services.Settings.AskToSaveEditedScreenshots, _services.Settings.AskToSaveEditedRecordings))
            {
                return true;
            }

            _tabs.Activate(doc);
            var question = doc.Kind == DocumentKind.Video ? $"Save the recording {doc.Title}?" : $"Save changes to {doc.Title}?";
            var result = MessageBox.Show(this, question, TabTitleFormatter.AppName, MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            return result == MessageBoxResult.No || (result == MessageBoxResult.Yes && Save(doc));
        }

        private void OnClosing(object? sender, CancelEventArgs e)
        {
            if (!_closingWithoutPrompts)
            {
                // Like Notepad: closing the last window keeps its tabs for next time instead of asking about each one.
                if (_controller.KeepsSessionOnClose(this))
                {
                    if (!_controller.SaveSession(new[] { this }))
                    {
                        // The ask-to-save settings are off by default, so falling back to prompts could close unsaved
                        // tabs silently; stay open instead.
                        e.Cancel = true;
                        return;
                    }
                }
                else
                {
                    foreach (var doc in _tabs.Items.ToList())
                    {
                        if (!ConfirmClose(doc))
                        {
                            e.Cancel = true;
                            return;
                        }
                    }

                    _controller.ForgetSessionIfLast(this);
                }
            }

            _autoCopyTimer.Stop();
            foreach (var doc in _tabs.Items.ToList())
            {
                if (_unsubscribe.Remove(doc, out var unsubscribe))
                {
                    unsubscribe();
                }

                doc.Close();
            }

            _controller.OnEditorClosed(this);
        }

        private void BuildSwatches(StackPanel panel, IReadOnlyList<string> colors, string group, string selected, Action<string> onSelect)
        {
            foreach (var color in colors)
            {
                var transparent = BrushFactory.ToColor(color, Colors.Transparent).A == 0;
                var swatch = new RadioButton
                {
                    GroupName = $"{group}-{GetHashCode()}",
                    Style = (Style)FindResource("SwatchRadio"),
                    Background = transparent ? CreateNoFillBrush() : BrushFactory.ToBrush(color),
                    ToolTip = transparent ? "No fill" : color[3..],
                    IsChecked = color == selected,
                };
                swatch.Checked += (_, _) => onSelect(color);
                panel.Children.Add(swatch);
            }
        }

        private static Brush CreateNoFillBrush()
        {
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            brush.GradientStops.Add(new GradientStop(Colors.White, 0.46));
            brush.GradientStops.Add(new GradientStop(Colors.Red, 0.47));
            brush.GradientStops.Add(new GradientStop(Colors.Red, 0.53));
            brush.GradientStops.Add(new GradientStop(Colors.White, 0.54));
            brush.Freeze();
            return brush;
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // Temp files that are still locked are cleaned up with the temp folder.
            }
        }
    }
}
