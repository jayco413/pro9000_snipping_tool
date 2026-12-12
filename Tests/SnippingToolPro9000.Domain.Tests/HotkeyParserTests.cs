using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class HotkeyParserTests
    {
        [Fact]
        public void TryParse_ReadsModifiersAndKey()
        {
            Assert.True(HotkeyParser.TryParse("Ctrl+Shift+Alt+s", out var chord));
            Assert.Equal(new HotkeyChord(true, true, true, false, "S"), chord);
        }

        [Fact]
        public void TryParse_AcceptsSpacesAndNamedKeys()
        {
            Assert.True(HotkeyParser.TryParse(" win + F12 ", out var chord));
            Assert.Equal(new HotkeyChord(false, false, false, true, "F12"), chord);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("S")]
        [InlineData("Ctrl+Shift")]
        [InlineData("Ctrl+A+B")]
        public void TryParse_RejectsMissingModifierOrKey(string? text)
        {
            Assert.False(HotkeyParser.TryParse(text, out var chord));
            Assert.Null(chord);
        }
    }
}
