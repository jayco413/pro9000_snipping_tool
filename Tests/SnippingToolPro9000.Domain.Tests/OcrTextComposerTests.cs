using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class OcrTextComposerTests
    {
        private static readonly OcrWord[] Words =
        {
            new("Hello", new PixelRect(0, 0, 10, 10), 0),
            new("world", new PixelRect(12, 0, 10, 10), 0),
            new("second", new PixelRect(0, 12, 10, 10), 1),
            new("line", new PixelRect(12, 12, 10, 10), 1),
        };

        [Fact]
        public void ComposeAll_JoinsWordsWithSpacesAndLinesWithCrLf()
        {
            Assert.Equal("Hello world\r\nsecond line", OcrTextComposer.ComposeAll(Words));
        }

        [Fact]
        public void ComposeAll_CanRemoveLineBreaks()
        {
            Assert.Equal("Hello world second line", OcrTextComposer.ComposeAll(Words, removeLineBreaks: true));
        }

        [Fact]
        public void ComposeRange_IsInclusiveAndOrderIndependent()
        {
            Assert.Equal("world\r\nsecond", OcrTextComposer.ComposeRange(Words, 2, 1));
        }

        [Fact]
        public void ComposeRange_ClampsOutOfRangeIndexes_AndHandlesNoWords()
        {
            Assert.Equal("line", OcrTextComposer.ComposeRange(Words, 3, 99));
            Assert.Equal(string.Empty, OcrTextComposer.ComposeRange(Array.Empty<OcrWord>(), 0, 1));
        }
    }
}
