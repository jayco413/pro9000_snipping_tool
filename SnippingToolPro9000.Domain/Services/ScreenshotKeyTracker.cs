using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Follows the screenshot keys through press, auto-repeat and release so that a claimed key is hidden from Windows
    /// as a whole (its repeats and release too) and starts its capture only once.
    /// </summary>
    public sealed class ScreenshotKeyTracker
    {
        // Several keys can be claimed at once (Win+Shift+S, then R while still holding S); each keeps its own release.
        private readonly HashSet<int> _claimed = new();

        public bool ClaimPrintScreen { get; set; }

        public bool ClaimWindowsShortcuts { get; set; }

        public KeyDecision Handle(KeyTransition transition, int virtualKey, KeyModifierState modifiers)
        {
            var action = ScreenshotKeyClassifier.Classify(virtualKey, modifiers, ClaimPrintScreen, ClaimWindowsShortcuts);
            if (_claimed.Contains(virtualKey))
            {
                if (transition == KeyTransition.Up)
                {
                    _claimed.Remove(virtualKey);
                    return new KeyDecision(true, ScreenshotKeyAction.None);
                }

                if (action != ScreenshotKeyAction.None)
                {
                    // An auto-repeat of the held chord.
                    return new KeyDecision(true, ScreenshotKeyAction.None);
                }

                // The chord no longer matches, so this is an ordinary press: the release we were waiting for was never
                // seen (for example it happened on the lock screen). Let go rather than block the key for good.
                _claimed.Remove(virtualKey);
                return KeyDecision.PassThrough;
            }

            if (transition != KeyTransition.Down || action == ScreenshotKeyAction.None)
            {
                return KeyDecision.PassThrough;
            }

            _claimed.Add(virtualKey);
            return new KeyDecision(true, action);
        }

        /// <summary>Forgets held keys, for when the hook is removed and their releases won't be seen.</summary>
        public void Reset() => _claimed.Clear();
    }
}
