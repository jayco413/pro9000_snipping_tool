using System.Runtime.InteropServices;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Works out how far a window's content scrolled between two captures of the same area.
    /// </summary>
    /// <remarks>
    /// Rows are compared by hash, over the span of columns that changed in a fair number of rows, so a static side panel
    /// does not spoil the match (nor does a flicker in one row of a toolbar widen the span to it), and without a
    /// scrollbar at the right edge, whose thumb moves differently from the content. For each candidate offset the frame
    /// is split into a fixed header, the scrolling band and a fixed footer where that explains the most rows: header
    /// and footer rows look the same in both frames, band rows match the older frame shifted by the offset. A few
    /// rows that fit neither (a tab that redraws, an animated icon, elements a browser rounds to a different pixel
    /// after a fractional scroll) do not break the match.
    /// </remarks>
    public static class ScrollOffsetFinder
    {
        /// <summary>
        /// Share of the overlapping, non-blank rows that must line up (exactly, or one pixel either side) for an offset
        /// to be accepted.
        /// </summary>
        public const double MinMatchRatio = 0.75;

        /// <summary>Smallest share of the frame the scrolling band can be: the target is the part that scrolls.</summary>
        public const double MinBandShare = 0.25;

        /// <summary>Share of the rows in which a column must change to count as content rather than a stray redraw.</summary>
        public const double MinChangedColumnShare = 0.05;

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
            var (newerHashes, newerUniform) = RowSignatures(newer, left, right);
            var height = older.Height;

            // Rows that look the same in place, and say something (not blank): what a fixed header or footer explains.
            // Blank rows would fit anywhere; counting them lets a split with a sliver of band win where content is
            // compared on a few columns (text that differs only in a digit).
            var fixedRows = new int[height + 1];
            var anyMoved = false;
            for (var r = 0; r < height; r++)
            {
                var same = olderHashes[r] == newerHashes[r];
                anyMoved |= !same;
                fixedRows[r + 1] = fixedRows[r] + (same && !newerUniform[r] ? 1 : 0);
            }

            if (!anyMoved)
            {
                return ScrollMatch.Unchanged;
            }

            var best = ScrollMatch.NoMatch;
            var bestScore = -1;

            // Scores are doubled so that an exact match (2) outranks a row one pixel off (1), and a fixed row counts 2.
            var matched = new int[height + 1];
            var hitRows = new int[height + 1];
            var informative = new int[height + 1];
            for (var offset = 1; height - offset >= MinOverlapRows; offset++)
            {
                // Row r of the newer frame against row r + offset of the older one. Blank rows match at every offset,
                // so they say nothing about this one. After a fractional scroll a browser draws some elements a pixel
                // higher than others, so a row that matches one pixel either side still counts, for less.
                var rows = height - offset;
                for (var r = 0; r < rows; r++)
                {
                    var counts = !olderUniform[r + offset];
                    var exact = counts && newerHashes[r] == olderHashes[r + offset];
                    var near = counts && !exact
                        && ((r + offset - 1 >= 0 && newerHashes[r] == olderHashes[r + offset - 1])
                            || (r + offset + 1 < height && newerHashes[r] == olderHashes[r + offset + 1]));
                    informative[r + 1] = informative[r] + (counts ? 1 : 0);
                    hitRows[r + 1] = hitRows[r] + (exact || near ? 1 : 0);
                    matched[r + 1] = matched[r] + (exact ? 2 : near ? 1 : 0);
                }

                // Header [0, top), band [top, bottom), footer [bottom, height); the band's rows [top, bottom - offset)
                // overlap the older frame and its last `offset` rows are new. Score:
                //   2 fixedRows[top] + (matched[bottom - offset] - matched[top]) + 2 (fixedRows[height] - fixedRows[bottom]).
                // For each bottom, take the best top so far. On a tie (blank rows) the larger header and footer win, so the plain
                // rows of a fixed bar stay with it rather than being stitched in at every step.
                var bestTopValue = int.MinValue;
                var top = 0;
                var scoreForOffset = -1;
                int bandTop = 0, bandBottom = 0;
                for (var bottom = offset + MinOverlapRows; bottom <= height; bottom++)
                {
                    var candidate = bottom - offset - MinOverlapRows;
                    var value = (2 * fixedRows[candidate]) - matched[candidate];
                    if (value >= bestTopValue)
                    {
                        bestTopValue = value;
                        top = candidate;
                    }

                    var score = bestTopValue + matched[bottom - offset] + (2 * (fixedRows[height] - fixedRows[bottom]));
                    if (score > scoreForOffset)
                    {
                        scoreForOffset = score;
                        bandTop = top;
                        bandBottom = bottom;
                    }
                }

                var overlap = bandBottom - offset - bandTop;
                var hits = hitRows[bandBottom - offset] - hitRows[bandTop];
                var possible = informative[bandBottom - offset] - informative[bandTop];
                var minOverlap = Math.Max(MinOverlapRows, (int)Math.Ceiling((bandBottom - bandTop) * MinOverlapShare));
                if (overlap < minOverlap || bandBottom - bandTop < height * MinBandShare || hits == 0 || hits < possible * MinMatchRatio)
                {
                    continue;
                }

                if (scoreForOffset > bestScore)
                {
                    bestScore = scoreForOffset;
                    best = new ScrollMatch(ScrollMatchKind.Scrolled, offset, bandTop, bandBottom);
                }
            }

            return best;
        }

        /// <summary>
        /// The columns to compare: from the first column that changed in at least <see cref="MinChangedColumnShare"/> of
        /// the rows to the last, less a narrow strip of changed columns at the right edge, which is a scrollbar. Empty when
        /// nothing changed that much.
        /// </summary>
        /// <remarks>
        /// Columns inside the span that never change (text that starts the same way on every line) are kept: leaving
        /// them out would split off the columns that tell rows apart, such as line numbers.
        /// </remarks>
        private static (int Left, int Right) ComparedColumns(PixelFrame older, PixelFrame newer)
        {
            var changedRows = new int[older.Width];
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
                    changedRows[x] += pa[x] != pb[x] ? 1 : 0;
                }
            }

            var threshold = Math.Max(2, (int)Math.Ceiling(older.Height * MinChangedColumnShare));
            var changed = changedRows.Select(n => n >= threshold).ToArray();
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

            // A narrow strip at the right edge is a scrollbar, also when it is all that changed: Windows 11's thin
            // scrollbars animate after scrolling, and at the end of the content that is the only change.
            var last = runs[^1];
            var narrow = last.End - last.Start <= MaxScrollbarWidth;
            if (narrow && (runs.Count > 1 || older.Width - last.End <= MaxScrollbarWidth))
            {
                runs.RemoveAt(runs.Count - 1);
            }

            return runs.Count == 0 ? (0, 0) : (runs[0].Start, runs[^1].End);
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
