using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Decides which of Windows' screenshot keys the app claims: Print Screen on its own, and Windows+Shift+S /
    /// Windows+Shift+R (the Windows snip and record shortcuts). Every other combination, such as
    /// Alt+Print Screen or Windows+Print Screen, stays with Windows.
    /// </summary>
    public static class ScreenshotKeyClassifier
    {
        /// <summary>Virtual-key code of Print Screen.</summary>
        public const int PrintScreenKey = 0x2C;

        public const int SKey = 0x53;

        public const int RKey = 0x52;

        public static ScreenshotKeyAction Classify(int virtualKey, KeyModifierState modifiers, bool claimPrintScreen, bool claimWindowsShortcuts)
        {
            if (virtualKey == PrintScreenKey)
            {
                return claimPrintScreen && !modifiers.Any ? ScreenshotKeyAction.Snip : ScreenshotKeyAction.None;
            }

            var isWindowsShortcut = claimWindowsShortcuts && modifiers is { Win: true, Shift: true, Control: false, Alt: false };
            return isWindowsShortcut switch
            {
                true when virtualKey == SKey => ScreenshotKeyAction.Snip,
                true when virtualKey == RKey => ScreenshotKeyAction.Record,
                _ => ScreenshotKeyAction.None,
            };
        }
    }
}
