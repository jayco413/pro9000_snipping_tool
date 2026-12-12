using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class NamedColorsTests
    {
        [Fact]
        public void Table_HasAllCssNamedColors()
        {
            Assert.Equal(148, NamedColors.Count);
        }

        [Theory]
        [InlineData(0x66, 0x33, 0x99, "rebeccapurple")]
        [InlineData(0x80, 0x80, 0x80, "gray")]
        [InlineData(0x00, 0xFF, 0xFF, "aqua")]
        [InlineData(0xFF, 0xFF, 0xFF, "white")]
        public void ExactName_FindsNamedColors(byte r, byte g, byte b, string expected)
        {
            Assert.Equal(expected, NamedColors.ExactName(r, g, b));
        }

        [Fact]
        public void ExactName_UnnamedColor_IsNull()
        {
            Assert.Null(NamedColors.ExactName(1, 2, 3));
        }

        [Theory]
        [InlineData(1, 2, 3, "black")]
        [InlineData(254, 254, 254, "white")]
        [InlineData(0, 0, 250, "blue")]
        public void Nearest_FindsClosest(byte r, byte g, byte b, string expected)
        {
            Assert.Equal(expected, NamedColors.Nearest(r, g, b));
        }

        [Fact]
        public void Distance_IsZeroForSameColor()
        {
            Assert.Equal(0, NamedColors.Distance(10, 20, 30, 10, 20, 30));
            Assert.True(NamedColors.Distance(0, 0, 0, 255, 255, 255) > 0);
        }
    }
}
