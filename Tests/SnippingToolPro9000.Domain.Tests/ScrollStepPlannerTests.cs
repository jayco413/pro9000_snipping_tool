using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ScrollStepPlannerTests
    {
        [Fact]
        public void AimsToMoveTheTargetShareOfTheScrollingArea()
        {
            // One notch moved 40 rows of a 400-row area: 4 notches move 160, 40% of it.
            var match = new ScrollMatch(ScrollMatchKind.Scrolled, 40, 50, 450);

            Assert.Equal(4, ScrollStepPlanner.NextNotches(1, match));
        }

        [Fact]
        public void NeverExceedsTheLimitOrDropsBelowOne()
        {
            Assert.Equal(ScrollStepPlanner.MaxNotches, ScrollStepPlanner.NextNotches(1, new ScrollMatch(ScrollMatchKind.Scrolled, 1, 0, 2000)));
            Assert.Equal(1, ScrollStepPlanner.NextNotches(1, new ScrollMatch(ScrollMatchKind.Scrolled, 900, 0, 1000)));
        }

        [Fact]
        public void KeepsTheCurrentNotchesWhenNothingWasMeasured()
        {
            Assert.Equal(3, ScrollStepPlanner.NextNotches(3, ScrollMatch.NoMatch));
            Assert.Equal(1, ScrollStepPlanner.NextNotches(0, ScrollMatch.Unchanged));
        }

        [Fact]
        public void AStepThatMovesMuchLessThanItsNotchesShould_IsShort()
        {
            // 4 notches at 54 rows each should move 216; 63 means the content ran out part-way.
            Assert.True(ScrollStepPlanner.IsShortStep(4, new ScrollMatch(ScrollMatchKind.Scrolled, 63, 4, 605), 54));
        }

        [Fact]
        public void AFullStep_OrAnUnknownRate_IsNotShort()
        {
            Assert.False(ScrollStepPlanner.IsShortStep(4, new ScrollMatch(ScrollMatchKind.Scrolled, 216, 4, 605), 54));
            Assert.False(ScrollStepPlanner.IsShortStep(4, new ScrollMatch(ScrollMatchKind.Scrolled, 63, 4, 605), 0));
            Assert.False(ScrollStepPlanner.IsShortStep(4, ScrollMatch.NoMatch, 54));
        }
    }
}
