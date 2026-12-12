using System.Globalization;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Formats and parses colors for the color picker and the border setting.
    /// </summary>
    public static class ColorFormatter
    {
        public static string Format(byte r, byte g, byte b, ColorFormat format) => format switch
        {
            ColorFormat.Hex => ToHex(r, g, b),
            ColorFormat.Rgb => $"rgb({r}, {g}, {b})",
            ColorFormat.Hsl => ToHsl(r, g, b),
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };

        public static string ToHex(byte r, byte g, byte b) => $"#{r:X2}{g:X2}{b:X2}";

        /// <summary>
        /// CSS-style HSL with whole-number hue, saturation and lightness.
        /// </summary>
        public static string ToHsl(byte r, byte g, byte b)
        {
            var (h, s, l) = RgbToHsl(r, g, b);
            return string.Create(CultureInfo.InvariantCulture, $"hsl({Math.Round(h)}, {Math.Round(s * 100)}%, {Math.Round(l * 100)}%)");
        }

        public static (double Hue, double Saturation, double Lightness) RgbToHsl(byte r, byte g, byte b)
        {
            var rf = r / 255d;
            var gf = g / 255d;
            var bf = b / 255d;
            var max = Math.Max(rf, Math.Max(gf, bf));
            var min = Math.Min(rf, Math.Min(gf, bf));
            var l = (max + min) / 2;
            var delta = max - min;
            if (delta == 0)
            {
                return (0, 0, l);
            }

            var s = l > 0.5 ? delta / (2 - max - min) : delta / (max + min);
            double h;
            if (max == rf)
            {
                h = ((gf - bf) / delta) + (gf < bf ? 6 : 0);
            }
            else if (max == gf)
            {
                h = ((bf - rf) / delta) + 2;
            }
            else
            {
                h = ((rf - gf) / delta) + 4;
            }

            return (h * 60 % 360, s, l);
        }

        /// <summary>
        /// Parses #RGB, #RRGGBB or #AARRGGBB. Returns false for anything else.
        /// </summary>
        public static bool TryParseHex(string? text, out byte a, out byte r, out byte g, out byte b)
        {
            a = 255;
            r = g = b = 0;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var hex = text.Trim().TrimStart('#');
            if (hex.Length == 3)
            {
                hex = string.Concat(hex.Select(c => new string(c, 2)));
            }

            if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            {
                return false;
            }

            switch (hex.Length)
            {
                case 6:
                    break;
                case 8:
                    a = (byte)(value >> 24);
                    break;
                default:
                    return false;
            }

            r = (byte)(value >> 16);
            g = (byte)(value >> 8);
            b = (byte)value;
            return true;
        }
    }
}
