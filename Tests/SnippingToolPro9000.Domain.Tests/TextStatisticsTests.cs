using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Tests
{
    public class TextStatisticsTests
    {
        [Fact]
        public void Of_CountsWordsCharactersAndLines()
        {
            var stats = TextStatistics.Of("Hello world\r\nsecond  line");
            Assert.Equal(new TextStatistics(4, 24, 2), stats);
            Assert.Equal("4 words, 24 characters, 2 lines", stats.ToString());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Of_Empty_IsZero(string? text)
        {
            Assert.Equal(new TextStatistics(0, 0, 0), TextStatistics.Of(text));
        }

        [Fact]
        public void ToString_UsesSingulars()
        {
            Assert.Equal("1 word, 1 character, 1 line", TextStatistics.Of("a").ToString());
        }
    }
}
