using Microsoft.Win32;

namespace SnippingToolPro9000.Platform.Windowing
{
    /// <summary>
    /// Reads whether Windows apps are set to light or dark mode.
    /// </summary>
    public static class SystemThemeReader
    {
        public static bool AppsUseLightTheme()
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is not int value || value != 0;
        }
    }
}
