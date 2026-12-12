namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// The snip delay choices offered in the capture toolbar (none, 3, 5 and 10 seconds).
    /// </summary>
    public static class DelayOptions
    {
        public static IReadOnlyList<int> Seconds { get; } = new[] { 0, 3, 5, 10 };

        public static string Label(int seconds) => seconds <= 0 ? "No delay" : $"{seconds} seconds";

        /// <summary>
        /// Maps any stored value to the nearest offered option.
        /// </summary>
        public static int Normalize(int seconds) => Seconds.OrderBy(s => Math.Abs(s - seconds)).ThenBy(s => s).First();

        /// <summary>
        /// The next option after <paramref name="seconds"/>, wrapping round; used by the Alt+D shortcut.
        /// </summary>
        public static int Next(int seconds)
        {
            var index = Seconds.ToList().IndexOf(Normalize(seconds));
            return Seconds[(index + 1) % Seconds.Count];
        }
    }
}
