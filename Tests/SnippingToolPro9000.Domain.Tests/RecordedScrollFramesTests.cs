using System.IO.Compression;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    /// <summary>
    /// Frame pairs recorded from real scrolling captures (with SNIPPINGTOOLPRO9000_SCROLL_TRACE) where the offset finder
    /// once went wrong. Each file is gzip-compressed: width and height (little-endian int32), then BGRA pixels.
    /// </summary>
    public class RecordedScrollFramesTests
    {
        [Fact]
        public void Notepad_TenLinesAtOnce_LinesUpAtTheRealOffset()
        {
            // Lines 38-69, then 48-79 (Notepad sped up the wheel). Only the tens digit differs in place, so the frames
            // are compared on that narrow column, a third of whose rows are blank gaps between lines. Counting those
            // blank rows as a fixed header and footer once made a 34-row band at offset 18 win.
            var match = ScrollOffsetFinder.Find(Load("notepad-ten-lines-a"), Load("notepad-ten-lines-b"));

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.Equal(180, match.Offset);
        }

        [Fact]
        public void Notepad_AtTheEnd_OnlyTheScrollbarChanged_IsUnchanged()
        {
            // A 187-pixel Notepad area at the end of its text: the wheel moved nothing, but the thin scrollbar animated.
            // Compared on that 3-pixel strip alone, a 47-row band at offset 31 once "matched" and repeated two lines.
            var match = ScrollOffsetFinder.Find(Load("notepad-end-scrollbar-only-a"), Load("notepad-end-scrollbar-only-b"));

            Assert.Equal(ScrollMatchKind.Unchanged, match.Kind);
        }

        [Fact]
        public void Chrome_FixedHeaderAndFooter_StayFixed()
        {
            // A test page in Chrome: the browser's toolbar and the page's header above, a dark footer bar below, and a
            // tab strip that redrew one row between the captures.
            var match = ScrollOffsetFinder.Find(Load("chrome-fixed-header-footer-a"), Load("chrome-fixed-header-footer-b"));

            Assert.Equal(ScrollMatchKind.Scrolled, match.Kind);
            Assert.Equal(200, match.Offset);
            Assert.InRange(match.Top, 140, 145);
            Assert.InRange(match.Bottom, 650, 653);
        }

        private static PixelFrame Load(string name)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "TestData", "ScrollFrames", name + ".bgra.gz");
            using var input = new GZipStream(File.OpenRead(path), CompressionMode.Decompress);
            using var buffer = new MemoryStream();
            input.CopyTo(buffer);
            var bytes = buffer.ToArray();
            var width = BitConverter.ToInt32(bytes, 0);
            var height = BitConverter.ToInt32(bytes, 4);
            return new PixelFrame(width, height, bytes[8..]);
        }
    }
}
