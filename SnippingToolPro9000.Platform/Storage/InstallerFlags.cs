using Microsoft.Win32;

namespace SnippingToolPro9000.Platform.Storage
{
    /// <summary>
    /// Machine-wide choices the installer records in HKLM\SOFTWARE\Snipping Tool Pro 9000.
    /// </summary>
    public static class InstallerFlags
    {
        private const string KeyPath = @"SOFTWARE\Snipping Tool Pro 9000";

        /// <summary>True when the installer was told to take over Print Screen and Windows+Shift+S / R.</summary>
        public static bool TakeOverScreenshotKeys()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(KeyPath);
                return key?.GetValue("TakeOverScreenshotKeys") is int value && value != 0;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
                return false;
            }
        }
    }
}
