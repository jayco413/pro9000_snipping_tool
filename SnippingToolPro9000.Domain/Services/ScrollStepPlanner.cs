using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Chooses how many mouse-wheel notches to turn per step of a scrolling capture.
    /// </summary>
    /// <remarks>
    /// How far a notch scrolls differs by app and setting, so the first step turns one notch and later steps aim to
    /// move about 40% of the visible area: big enough to be quick, small enough that frames always overlap.
    /// </remarks>
    public static class ScrollStepPlanner
    {
        public const int MaxNotches = 15;

        /// <summary>Share of the scrolling band each step should move.</summary>
        public const double TargetShare = 0.4;

        /// <summary>A step that moves less than this share of what its notches should have moved is a short step.</summary>
        public const double ShortStepShare = 0.75;

        /// <summary>The notches for the next step, given the notches just turned and what they did.</summary>
        public static int NextNotches(int notches, ScrollMatch match)
        {
            ArgumentNullException.ThrowIfNull(match);
            notches = Math.Max(1, notches);
            if (match.Kind != ScrollMatchKind.Scrolled || match.Offset <= 0)
            {
                return notches;
            }

            var rowsPerNotch = (double)match.Offset / notches;
            var wanted = (int)Math.Floor(match.BandHeight * TargetShare / rowsPerNotch);
            return Math.Clamp(wanted, 1, MaxNotches);
        }

        /// <summary>
        /// True when a step moved clearly less than <paramref name="rowsPerNotch"/> predicts: the content ran out
        /// part-way through the step, so the end has been reached and the step says nothing about the app's rate.
        /// </summary>
        /// <param name="notches">Notches turned.</param>
        /// <param name="match">What the step did.</param>
        /// <param name="rowsPerNotch">Rows per notch measured on earlier full steps; 0 when not known yet.</param>
        public static bool IsShortStep(int notches, ScrollMatch match, double rowsPerNotch)
        {
            ArgumentNullException.ThrowIfNull(match);
            return match.Kind == ScrollMatchKind.Scrolled && rowsPerNotch > 0
                && match.Offset < notches * rowsPerNotch * ShortStepShare;
        }
    }
}
