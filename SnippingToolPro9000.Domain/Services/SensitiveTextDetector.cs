using System.Text;
using System.Text.RegularExpressions;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Finds email addresses and phone numbers in OCR output for Quick Redact.
    /// Matching runs per line on the space-joined text so numbers OCR splits into several words are still found.
    /// </summary>
    public static partial class SensitiveTextDetector
    {
        public static IReadOnlyList<SensitiveTextMatch> Detect(IReadOnlyList<OcrWord> words)
        {
            ArgumentNullException.ThrowIfNull(words);
            var results = new List<SensitiveTextMatch>();
            foreach (var line in words.GroupBy(w => w.LineIndex).OrderBy(g => g.Key))
            {
                var lineWords = line.ToList();
                var (text, spans) = JoinLine(lineWords);
                var taken = new bool[lineWords.Count];
                AddMatches(results, EmailRegex(), SensitiveTextKind.Email, text, spans, lineWords, taken);
                AddMatches(results, PhoneRegex(), SensitiveTextKind.PhoneNumber, text, spans, lineWords, taken);
            }

            return results;
        }

        private static (string Text, (int Start, int End)[] Spans) JoinLine(List<OcrWord> lineWords)
        {
            var sb = new StringBuilder();
            var spans = new (int, int)[lineWords.Count];
            for (var i = 0; i < lineWords.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(' ');
                }

                spans[i] = (sb.Length, sb.Length + lineWords[i].Text.Length);
                sb.Append(lineWords[i].Text);
            }

            return (sb.ToString(), spans);
        }

        private static void AddMatches(
            List<SensitiveTextMatch> results,
            Regex regex,
            SensitiveTextKind kind,
            string text,
            (int Start, int End)[] spans,
            List<OcrWord> lineWords,
            bool[] taken)
        {
            foreach (Match m in regex.Matches(text))
            {
                var matched = new List<OcrWord>();
                for (var i = 0; i < spans.Length; i++)
                {
                    // Words already claimed by an earlier category (an email containing digits) are not redacted twice.
                    if (!taken[i] && spans[i].Start < m.Index + m.Length && spans[i].End > m.Index)
                    {
                        matched.Add(lineWords[i]);
                        taken[i] = true;
                    }
                }

                if (matched.Count > 0)
                {
                    var bounds = matched.Select(w => w.Bounds).Aggregate(Union);
                    results.Add(new SensitiveTextMatch(kind, m.Value, matched, bounds));
                }
            }
        }

        private static PixelRect Union(PixelRect a, PixelRect b)
        {
            var left = Math.Min(a.X, b.X);
            var top = Math.Min(a.Y, b.Y);
            return new PixelRect(left, top, Math.Max(a.Right, b.Right) - left, Math.Max(a.Bottom, b.Bottom) - top);
        }

        [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
        private static partial Regex EmailRegex();

        // North American formats ((555) 123-4567, 555.123.4567, +1 555 123 4567) and generic international
        // numbers that start with + and contain 8-15 digits.
        [GeneratedRegex(@"(?<![\w+])(?:(?:\+?1[\s.\-]?)?(?:\(\d{3}\)|\d{3})[\s.\-]?\d{3}[\s.\-]?\d{4}|\+\d{1,3}(?:[\s.\-]?\d{2,4}){2,5})(?!\w)", RegexOptions.CultureInvariant)]
        private static partial Regex PhoneRegex();
    }
}
