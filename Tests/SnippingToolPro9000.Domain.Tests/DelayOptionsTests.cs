using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class DelayOptionsTests
    {
        [Theory]
        [InlineData(0, "No delay")]
        [InlineData(5, "5 seconds")]
        public void Label_DescribesDelay(int seconds, string expected)
        {
            Assert.Equal(expected, DelayOptions.Label(seconds));
        }

        [Theory]
        [InlineData(-3, 0)]
        [InlineData(4, 3)]
        [InlineData(7, 5)]
        [InlineData(60, 10)]
        public void Normalize_PicksNearestOptionPreferringShorter(int seconds, int expected)
        {
            Assert.Equal(expected, DelayOptions.Normalize(seconds));
        }

        [Theory]
        [InlineData(0, 3)]
        [InlineData(5, 10)]
        [InlineData(10, 0)]
        public void Next_CyclesThroughOptions(int seconds, int expected)
        {
            Assert.Equal(expected, DelayOptions.Next(seconds));
        }
    }
}
