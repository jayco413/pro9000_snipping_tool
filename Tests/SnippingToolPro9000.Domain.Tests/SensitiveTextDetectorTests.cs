using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class SensitiveTextDetectorTests
    {
        private static OcrWord[] Line(int lineIndex, params string[] texts) =>
            texts.Select((t, i) => new OcrWord(t, new PixelRect(i * 100, lineIndex * 20, 90, 18), lineIndex)).ToArray();

        [Fact]
        public void Detect_FindsEmailAndPhoneSpanningSeveralWords()
        {
            var words = Line(0, "Mail", "john.doe@example.com", "or", "call", "(555)", "123-4567");

            var matches = SensitiveTextDetector.Detect(words);

            var email = Assert.Single(matches, m => m.Kind == SensitiveTextKind.Email);
            Assert.Equal("john.doe@example.com", email.Text);
            var phone = Assert.Single(matches, m => m.Kind == SensitiveTextKind.PhoneNumber);
            Assert.Equal(new[] { "(555)", "123-4567" }, phone.Words.Select(w => w.Text));
            Assert.Equal(new PixelRect(400, 0, 190, 18), phone.Bounds);
        }

        [Fact]
        public void Detect_FindsInternationalNumbers()
        {
            var matches = SensitiveTextDetector.Detect(Line(0, "Tel", "+44", "20", "7946", "0958"));

            Assert.Equal(SensitiveTextKind.PhoneNumber, Assert.Single(matches).Kind);
        }

        [Fact]
        public void Detect_DoesNotMatchAcrossLines_OrPlainText()
        {
            var words = Line(0, "call", "555").Concat(Line(1, "123", "4567")).Concat(Line(2, "nothing", "here")).ToArray();

            Assert.Empty(SensitiveTextDetector.Detect(words));
        }
    }
}
