using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ColorDescriberTests
    {
        private static string Value(byte r, byte g, byte b, string label) =>
            ColorDescriber.Describe(r, g, b).Single(n => n.Label == label).Value;

        [Fact]
        public void Describe_ListsEveryNotation()
        {
            var labels = ColorDescriber.Describe(255, 0, 128).Select(n => n.Label).ToList();
            Assert.Equal(
                new[] { "HEX", "HTML name", "RGB", "RGB %", "HSL", "HSV / HSB", "CMYK", "Decimal", "Float (0-1)", "C# / WPF", "Win32 COLORREF", "Contrast on white", "Contrast on black" },
                labels);
        }

        [Fact]
        public void Describe_PureRed()
        {
            Assert.Equal("#FF0000", Value(255, 0, 0, "HEX"));
            Assert.Equal("red", Value(255, 0, 0, "HTML name"));
            Assert.Equal("rgb(255, 0, 0)", Value(255, 0, 0, "RGB"));
            Assert.Equal("rgb(100%, 0%, 0%)", Value(255, 0, 0, "RGB %"));
            Assert.Equal("hsv(0, 100%, 100%)", Value(255, 0, 0, "HSV / HSB"));
            Assert.Equal("cmyk(0%, 100%, 100%, 0%)", Value(255, 0, 0, "CMYK"));
            Assert.Equal("16711680", Value(255, 0, 0, "Decimal"));
            Assert.Equal("1, 0, 0", Value(255, 0, 0, "Float (0-1)"));
            Assert.Equal("Color.FromRgb(255, 0, 0)", Value(255, 0, 0, "C# / WPF"));
            Assert.Equal("0x000000FF", Value(255, 0, 0, "Win32 COLORREF"));
        }

        [Fact]
        public void Describe_UnnamedColor_GivesNearestName()
        {
            Assert.Equal("None (nearest: red)", Value(250, 2, 3, "HTML name"));
        }

        [Fact]
        public void Describe_Black_HasFullKAndMaxContrastOnWhite()
        {
            Assert.Equal("cmyk(0%, 0%, 0%, 100%)", Value(0, 0, 0, "CMYK"));
            Assert.Equal("21.00:1 (AAA)", Value(0, 0, 0, "Contrast on white"));
            Assert.Equal("1.00:1 (Fails)", Value(0, 0, 0, "Contrast on black"));
        }

        [Fact]
        public void RgbToHsv_Gray_HasNoSaturation()
        {
            var (_, s, v) = ColorDescriber.RgbToHsv(128, 128, 128);
            Assert.Equal(0, s);
            Assert.Equal(128 / 255d, v, 6);
        }

        [Fact]
        public void TintsAndShades_RunFromLightToDarkAroundTheColor()
        {
            var list = ColorDescriber.TintsAndShades(200, 100, 0);
            Assert.Equal(7, list.Count);
            Assert.Equal("#F1D8BF", list[0]);
            Assert.Equal("#C86400", list[3]);
            Assert.Equal("#321900", list[6]);
        }

        [Theory]
        [InlineData(255, 0, 0, "#00FFFF")]
        [InlineData(128, 128, 128, "#808080")]
        [InlineData(200, 100, 0, "#0064C8")]
        public void Complement_RotatesHue(byte r, byte g, byte b, string expected)
        {
            Assert.Equal(expected, ColorDescriber.Complement(r, g, b));
        }
    }
}
