namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// WCAG 2.x relative luminance and contrast ratios, used to tell whether a picked color works as text on white
    /// or black.
    /// </summary>
    public static class ContrastCalculator
    {
        public static double RelativeLuminance(byte r, byte g, byte b) =>
            (0.2126 * Linear(r)) + (0.7152 * Linear(g)) + (0.0722 * Linear(b));

        /// <summary>Contrast ratio between two luminances, from 1 (none) to 21 (black on white).</summary>
        public static double Ratio(double luminanceA, double luminanceB)
        {
            var lighter = Math.Max(luminanceA, luminanceB);
            var darker = Math.Min(luminanceA, luminanceB);
            return (lighter + 0.05) / (darker + 0.05);
        }

        /// <summary>WCAG rating for normal-size text: AAA at 7:1, AA at 4.5:1, otherwise "Fails".</summary>
        public static string Rating(double ratio) => ratio >= 7 ? "AAA" : ratio >= 4.5 ? "AA" : "Fails";

        private static double Linear(byte channel)
        {
            var c = channel / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }
}
