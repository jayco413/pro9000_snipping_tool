using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Picks which window to capture for a scrolling snip from the windows stacked under the click.
    /// </summary>
    /// <remarks>
    /// The scrolling content is usually a child window (a browser's page, an editor's text area), so capturing it rather
    /// than the whole top-level window leaves out toolbars and side panels. Children too small to be a scroll area
    /// (buttons, icons) are skipped.
    /// </remarks>
    public static class ScrollTargetSelector
    {
        public const int MinSize = 100;

        /// <summary>
        /// Returns the innermost window at least <see cref="MinSize"/> pixels each way.
        /// </summary>
        /// <param name="chain">The top-level window first, then each child under the click, innermost last.</param>
        public static WindowInfo Select(IReadOnlyList<WindowInfo> chain)
        {
            ArgumentNullException.ThrowIfNull(chain);
            if (chain.Count == 0)
            {
                throw new ArgumentException("The chain must hold at least the top-level window.", nameof(chain));
            }

            return chain.Skip(1).LastOrDefault(w => w.Bounds.Width >= MinSize && w.Bounds.Height >= MinSize) ?? chain[0];
        }
    }
}
