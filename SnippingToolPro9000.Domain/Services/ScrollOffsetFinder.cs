using System.Runtime.InteropServices;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Works out how far a window's content scrolled between two captures of the same area.
    /// </summary>
    /// <remarks>
    /// Rows are compared by hash, over the span of columns that changed between the two frames, so a static side panel
    /// does not spoil the match, and without a scrollbar at the right edge, whose thumb moves differently from the
    /// content. Unchanged rows at the top and bottom are treated as a fixed header and footer (title bar, toolbars,
    /// status bar) that is not part of the scrolling content.
    /// </remarks>
    public static class ScrollOffsetFinder
    {
        /// <summary>Share of the overlapping, non-blank rows that must line up for an offset to be accepted.</summary>
        public const double MinMatchRatio = 0.85;

        /// <summary>
        /// Widest separate strip of changed columns at the right edge that is treated as a scrollbar. A classic
        /// scrollbar is 17 pixels wide at 100% scaling and 34 at 200%.
        /// </summary>
        public const int MaxScrollbarWidth = 48;

        /// <summary>
        /// Fewest rows two frames must still share for an offset to count. With only a sliver in common, rows of
        /// look-alike content (lines of text that differ in a few characters) can line up by chance.
        /// </summary>
        public const int MinOverlapRows = 16;

        /// <summary>Smallest share of the scrolling band that two frames must still share.</summary>
        public const double MinOverlapShare = 0.125;

        private const ulong FnvOffset = 14695981039346656037;
        private const ulong FnvPrime = 1099511628211;

        /// <summary>
        /// Lines up <paramref name="newer"/> against <paramref name="older"/>, where the content was scrolled down
        /// (moved up the screen) in between.
        /// </summary>
        /// <param name="older">The earlier capture.</param>
        /// <param name="newer">The later capture, of the same area and size.</param>
        public static ScrollMatch Find(PixelFrame older, PixelFrame newer)
        {
            ArgumentNullException.ThrowIfNull(older);
            ArgumentNullException.ThrowIfNull(newer);
            if (older.Width != newer.Width || older.Height != newer.Height)
            {
                throw new ArgumentException("Frames must be the same size.", nameof(newer));
            }

            var (left, right) = ComparedColumns(older, newer);
            if (right <= left)
            {
                return ScrollMatch.Unchanged;
            }

            var (olderHashes, olderUniform) = RowSignatures(older, left, right);
            var (newerHashes, _) = RowSignatures(newer, left, right);
            var top = 0;
            while (top < older.Height && olderHashes[top] == newerHashes[top])
            {
                top++;
            }

            var bottom = older.Height;
            while (bottom > top && olderHashes[bottom - 1] == newerHashes[bottom - 1])
            {
                bottom--;
            }

            var bestOffset = 0;
            var bestMatches = 0;
            var minOverlap = Math.Max(MinOverlapRows, (int)Math.Ceiling((bottom - top) * MinOverlapShare));
            for (var offset = 1; offset <= bottom - top - minOverlap; offset++)
            {
                var informative = 0;
                var matches = 0;
                for (var row = top; row + offset < bottom; row++)
                {
                    // Blank rows (page margins, empty lines) match at every offset, so they say nothing about this one.
                    if (olderUniform[row + offset])
                    {
                        continue;
                    }

                    informative++;
                    if (olderHashes[row + offset] == newerHashes[row])
                    {
                        matches++;
                    }
                }

                if (matches == 0 || matches < informative * MinMatchRatio)
                {
                    continue;
                }

                if (matches > bestMatches)
                {
                    bestMatches = matches;
                    bestOffset = offset;
                }
            }

            return bestOffset == 0 ? ScrollMatch.NoMatch : new ScrollMatch(ScrollMatchKind.Scrolled, bestOffset, top, bottom);
        }

        /// <summary>
        /// The columns to compare: from the first column in which any pixel differs to the last, less a narrow strip of
        /// changed columns at the right edge, which is a scrollbar. Empty when the frames are identical.
        /// </summary>
        /// <remarks>
        /// Columns inside the span that never change (text that starts the same way on every line) are kept: leaving
        /// them out would split off the columns that tell rows apart, such as line numbers.
        /// </remarks>
        private static (int Left, int Right) ComparedColumns(PixelFrame older, PixelFrame newer)
        {
            var changed = new bool[older.Width];
            for (var y = 0; y < older.Height; y++)
            {
                var a = older.Row(y);
                var b = newer.Row(y);
                if (a.SequenceEqual(b))
                {
                    continue;
                }

                var pa = MemoryMarshal.Cast<byte, uint>(a);
                var pb = MemoryMarshal.Cast<byte, uint>(b);
                for (var x = 0; x < pa.Length; x++)
                {
                    changed[x] |= pa[x] != pb[x];
                }
            }

            var runs = new List<(int Start, int End)>();
            var runStart = -1;
            for (var x = 0; x <= changed.Length; x++)
            {
                if (x < changed.Length && changed[x])
                {
                    runStart = runStart < 0 ? x : runStart;
                }
                else if (runStart >= 0)
                {
                    runs.Add((runStart, x));
                    runStart = -1;
                }
            }

            if (runs.Count == 0)
            {
                return (0, 0);
            }

            var right = runs[^1].End;
            if (runs.Count > 1 && runs[^1].End - runs[^1].Start <= MaxScrollbarWidth)
            {
                right = runs[^2].End;
            }

            return (runs[0].Start, right);
        }

        /// <summary>A hash of each row over columns [left, right), and whether that part of the row is one colour.</summary>
        private static (ulong[] Hashes, bool[] Uniform) RowSignatures(PixelFrame frame, int left, int right)
        {
            var hashes = new ulong[frame.Height];
            var uniform = new bool[frame.Height];
            for (var y = 0; y < frame.Height; y++)
            {
                var pixels = MemoryMarshal.Cast<byte, uint>(frame.Row(y))[left..right];
                var hash = FnvOffset;
                var same = true;
                foreach (var pixel in pixels)
                {
                    hash = (hash ^ pixel) * FnvPrime;
                    same &= pixel == pixels[0];
                }

                hashes[y] = hash;
                uniform[y] = same;
            }

            return (hashes, uniform);
        }
    }
}
