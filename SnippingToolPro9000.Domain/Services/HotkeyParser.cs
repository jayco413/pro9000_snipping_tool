using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Parses shortcut text from configuration ("Ctrl+Shift+Alt+S").
    /// </summary>
    public static class HotkeyParser
    {
        public static bool TryParse(string? text, out HotkeyChord? chord)
        {
            chord = null;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            bool ctrl = false, shift = false, alt = false, win = false;
            string? key = null;
            foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                switch (raw.ToLowerInvariant())
                {
                    case "ctrl":
                    case "control":
                        ctrl = true;
                        break;
                    case "shift":
                        shift = true;
                        break;
                    case "alt":
                        alt = true;
                        break;
                    case "win":
                    case "windows":
                        win = true;
                        break;
                    default:
                        if (key != null)
                        {
                            return false;
                        }

                        key = raw.Length == 1 ? raw.ToUpperInvariant() : raw;
                        break;
                }
            }

            // A bare key would steal ordinary typing system-wide, so at least one modifier is required.
            if (key == null || !(ctrl || shift || alt || win))
            {
                return false;
            }

            chord = new HotkeyChord(ctrl, shift, alt, win, key);
            return true;
        }
    }
}
