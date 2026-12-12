using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Tests
{
    public class TrimRangeTests
    {
        [Fact]
        public void Full_CoversTheWholeDuration()
        {
            var range = TrimRange.Full(TimeSpan.FromSeconds(12));

            Assert.True(range.IsFull);
            Assert.Equal(TimeSpan.FromSeconds(12), range.Length);
        }

        [Fact]
        public void PartialRange_ReportsLengthAndIsNotFull()
        {
            var range = new TrimRange(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10));

            Assert.False(range.IsFull);
            Assert.Equal(TimeSpan.FromSeconds(3), range.Length);
        }

        [Theory]
        [InlineData(-1, 5, 10)]
        [InlineData(5, 5, 10)]
        [InlineData(6, 5, 10)]
        [InlineData(0, 11, 10)]
        [InlineData(0, 0, 0)]
        public void InvalidRanges_Throw(int start, int end, int duration)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TrimRange(TimeSpan.FromSeconds(start), TimeSpan.FromSeconds(end), TimeSpan.FromSeconds(duration)));
        }
    }
}
