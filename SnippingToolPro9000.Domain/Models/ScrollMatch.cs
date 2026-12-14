namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// The result of lining up two frames of a scrolling capture.
    /// </summary>
    /// <param name="Kind">Whether the content moved, stayed put, or could not be matched.</param>
    /// <param name="Offset">Rows the content moved up: row <c>r</c> of the newer frame shows what row <c>r + Offset</c> of the older one did.</param>
    /// <param name="Top">First row of the scrolling band; rows above it are a fixed header.</param>
    /// <param name="Bottom">Row just past the scrolling band; rows from here down are a fixed footer.</param>
    public sealed record ScrollMatch(ScrollMatchKind Kind, int Offset, int Top, int Bottom)
    {
        public static ScrollMatch Unchanged { get; } = new(ScrollMatchKind.Unchanged, 0, 0, 0);

        public static ScrollMatch NoMatch { get; } = new(ScrollMatchKind.NoMatch, 0, 0, 0);

        /// <summary>Height of the scrolling band.</summary>
        public int BandHeight => Bottom - Top;
    }
}
