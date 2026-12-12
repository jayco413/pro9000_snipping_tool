using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ScreenshotKeyTrackerTests
    {
        private const int S = ScreenshotKeyClassifier.SKey;
        private const int R = ScreenshotKeyClassifier.RKey;
        private const int PrintScreen = ScreenshotKeyClassifier.PrintScreenKey;
        private static readonly KeyModifierState None = default;
        private static readonly KeyModifierState WinShift = new(false, true, false, true);

        private static ScreenshotKeyTracker Tracker() => new() { ClaimPrintScreen = true, ClaimWindowsShortcuts = true };

        [Fact]
        public void ClaimedPress_FiresOnce_AndSwallowsRepeatsAndRelease()
        {
            var tracker = Tracker();
            Assert.Equal(new KeyDecision(true, ScreenshotKeyAction.Snip), tracker.Handle(KeyTransition.Down, S, WinShift));
            Assert.Equal(new KeyDecision(true, ScreenshotKeyAction.None), tracker.Handle(KeyTransition.Down, S, WinShift));
            Assert.Equal(new KeyDecision(true, ScreenshotKeyAction.None), tracker.Handle(KeyTransition.Up, S, WinShift));
            Assert.Equal(KeyDecision.PassThrough, tracker.Handle(KeyTransition.Down, S, None));
        }

        [Fact]
        public void Release_AfterModifiersLetGo_IsStillSwallowed()
        {
            var tracker = Tracker();
            tracker.Handle(KeyTransition.Down, S, WinShift);
            Assert.True(tracker.Handle(KeyTransition.Up, S, None).Swallow);
        }

        [Fact]
        public void Release_AfterSettingTurnedOff_IsStillSwallowed()
        {
            var tracker = Tracker();
            tracker.Handle(KeyTransition.Down, PrintScreen, None);
            tracker.ClaimPrintScreen = false;
            Assert.True(tracker.Handle(KeyTransition.Up, PrintScreen, None).Swallow);
        }

        [Fact]
        public void MissedRelease_NextPlainPress_PassesThroughAndUnblocksTheKey()
        {
            var tracker = Tracker();
            tracker.Handle(KeyTransition.Down, S, WinShift);
            Assert.Equal(KeyDecision.PassThrough, tracker.Handle(KeyTransition.Down, S, None));
            Assert.Equal(KeyDecision.PassThrough, tracker.Handle(KeyTransition.Up, S, None));
        }

        [Fact]
        public void SecondClaimedKey_EachReleaseIsSwallowed()
        {
            var tracker = Tracker();
            tracker.Handle(KeyTransition.Down, S, WinShift);
            Assert.Equal(new KeyDecision(true, ScreenshotKeyAction.Record), tracker.Handle(KeyTransition.Down, R, WinShift));
            Assert.True(tracker.Handle(KeyTransition.Up, S, WinShift).Swallow);
            Assert.True(tracker.Handle(KeyTransition.Up, R, WinShift).Swallow);
        }

        [Fact]
        public void UnclaimedKeys_PassThrough()
        {
            var tracker = Tracker();
            Assert.Equal(KeyDecision.PassThrough, tracker.Handle(KeyTransition.Down, S, None));
            Assert.Equal(KeyDecision.PassThrough, tracker.Handle(KeyTransition.Up, S, None));
            Assert.Equal(KeyDecision.PassThrough, tracker.Handle(KeyTransition.Up, PrintScreen, None));
        }

        [Fact]
        public void Reset_ForgetsHeldKeys()
        {
            var tracker = Tracker();
            tracker.Handle(KeyTransition.Down, S, WinShift);
            tracker.Reset();
            Assert.Equal(KeyDecision.PassThrough, tracker.Handle(KeyTransition.Up, S, WinShift));
        }
    }
}
