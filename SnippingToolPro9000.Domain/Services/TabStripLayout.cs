namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Tab sizing for the title-bar tab strip: tabs share the space evenly between a minimum and maximum width, and
    /// once they reach the minimum the strip scrolls.
    /// </summary>
    public static class TabStripLayout
    {
        /// <summary>Width of each tab and whether the tabs no longer fit (scroll buttons needed).</summary>
        public static (double TabWidth, bool Overflows) Fit(double available, int count, double minWidth, double maxWidth)
        {
            if (count <= 0 || available <= 0)
            {
                return (maxWidth, false);
            }

            var share = Math.Floor(available / count);
            if (share >= maxWidth)
            {
                return (maxWidth, false);
            }

            return share >= minWidth ? (share, false) : (minWidth, true);
        }

        /// <summary>The tab slot under <paramref name="x"/> (strip coordinates, including scroll offset).</summary>
        public static int IndexAt(double x, double tabWidth, int count)
        {
            if (count <= 0 || tabWidth <= 0)
            {
                return 0;
            }

            return Math.Clamp((int)Math.Floor(x / tabWidth), 0, count - 1);
        }

        /// <summary>
        /// Where a tab dropped at <paramref name="x"/> is inserted: before the tab under the pointer when the pointer is
        /// on its left half, after it when on its right half (so <paramref name="count"/> means "at the end").
        /// </summary>
        public static int InsertionIndexAt(double x, double tabWidth, int count)
        {
            if (count <= 0 || tabWidth <= 0)
            {
                return 0;
            }

            return Math.Clamp((int)Math.Round(x / tabWidth, MidpointRounding.AwayFromZero), 0, count);
        }
    }
}
