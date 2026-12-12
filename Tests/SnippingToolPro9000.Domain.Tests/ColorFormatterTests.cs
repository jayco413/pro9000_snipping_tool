using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ColorFormatterTests
    {
        [Theory]
        [InlineData(ColorFormat.Hex, "#FF0080")]
        [InlineData(ColorFormat.Rgb, "rgb(255, 0, 128)")]
        public void Format_WritesRequestedNotation(ColorFormat format, string expected)
        {
            Assert.Equal(expected, ColorFormatter.Format(255, 0, 128, format));
        }

        [Theory]
        [InlineData(255, 0, 0, "hsl(0, 100%, 50%)")]
        [InlineData(0, 128, 0, "hsl(120, 100%, 25%)")]
        [InlineData(128, 128, 128, "hsl(0, 0%, 50%)")]
        public void ToHsl_ConvertsKnownColors(byte r, byte g, byte b, string expected)
        {
            Assert.Equal(expected, ColorFormatter.ToHsl(r, g, b));
        }

        [Theory]
        [InlineData("#FF8000", 255, 255, 128, 0)]
        [InlineData("80FF8000", 128, 255, 128, 0)]
        [InlineData("#f80", 255, 255, 136, 0)]
        public void TryParseHex_AcceptsShortLongAndAlphaForms(string text, byte a, byte r, byte g, byte b)
        {
            Assert.True(ColorFormatter.TryParseHex(text, out var pa, out var pr, out var pg, out var pb));
            Assert.Equal((a, r, g, b), (pa, pr, pg, pb));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("#12345")]
        [InlineData("#GGHHII")]
        public void TryParseHex_RejectsInvalidText(string? text)
        {
            Assert.False(ColorFormatter.TryParseHex(text, out _, out _, out _, out _));
        }
    }
}
