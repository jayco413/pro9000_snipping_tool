using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class CommandLineParserTests
    {
        [Fact]
        public void NoArguments_OpenNothingSpecial()
        {
            Assert.Equal(new StartupRequest(null, null, null, false), CommandLineParser.Parse(Array.Empty<string>()));
        }

        [Fact]
        public void Snip_AcceptsOptionalMode()
        {
            var request = CommandLineParser.Parse(new[] { "--snip", "window" });

            Assert.Equal(OverlayAction.Snip, request.Action);
            Assert.Equal(CaptureMode.Window, request.Mode);
        }

        [Fact]
        public void Snip_WithoutMode_LeavesFollowingArgumentsAlone()
        {
            var request = CommandLineParser.Parse(new[] { "--snip", "--background" });

            Assert.Null(request.Mode);
            Assert.True(request.Background);
        }

        [Theory]
        [InlineData("--record", OverlayAction.Record)]
        [InlineData("--TEXT", OverlayAction.TextExtractor)]
        [InlineData("--color", OverlayAction.ColorPicker)]
        public void ActionSwitches_SelectTheAction(string arg, OverlayAction expected)
        {
            Assert.Equal(expected, CommandLineParser.Parse(new[] { arg }).Action);
        }

        [Fact]
        public void BareArgument_IsAFileToOpen_AndUnknownSwitchesAreIgnored()
        {
            var request = CommandLineParser.Parse(new[] { "--verbose", @"C:\shots\a.png" });

            Assert.Equal(@"C:\shots\a.png", request.FilePath);
            Assert.Null(request.Action);
        }

        [Theory]
        [InlineData("rect", CaptureMode.Rectangle)]
        [InlineData("Full", CaptureMode.FullScreen)]
        [InlineData("freeform", CaptureMode.Freeform)]
        [InlineData("scrolling", CaptureMode.Scrolling)]
        [InlineData("Scroll", CaptureMode.Scrolling)]
        public void TryParseMode_AcceptsAliases(string text, CaptureMode expected)
        {
            Assert.True(CommandLineParser.TryParseMode(text, out var mode));
            Assert.Equal(expected, mode);
        }

        [Fact]
        public void TryParseMode_RejectsUnknownText()
        {
            Assert.False(CommandLineParser.TryParseMode("circle", out _));
        }
    }
}
