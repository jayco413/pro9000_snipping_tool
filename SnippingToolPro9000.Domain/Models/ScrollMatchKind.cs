namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// How one frame of a scrolling capture relates to the frame before it.
    /// </summary>
    public enum ScrollMatchKind
    {
        /// <summary>Nothing moved: the end of the content was reached.</summary>
        Unchanged,

        /// <summary>The content moved up by a measured number of rows.</summary>
        Scrolled,

        /// <summary>Something changed, but the two frames could not be lined up.</summary>
        NoMatch,
    }
}
