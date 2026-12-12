namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// A parsed global shortcut such as Ctrl+Shift+Alt+S. <see cref="Key"/> is the key name (for example "S", "F9").
    /// </summary>
    public sealed record HotkeyChord(bool Control, bool Shift, bool Alt, bool Win, string Key)
    {
        public override string ToString()
        {
            var parts = new List<string>();
            if (Control)
            {
                parts.Add("Ctrl");
            }

            if (Shift)
            {
                parts.Add("Shift");
            }

            if (Alt)
            {
                parts.Add("Alt");
            }

            if (Win)
            {
                parts.Add("Win");
            }

            parts.Add(Key);
            return string.Join('+', parts);
        }
    }
}
