using System.Windows.Media;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Editor
{
    /// <summary>
    /// Converts stored #AARRGGBB strings to frozen WPF brushes and colors.
    /// </summary>
    public static class BrushFactory
    {
        public static Color ToColor(string? hex, Color fallback)
        {
            return ColorFormatter.TryParseHex(hex, out var a, out var r, out var g, out var b) ? Color.FromArgb(a, r, g, b) : fallback;
        }

        public static SolidColorBrush ToBrush(string? hex)
        {
            var brush = new SolidColorBrush(ToColor(hex, Colors.Transparent));
            brush.Freeze();
            return brush;
        }

        public static string ToHex(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    }
}
