using System.Globalization;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class TabTitleFormatterTests
    {
        private static readonly DateTime At = new(2026, 12, 10, 14, 5, 0);

        [Theory]
        [InlineData(DocumentKind.Empty, "New tab")]
        [InlineData(DocumentKind.Picture, "Snip 14:05")]
        [InlineData(DocumentKind.Video, "Recording 14:05")]
        [InlineData(DocumentKind.Text, "Text 14:05")]
        [InlineData(DocumentKind.Color, "Color 14:05")]
        public void Title_WithoutFile_UsesKindAndTime(DocumentKind kind, string expected)
        {
            Assert.Equal(expected, TabTitleFormatter.Title(kind, null, At, culture: CultureInfo.InvariantCulture));
        }

        [Fact]
        public void Title_WithFile_UsesFileName()
        {
            Assert.Equal("Screenshot 1.png", TabTitleFormatter.Title(DocumentKind.Picture, @"C:\Pics\Screenshot 1.png", At));
        }

        [Fact]
        public void Title_ColorWithDetail_UsesDetail()
        {
            Assert.Equal("#FF0080", TabTitleFormatter.Title(DocumentKind.Color, null, At, "#FF0080"));
        }

        [Theory]
        [InlineData("Snip", "Snip - Snipping Tool Pro 9000")]
        [InlineData(null, "Snipping Tool Pro 9000")]
        [InlineData(" ", "Snipping Tool Pro 9000")]
        public void WindowTitle_AppendsAppName(string? tab, string expected)
        {
            Assert.Equal(expected, TabTitleFormatter.WindowTitle(tab));
        }
    }
}
