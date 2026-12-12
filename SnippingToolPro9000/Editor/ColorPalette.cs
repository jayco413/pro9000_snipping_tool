namespace SnippingToolPro9000.Editor
{
    /// <summary>
    /// Swatches offered by the pen, highlighter, shape and border color pickers.
    /// </summary>
    public static class ColorPalette
    {
        public static IReadOnlyList<string> Pen { get; } = new[]
        {
            "#FF000000", "#FFFFFFFF", "#FFE81123", "#FFFF8C00", "#FFFFD700", "#FF16C60C", "#FF0078D4", "#FF886CE4", "#FFE3008C", "#FF7A7574",
        };

        public static IReadOnlyList<string> Highlighter { get; } = new[]
        {
            "#FFFFFF00", "#FF00FF00", "#FF00FFFF", "#FFFF00FF", "#FFFF8C00", "#FFFF0000",
        };

        public static IReadOnlyList<string> Fill { get; } = new[]
        {
            "#00000000", "#FF000000", "#FFFFFFFF", "#FFE81123", "#FFFFD700", "#FF16C60C", "#FF0078D4", "#FF886CE4",
        };

        public static IReadOnlyList<string> Emoji { get; } = new[]
        {
            "😀", "😂", "😍", "😎", "🤔", "😮", "😢", "😡", "👍", "👎", "👏", "🙏", "💪", "👀", "❤️", "🔥",
            "⭐", "✅", "❌", "⚠️", "❓", "❗", "💡", "📌", "🎉", "🚀", "💯", "👉", "👈", "👆", "👇", "🐛",
        };
    }
}
