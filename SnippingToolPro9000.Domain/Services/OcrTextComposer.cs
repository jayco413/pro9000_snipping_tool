using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Turns OCR words back into clipboard text for "Copy all text" and drag-selected ranges.
    /// </summary>
    public static class OcrTextComposer
    {
        private const string LineBreak = "\r\n";

        /// <summary>
        /// Joins every word: spaces within a line, CRLF between lines (or spaces when <paramref name="removeLineBreaks"/> is set).
        /// </summary>
        public static string ComposeAll(IReadOnlyList<OcrWord> words, bool removeLineBreaks = false) =>
            Compose(words, removeLineBreaks);

        /// <summary>
        /// Joins the words between two indices (inclusive, either order) in reading order.
        /// </summary>
        public static string ComposeRange(IReadOnlyList<OcrWord> words, int fromIndex, int toIndex, bool removeLineBreaks = false)
        {
            ArgumentNullException.ThrowIfNull(words);
            if (words.Count == 0)
            {
                return string.Empty;
            }

            var start = Math.Clamp(Math.Min(fromIndex, toIndex), 0, words.Count - 1);
            var end = Math.Clamp(Math.Max(fromIndex, toIndex), 0, words.Count - 1);
            return Compose(words.Skip(start).Take(end - start + 1).ToList(), removeLineBreaks);
        }

        private static string Compose(IReadOnlyList<OcrWord> words, bool removeLineBreaks)
        {
            ArgumentNullException.ThrowIfNull(words);
            var lines = words
                .GroupBy(w => w.LineIndex)
                .OrderBy(g => g.Key)
                .Select(g => string.Join(' ', g.Select(w => w.Text)));
            return string.Join(removeLineBreaks ? " " : LineBreak, lines);
        }
    }
}
