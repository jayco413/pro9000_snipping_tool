using System.Globalization;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class VideoSizePlannerTests
    {
        private static VideoSource Source(double seconds, int width = 1920, int height = 1080, double fps = 30, long bitrate = 0, bool audio = true) =>
            new(TimeSpan.FromSeconds(seconds), width, height, fps, bitrate, audio);

        private static long TotalBytes(VideoSizePlan plan, double seconds) => (long)((plan.VideoBitrate + plan.AudioBitrate) * seconds / 8);

        [Theory]
        [InlineData(10, 25)]
        [InlineData(60, 25)]
        [InlineData(300, 25)]
        [InlineData(95, 5)]
        [InlineData(600, 100)]
        public void Plan_LeavesHeadroomUnderTheSize(double seconds, double megabytes)
        {
            var target = VideoSizePlanner.ToBytes(megabytes);

            var plan = VideoSizePlanner.Plan(Source(seconds), target);

            Assert.True(plan.Fits);
            Assert.True(TotalBytes(plan, seconds) <= target * VideoSizePlanner.Headroom);
        }

        [Fact]
        public void Plan_KeepsTheFullPictureWhenTheBudgetIsGenerous()
        {
            var plan = VideoSizePlanner.Plan(Source(10), VideoSizePlanner.ToBytes(25));

            Assert.Equal((1920, 1080, 30.0), (plan.Width, plan.Height, plan.FrameRate));
            Assert.Equal(VideoSizePlanner.HighAudioBitrate, plan.AudioBitrate);
        }

        [Fact]
        public void Plan_ShrinksThePictureKeepingItsShapeWhenTheBudgetIsTight()
        {
            var plan = VideoSizePlanner.Plan(Source(300), VideoSizePlanner.ToBytes(25));

            Assert.True(plan.Height < 1080);
            Assert.True(plan.Height >= VideoSizePlanner.MinHeight);
            Assert.Equal(0, plan.Width % 2);
            Assert.Equal(0, plan.Height % 2);
            Assert.InRange(plan.Width / (double)plan.Height, 16 / 9.0 - 0.02, 16 / 9.0 + 0.02);
            Assert.Equal(VideoSizePlanner.LowAudioBitrate, plan.AudioBitrate);
        }

        [Fact]
        public void Plan_DropsTheFrameRateOnceThePictureIsAtItsSmallest()
        {
            var plan = VideoSizePlanner.Plan(Source(300), VideoSizePlanner.ToBytes(10));

            Assert.True(plan.Fits);
            Assert.Equal(VideoSizePlanner.MinHeight, plan.Height);
            Assert.Equal(VideoSizePlanner.ReducedFrameRate, plan.FrameRate);
        }

        [Fact]
        public void Plan_NeverAsksForMoreThanTheSourceBitrate_OrShrinksAPictureThatAlreadyFits()
        {
            // A 4K screen recording at 2.5 Mbps has few bits per pixel; fitting it whole must not shrink it.
            var source = Source(46, 3862, 2110, 29, 2_500_000);

            var plan = VideoSizePlanner.Plan(source, VideoSizePlanner.ToBytes(25));

            Assert.Equal(2_500_000, plan.VideoBitrate);
            Assert.Equal((3862, 2110), (plan.Width, plan.Height));
        }

        [Fact]
        public void Plan_LeavesOutAudioWhenThereIsNone()
        {
            var plan = VideoSizePlanner.Plan(Source(30, audio: false), VideoSizePlanner.ToBytes(10));

            Assert.Equal(0, plan.AudioBitrate);
        }

        [Fact]
        public void Plan_ReportsASizeThatIsTooSmall_AndTheMinimumThatFits()
        {
            var source = Source(95);

            Assert.False(VideoSizePlanner.Plan(source, VideoSizePlanner.ToBytes(1)).Fits);
            var minimum = VideoSizePlanner.MinimumMegabytes(source);
            Assert.Equal(3, minimum);
            Assert.True(VideoSizePlanner.Plan(source, VideoSizePlanner.ToBytes(minimum)).Fits);
        }

        [Fact]
        public void Plan_KeepsSmallPicturesAtTheirOwnHeight()
        {
            var plan = VideoSizePlanner.Plan(Source(600, 400, 240), VideoSizePlanner.ToBytes(5));

            Assert.True(plan.Height <= 240);
        }

        [Fact]
        public void Plan_RejectsAnEmptyVideoOrSize()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => VideoSizePlanner.Plan(Source(0), 1000));
            Assert.Throws<ArgumentOutOfRangeException>(() => VideoSizePlanner.Plan(Source(10), 0));
        }

        [Fact]
        public void NextBudgetScale_ShrinksAfterOvershoot_AndGrowsAfterUndershoot()
        {
            var smaller = VideoSizePlanner.NextBudgetScale(1.0, 25_000_000, 27_000_000);
            var bigger = VideoSizePlanner.NextBudgetScale(1.0, 25_000_000, 18_000_000);

            Assert.True(smaller < 25 / 27.0);
            Assert.InRange(bigger, 1.2, 1.4);
            Assert.Equal(VideoSizePlanner.MaxBudgetScale, VideoSizePlanner.NextBudgetScale(1.0, 25_000_000, 1_000_000));
        }

        [Fact]
        public void IsGoodEnough_WhenCloseToTheSize_OrAlreadyAtTheSourceQuality()
        {
            var source = Source(60, bitrate: 2_000_000);
            var target = VideoSizePlanner.ToBytes(25);
            var plan = VideoSizePlanner.Plan(source, target);

            Assert.True(VideoSizePlanner.IsGoodEnough(source, plan, target, 22_000_000));
            Assert.True(VideoSizePlanner.IsGoodEnough(source, plan, target, 10_000_000)); // full source bitrate already
            var tight = VideoSizePlanner.Plan(source, VideoSizePlanner.ToBytes(5));
            Assert.False(VideoSizePlanner.IsGoodEnough(source, tight, VideoSizePlanner.ToBytes(5), 3_000_000));
        }

        [Theory]
        [InlineData("25", 25)]
        [InlineData(" 7.5 ", 7.5)]
        [InlineData("25 MB", 25)]
        [InlineData("10mb", 10)]
        public void TryParseMegabytes_ReadsTypedSizes(string text, double expected)
        {
            Assert.True(VideoSizePlanner.TryParseMegabytes(text, CultureInfo.InvariantCulture, out var megabytes));
            Assert.Equal(expected, megabytes);
        }

        [Fact]
        public void TryParseMegabytes_AcceptsTheUsersDecimalComma()
        {
            Assert.True(VideoSizePlanner.TryParseMegabytes("7,5", CultureInfo.GetCultureInfo("de-DE"), out var megabytes));
            Assert.Equal(7.5, megabytes);
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("1000000")]
        public void TryParseMegabytes_RejectsSizesItCannotUse(string text)
        {
            Assert.False(VideoSizePlanner.TryParseMegabytes(text, CultureInfo.InvariantCulture, out _));
        }
    }
}
