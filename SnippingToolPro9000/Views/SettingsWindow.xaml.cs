using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Editor;
using SnippingToolPro9000.Services;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Settings page. Every change is saved immediately.
    /// </summary>
    public partial class SettingsWindow : Window
    {
        private readonly AppServices _services;
        private bool _loading = true;

        public SettingsWindow(AppServices services)
        {
            InitializeComponent();
            _services = services;
            var s = services.Settings;
            PrintScreen.IsChecked = s.UsePrintScreenKey;
            WindowsSnippingShortcuts.IsChecked = s.UseWindowsSnippingShortcuts;
            AutoCopyScreenshots.IsChecked = s.AutoCopyScreenshotChanges;
            AutoSaveScreenshots.IsChecked = s.AutoSaveScreenshots;
            AskToSaveScreenshots.IsChecked = s.AskToSaveEditedScreenshots;
            MultipleWindows.IsChecked = s.MultipleWindows;
            AddBorder.IsChecked = s.AddBorder;
            BorderSize.Value = s.BorderThickness;
            PreScan.IsChecked = s.TextRecognitionPreScan;
            RemoveLineBreaks.IsChecked = s.TextExtractorRemoveLineBreaks;
            AutoCopyRecordings.IsChecked = s.AutoCopyRecordingChanges;
            AutoSaveRecordings.IsChecked = s.AutoSaveRecordings;
            AskToSaveRecordings.IsChecked = s.AskToSaveEditedRecordings;
            Microphone.IsChecked = s.RecordMicrophoneByDefault;
            SystemAudio.IsChecked = s.RecordSystemAudioByDefault;
            RunInBackground.IsChecked = s.RunInBackground;
            ContinueSession.IsChecked = s.ContinuePreviousSession;
            GlobalHotkeys.IsChecked = s.GlobalHotkeysEnabled;
            ThemeLight.IsChecked = s.Theme == AppTheme.Light;
            ThemeDark.IsChecked = s.Theme == AppTheme.Dark;
            ThemeSystem.IsChecked = s.Theme == AppTheme.System;
            foreach (var format in Enum.GetValues<ColorFormat>())
            {
                ColorFormatCombo.Items.Add(format.ToString().ToUpperInvariant());
            }

            ColorFormatCombo.SelectedIndex = (int)s.ColorPickerFormat;

            foreach (var color in ColorPalette.Pen)
            {
                var swatch = new RadioButton
                {
                    GroupName = "border",
                    Style = (Style)FindResource("SwatchRadio"),
                    Background = BrushFactory.ToBrush(color),
                    ToolTip = color[3..],
                    IsChecked = string.Equals(color, s.BorderColor, StringComparison.OrdinalIgnoreCase),
                };
                swatch.Checked += (_, _) => _services.UpdateSettings(x => x.BorderColor = color);
                BorderSwatches.Children.Add(swatch);
            }

            var config = services.Configuration.Hotkeys;
            HotkeyList.Text = $"Snip: {config.Snip}\nRecord: {config.Record}\nText extractor: {config.TextExtractor}\nColor picker: {config.ColorPicker}";
            VersionText.Text = $"Version {Assembly.GetExecutingAssembly().GetName().Version}";
            RefreshDerived();
            _loading = false;
        }

        private void OnChanged(object sender, RoutedEventArgs e) => Persist();

        private void OnSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Persist();

        private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => Persist();

        private void Persist()
        {
            if (_loading)
            {
                return;
            }

            _services.UpdateSettings(s =>
            {
                s.UsePrintScreenKey = PrintScreen.IsChecked == true;
                s.UseWindowsSnippingShortcuts = WindowsSnippingShortcuts.IsChecked == true;
                s.AutoCopyScreenshotChanges = AutoCopyScreenshots.IsChecked == true;
                s.AutoSaveScreenshots = AutoSaveScreenshots.IsChecked == true;
                s.AskToSaveEditedScreenshots = AskToSaveScreenshots.IsChecked == true;
                s.MultipleWindows = MultipleWindows.IsChecked == true;
                s.AddBorder = AddBorder.IsChecked == true;
                s.BorderThickness = (int)BorderSize.Value;
                s.TextRecognitionPreScan = PreScan.IsChecked == true;
                s.TextExtractorRemoveLineBreaks = RemoveLineBreaks.IsChecked == true;
                s.ColorPickerFormat = (ColorFormat)Math.Max(0, ColorFormatCombo.SelectedIndex);
                s.AutoCopyRecordingChanges = AutoCopyRecordings.IsChecked == true;
                s.AutoSaveRecordings = AutoSaveRecordings.IsChecked == true;
                s.AskToSaveEditedRecordings = AskToSaveRecordings.IsChecked == true;
                s.RecordMicrophoneByDefault = Microphone.IsChecked == true;
                s.RecordSystemAudioByDefault = SystemAudio.IsChecked == true;
                s.RunInBackground = RunInBackground.IsChecked == true;
                s.ContinuePreviousSession = ContinueSession.IsChecked == true;
                s.GlobalHotkeysEnabled = GlobalHotkeys.IsChecked == true;
                s.Theme = ThemeLight.IsChecked == true ? AppTheme.Light : ThemeDark.IsChecked == true ? AppTheme.Dark : AppTheme.System;
            });
            RefreshDerived();
        }

        private void RefreshDerived()
        {
            ScreenshotsFolder.Text = _services.ScreenshotsFolder;
            RecordingsFolder.Text = _services.RecordingsFolder;
            BorderOptions.IsEnabled = AddBorder.IsChecked == true;
            BorderThicknessText.Text = $"{(int)BorderSize.Value} px";
        }

        private void OnChangeScreenshotsFolder(object sender, RoutedEventArgs e)
        {
            if (PickFolder(_services.ScreenshotsFolder) is { } folder)
            {
                _services.UpdateSettings(s => s.ScreenshotsFolder = folder);
                RefreshDerived();
            }
        }

        private void OnChangeRecordingsFolder(object sender, RoutedEventArgs e)
        {
            if (PickFolder(_services.RecordingsFolder) is { } folder)
            {
                _services.UpdateSettings(s => s.RecordingsFolder = folder);
                RefreshDerived();
            }
        }

        private string? PickFolder(string initial)
        {
            var dialog = new OpenFolderDialog { InitialDirectory = Directory.Exists(initial) ? initial : null };
            return dialog.ShowDialog(this) == true ? dialog.FolderName : null;
        }
    }
}
