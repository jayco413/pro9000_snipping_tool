using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class SettingsSerializerTests
    {
        [Fact]
        public void RoundTrip_KeepsValuesAndWritesEnumsAsText()
        {
            var settings = new AppSettings { LastCaptureMode = CaptureMode.Window, Theme = AppTheme.Dark, BorderThickness = 4, AddBorder = true };

            var json = SettingsSerializer.Serialize(settings);
            var restored = SettingsSerializer.Deserialize(json);

            Assert.Contains("\"Window\"", json, StringComparison.Ordinal);
            Assert.Equal(CaptureMode.Window, restored.LastCaptureMode);
            Assert.Equal(AppTheme.Dark, restored.Theme);
            Assert.Equal(4, restored.BorderThickness);
            Assert.True(restored.AddBorder);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("{ not json")]
        public void MissingOrCorruptFile_FallsBackToDefaults(string? json)
        {
            var settings = SettingsSerializer.Deserialize(json);

            Assert.True(settings.AutoSaveScreenshots);
            Assert.Equal(CaptureMode.Rectangle, settings.LastCaptureMode);
        }

        [Fact]
        public void ScrollingMode_RoundTrips()
        {
            var json = SettingsSerializer.Serialize(new AppSettings { LastCaptureMode = CaptureMode.Scrolling });

            Assert.Equal(CaptureMode.Scrolling, SettingsSerializer.Deserialize(json).LastCaptureMode);
        }

        [Fact]
        public void OlderFileWithoutNewSettings_KeepsDefaultsForThem()
        {
            var settings = SettingsSerializer.Deserialize("{\"AddBorder\": true}");

            Assert.True(settings.AddBorder);
            Assert.True(settings.RunInBackground);
            Assert.True(settings.GlobalHotkeysEnabled);
            Assert.Equal(25, settings.CompressTargetMegabytes);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-3")]
        [InlineData("1e9")]
        public void CompressTargetOutOfRange_FallsBackToTheDefault(string value)
        {
            var settings = SettingsSerializer.Deserialize($"{{\"CompressTargetMegabytes\": {value}}}");

            Assert.Equal(25, settings.CompressTargetMegabytes);
        }

        [Fact]
        public void CompressTarget_RoundTrips()
        {
            var json = SettingsSerializer.Serialize(new AppSettings { CompressTargetMegabytes = 7.5 });

            Assert.Equal(7.5, SettingsSerializer.Deserialize(json).CompressTargetMegabytes);
        }

        [Fact]
        public void OutOfRangeValues_AreClamped()
        {
            var settings = SettingsSerializer.Deserialize("{\"BorderThickness\": 99, \"LastDelaySeconds\": 4}");

            Assert.Equal(20, settings.BorderThickness);
            Assert.Equal(3, settings.LastDelaySeconds);
        }

        [Fact]
        public void Deserialize_SettingsFromBeforeTabs_ContinuesPreviousSessionByDefault()
        {
            // A settings file written before tabs existed has no ContinuePreviousSession key.
            var settings = SettingsSerializer.Deserialize("{ \"MultipleWindows\": true, \"RunInBackground\": false }");
            Assert.True(settings.ContinuePreviousSession);
            Assert.True(settings.MultipleWindows);
        }

        [Fact]
        public void RoundTrip_KeepsContinuePreviousSessionOff()
        {
            var settings = new AppSettings { ContinuePreviousSession = false };
            Assert.False(SettingsSerializer.Deserialize(SettingsSerializer.Serialize(settings)).ContinuePreviousSession);
        }
    }
}
