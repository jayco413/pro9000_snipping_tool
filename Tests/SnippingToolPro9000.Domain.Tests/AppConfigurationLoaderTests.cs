using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class AppConfigurationLoaderTests
    {
        [Fact]
        public void Merge_LetsLaterDocumentsOverrideIndividualKeys()
        {
            var config = AppConfigurationLoader.Merge(new[]
            {
                "{ \"Hotkeys\": { \"Snip\": \"Ctrl+Alt+S\", \"Record\": \"Ctrl+Alt+R\" } }",
                "{ // environment override\n \"Hotkeys\": { \"Snip\": \"Win+Alt+S\", }, }",
            });

            Assert.Equal("Win+Alt+S", config.Hotkeys.Snip);
            Assert.Equal("Ctrl+Alt+R", config.Hotkeys.Record);
            Assert.Equal("Ctrl+Shift+Alt+T", config.Hotkeys.TextExtractor);
        }

        [Fact]
        public void Merge_WithNoDocuments_ReturnsDefaults()
        {
            var config = AppConfigurationLoader.Merge(Array.Empty<string>());

            Assert.Equal("Ctrl+Shift+Alt+S", config.Hotkeys.Snip);
            Assert.False(string.IsNullOrEmpty(config.FeedbackUrl));
        }

        [Fact]
        public void Load_ReadsBaseAndEnvironmentFiles_AndSkipsMissingOnes()
        {
            var folder = Path.Combine(Path.GetTempPath(), "stp9000-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "appsettings.json"), "{ \"FeedbackUrl\": \"https://example.test/base\" }");
                File.WriteAllText(Path.Combine(folder, "appsettings.Test.json"), "{ \"FeedbackUrl\": \"https://example.test/env\" }");

                Assert.Equal("https://example.test/env", AppConfigurationLoader.Load(folder, "Test").FeedbackUrl);
                Assert.Equal("https://example.test/base", AppConfigurationLoader.Load(folder, "Missing").FeedbackUrl);
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}
