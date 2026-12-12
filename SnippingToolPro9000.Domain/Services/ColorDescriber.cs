using System.Globalization;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Every notation a color tab shows for a picked color: web, design, print and code formats, plus contrast.
    /// </summary>
    public static class ColorDescriber
    {
        public static IReadOnlyList<ColorNotation> Describe(byte r, byte g, byte b)
        {
            var exact = NamedColors.ExactName(r, g, b);
            var (h, s, l) = ColorFormatter.RgbToHsl(r, g, b);
            var (hv, sv, v) = RgbToHsv(r, g, b);
            var (c, m, y, k) = RgbToCmyk(r, g, b);
            var luminance = ContrastCalculator.RelativeLuminance(r, g, b);
            var onWhite = ContrastCalculator.Ratio(luminance, 1);
            var onBlack = ContrastCalculator.Ratio(luminance, 0);
            var rgb = (r << 16) | (g << 8) | b;
            return new List<ColorNotation>
            {
                new("HEX", ColorFormatter.ToHex(r, g, b)),
                new("HTML name", exact ?? $"None (nearest: {NamedColors.Nearest(r, g, b)})"),
                new("RGB", $"rgb({r}, {g}, {b})"),
                new("RGB %", Invariant($"rgb({Pct(r / 255d)}, {Pct(g / 255d)}, {Pct(b / 255d)})")),
                new("HSL", ColorFormatter.ToHsl(r, g, b)),
                new("HSV / HSB", Invariant($"hsv({Math.Round(hv)}, {Math.Round(sv * 100)}%, {Math.Round(v * 100)}%)")),
                new("CMYK", Invariant($"cmyk({Math.Round(c * 100)}%, {Math.Round(m * 100)}%, {Math.Round(y * 100)}%, {Math.Round(k * 100)}%)")),
                new("Decimal", rgb.ToString(CultureInfo.InvariantCulture)),
                new("Float (0-1)", Invariant($"{r / 255d:0.###}, {g / 255d:0.###}, {b / 255d:0.###}")),
                new("C# / WPF", $"Color.FromRgb({r}, {g}, {b})"),
                new("Win32 COLORREF", $"0x00{b:X2}{g:X2}{r:X2}"),
                new("Contrast on white", Invariant($"{onWhite:0.00}:1 ({ContrastCalculator.Rating(onWhite)})")),
                new("Contrast on black", Invariant($"{onBlack:0.00}:1 ({ContrastCalculator.Rating(onBlack)})")),
            };
        }

        /// <summary>
        /// Lighter and darker variants for a palette strip: the color mixed with white at 75%, 50% and 25%, the color
        /// itself, then mixed with black at 25%, 50% and 75%. Each is #RRGGBB.
        /// </summary>
        public static IReadOnlyList<string> TintsAndShades(byte r, byte g, byte b)
        {
            var result = new List<string>();
            foreach (var white in new[] { 0.75, 0.5, 0.25 })
            {
                result.Add(ColorFormatter.ToHex(Mix(r, 255, white), Mix(g, 255, white), Mix(b, 255, white)));
            }

            result.Add(ColorFormatter.ToHex(r, g, b));
            foreach (var black in new[] { 0.25, 0.5, 0.75 })
            {
                result.Add(ColorFormatter.ToHex(Mix(r, 0, black), Mix(g, 0, black), Mix(b, 0, black)));
            }

            return result;
        }

        /// <summary>The complementary color (hue turned 180 degrees, same lightness) as #RRGGBB.</summary>
        public static string Complement(byte r, byte g, byte b)
        {
            var sum = Math.Max(r, Math.Max(g, b)) + Math.Min(r, Math.Min(g, b));
            return ColorFormatter.ToHex((byte)(sum - r), (byte)(sum - g), (byte)(sum - b));
        }

        /// <summary>Hue in degrees, saturation and value from 0 to 1.</summary>
        public static (double Hue, double Saturation, double Value) RgbToHsv(byte r, byte g, byte b)
        {
            var max = Math.Max(r, Math.Max(g, b)) / 255d;
            var min = Math.Min(r, Math.Min(g, b)) / 255d;
            var (hue, _, _) = ColorFormatter.RgbToHsl(r, g, b);
            var saturation = max == 0 ? 0 : (max - min) / max;
            return (hue, saturation, max);
        }

        /// <summary>Naive (profile-free) CMYK, each channel from 0 to 1.</summary>
        public static (double C, double M, double Y, double K) RgbToCmyk(byte r, byte g, byte b)
        {
            var max = Math.Max(r, Math.Max(g, b)) / 255d;
            var k = 1 - max;
            if (max == 0)
            {
                return (0, 0, 0, 1);
            }

            return ((max - (r / 255d)) / max, (max - (g / 255d)) / max, (max - (b / 255d)) / max, k);
        }

        private static byte Mix(byte channel, byte target, double amount) =>
            (byte)Math.Round(channel + ((target - channel) * amount));

        private static string Pct(double fraction) => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(fraction * 100, 1)}%");

        private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
    }
}
