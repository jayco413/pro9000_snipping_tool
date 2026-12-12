namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// One saved editor window: where it was, which tab was active and its tabs in order.
    /// </summary>
    public sealed class SessionWindow
    {
        /// <summary>Size used when a saved size is unusable; matches the editor window's default size.</summary>
        public const double DefaultWidth = 1000;

        public const double DefaultHeight = 680;

        /// <summary>Restore bounds in device-independent pixels.</summary>
        public double Left { get; set; }

        public double Top { get; set; }

        public double Width { get; set; }

        public double Height { get; set; }

        public bool Maximized { get; set; }

        public int ActiveIndex { get; set; }

        public List<SessionTab> Tabs { get; set; } = new();
    }
}
