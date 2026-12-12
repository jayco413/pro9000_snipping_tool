using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class CaptureFileNamerTests
    {
        private readonly CaptureFileNamer _namer = new(new FixedClock(new DateTime(2026, 12, 8, 14, 1, 44)));

        [Fact]
        public void ScreenshotName_MatchesSnippingToolFormat()
        {
            Assert.Equal("Screenshot 2026-12-08 140144.png", _namer.ScreenshotName());
        }

        [Fact]
        public void RecordingName_AddsMissingDotToExtension()
        {
            Assert.Equal("Screen Recording 2026-12-08 140144.gif", _namer.RecordingName("gif"));
        }

        [Fact]
        public void MakeUnique_ReturnsOriginalWhenFree()
        {
            var path = CaptureFileNamer.MakeUnique(@"C:\Shots", "a.png", _ => false);

            Assert.Equal(Path.Combine(@"C:\Shots", "a.png"), path);
        }

        [Fact]
        public void MakeUnique_AppendsCounterUntilFree()
        {
            var taken = new HashSet<string>
            {
                Path.Combine(@"C:\Shots", "a.png"),
                Path.Combine(@"C:\Shots", "a (2).png"),
            };

            var path = CaptureFileNamer.MakeUnique(@"C:\Shots", "a.png", taken.Contains);

            Assert.Equal(Path.Combine(@"C:\Shots", "a (3).png"), path);
        }
    }
}
