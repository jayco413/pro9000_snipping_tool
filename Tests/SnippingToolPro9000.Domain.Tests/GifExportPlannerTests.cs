using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class GifExportPlannerTests
    {
        [Fact]
        public void LowQuality_SamplesEightFramesPerSecondFromTheTrimStart()
        {
            var range = new TrimRange(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(10));

            var plan = GifExportPlanner.Plan(range, GifQuality.Low);

            Assert.Equal(24, plan.FrameTimes.Count);
            Assert.Equal(TimeSpan.FromSeconds(1), plan.FrameTimes[0]);
            Assert.Equal(TimeSpan.FromSeconds(1.125), plan.FrameTimes[1]);
            Assert.Equal(12, plan.DelayCentiseconds);
            Assert.Equal(640, plan.MaxWidth);
            Assert.False(plan.WasTruncated);
        }

        [Fact]
        public void HighQuality_UsesHigherFrameRateAndWidth()
        {
            var plan = GifExportPlanner.Plan(TrimRange.Full(TimeSpan.FromSeconds(2)), GifQuality.High);

            Assert.Equal(7, plan.DelayCentiseconds);
            Assert.Equal(1280, plan.MaxWidth);
            Assert.InRange(plan.FrameTimes.Count, 30, 31);
        }

        [Fact]
        public void LongRecordings_AreCutToThirtySeconds()
        {
            var plan = GifExportPlanner.Plan(TrimRange.Full(TimeSpan.FromMinutes(2)), GifQuality.Low);

            Assert.True(plan.WasTruncated);
            Assert.Equal(240, plan.FrameTimes.Count);
            Assert.True(plan.FrameTimes[^1] < GifExportPlanner.MaxLength);
        }
    }
}
