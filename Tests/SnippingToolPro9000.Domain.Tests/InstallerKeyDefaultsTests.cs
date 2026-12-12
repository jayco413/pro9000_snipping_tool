using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class InstallerKeyDefaultsTests
    {
        [Fact]
        public void Apply_InstallerFlagOnFirstRun_TurnsBothKeysOn()
        {
            var settings = new AppSettings();
            Assert.True(InstallerKeyDefaults.Apply(settings, true));
            Assert.True(settings.UsePrintScreenKey);
            Assert.True(settings.UseWindowsSnippingShortcuts);
            Assert.True(settings.InstallerKeyDefaultsApplied);
        }

        [Fact]
        public void Apply_AlreadyApplied_KeepsTheUsersChoice()
        {
            var settings = new AppSettings { InstallerKeyDefaultsApplied = true, UsePrintScreenKey = false, UseWindowsSnippingShortcuts = false };
            Assert.False(InstallerKeyDefaults.Apply(settings, true));
            Assert.False(settings.UsePrintScreenKey);
            Assert.False(settings.UseWindowsSnippingShortcuts);
        }

        [Fact]
        public void Apply_NoInstallerFlag_ChangesNothing()
        {
            var settings = new AppSettings();
            Assert.False(InstallerKeyDefaults.Apply(settings, false));
            Assert.False(settings.UsePrintScreenKey);
            Assert.False(settings.InstallerKeyDefaultsApplied);
        }

        [Fact]
        public void SettingsFromBeforeThisFeature_LoadWithKeysOffAndDefaultsNotApplied()
        {
            var settings = SettingsSerializer.Deserialize("{ \"UsePrintScreenKey\": true }");
            Assert.True(settings.UsePrintScreenKey);
            Assert.False(settings.UseWindowsSnippingShortcuts);
            Assert.False(settings.InstallerKeyDefaultsApplied);
        }
    }
}
