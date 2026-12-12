namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// Word, character and line counts for the text in a text tab.
    /// </summary>
    public sealed record TextStatistics(int Words, int Characters, int Lines)
    {
        public static TextStatistics Of(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return new TextStatistics(0, 0, 0);
            }

            var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
            var lines = text.Split('\n').Length;
            return new TextStatistics(words, text.Replace("\r", string.Empty, StringComparison.Ordinal).Length, lines);
        }

        public override string ToString() =>
            $"{Words} {(Words == 1 ? "word" : "words")}, {Characters} {(Characters == 1 ? "character" : "characters")}, {Lines} {(Lines == 1 ? "line" : "lines")}";
    }
}
