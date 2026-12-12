using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Applies the installer's choice to take over the screenshot keys. The installer writes a machine-wide flag; each
    /// user's settings take it once, the first time the app runs for them, and after that the user's own choice wins.
    /// </summary>
    public static class InstallerKeyDefaults
    {
        /// <summary>Turns the screenshot keys on if the installer asked for it and this user hasn't had that yet.</summary>
        /// <returns>True when <paramref name="settings"/> changed and should be saved.</returns>
        public static bool Apply(AppSettings settings, bool installerTakesOverKeys)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (!installerTakesOverKeys || settings.InstallerKeyDefaultsApplied)
            {
                return false;
            }

            settings.UsePrintScreenKey = true;
            settings.UseWindowsSnippingShortcuts = true;
            settings.InstallerKeyDefaultsApplied = true;
            return true;
        }
    }
}
