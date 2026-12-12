namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// Global shortcut text for each capture entry point.
    /// </summary>
    public sealed class HotkeyConfiguration
    {
        public string Snip { get; set; } = "Ctrl+Shift+Alt+S";

        public string Record { get; set; } = "Ctrl+Shift+Alt+R";

        public string TextExtractor { get; set; } = "Ctrl+Shift+Alt+T";

        public string ColorPicker { get; set; } = "Ctrl+Shift+Alt+C";
    }
}
