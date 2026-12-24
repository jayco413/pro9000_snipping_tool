namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// User settings, persisted per user.
    /// </summary>
    public sealed class AppSettings
    {
        // Snipping
        public bool UsePrintScreenKey { get; set; }

        /// <summary>Windows+Shift+S opens a snip and Windows+Shift+R a recording here instead of in the screenshot tool built into Windows.</summary>
        public bool UseWindowsSnippingShortcuts { get; set; }

        public bool AutoCopyScreenshotChanges { get; set; } = true;

        public bool AutoSaveScreenshots { get; set; } = true;

        public string? ScreenshotsFolder { get; set; }

        public bool AskToSaveEditedScreenshots { get; set; }

        /// <summary>Open each new capture in its own window instead of a new tab.</summary>
        public bool MultipleWindows { get; set; }

        public bool AddBorder { get; set; }

        public string BorderColor { get; set; } = "#FF000000";

        public int BorderThickness { get; set; } = 1;

        public bool TextRecognitionPreScan { get; set; } = true;

        // Screen recording
        public bool AutoCopyRecordingChanges { get; set; } = true;

        public bool AutoSaveRecordings { get; set; } = true;

        public string? RecordingsFolder { get; set; }

        public bool AskToSaveEditedRecordings { get; set; }

        public bool RecordMicrophoneByDefault { get; set; }

        public bool RecordSystemAudioByDefault { get; set; } = true;

        /// <summary>The size limit last used to compress a recording, in megabytes.</summary>
        public double CompressTargetMegabytes { get; set; } = VideoSizeDefaults.TargetMegabytes;

        // Appearance
        public AppTheme Theme { get; set; } = AppTheme.System;

        // Capture state remembered between sessions (Alt+N repeats the last mode)
        public CaptureMode LastCaptureMode { get; set; } = CaptureMode.Rectangle;

        public int LastDelaySeconds { get; set; }

        // SnippingToolPro9000 additions
        public bool RunInBackground { get; set; } = true;

        public bool GlobalHotkeysEnabled { get; set; } = true;

        public ColorFormat ColorPickerFormat { get; set; } = ColorFormat.Hex;

        public bool TextExtractorRemoveLineBreaks { get; set; }

        /// <summary>Keep open tabs when the last window closes and bring them back next time (Notepad's default).</summary>
        public bool ContinuePreviousSession { get; set; } = true;

        /// <summary>
        /// Set once the installer's "take over the screenshot keys" choice has been applied to this user's settings, so
        /// turning the keys off later in Settings sticks.
        /// </summary>
        public bool InstallerKeyDefaultsApplied { get; set; }

        public AppSettings Clone() => (AppSettings)MemberwiseClone();
    }
}
