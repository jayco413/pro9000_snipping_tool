using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class ContrastCalculatorTests
    {
        [Fact]
        public void RelativeLuminance_EndPoints()
        {
            Assert.Equal(0, ContrastCalculator.RelativeLuminance(0, 0, 0));
            Assert.Equal(1, ContrastCalculator.RelativeLuminance(255, 255, 255), 6);
        }

        [Fact]
        public void Ratio_IsSymmetricAndBounded()
        {
            Assert.Equal(21, ContrastCalculator.Ratio(0, 1), 6);
            Assert.Equal(21, ContrastCalculator.Ratio(1, 0), 6);
            Assert.Equal(1, ContrastCalculator.Ratio(0.3, 0.3), 6);
        }

        [Fact]
        public void Ratio_GrayOnWhite_MatchesWcagReference()
        {
            // #767676 is the classic lightest gray that passes AA on white (4.54:1).
            var ratio = ContrastCalculator.Ratio(ContrastCalculator.RelativeLuminance(0x76, 0x76, 0x76), 1);
            Assert.Equal(4.54, ratio, 2);
        }

        [Theory]
        [InlineData(7, "AAA")]
        [InlineData(4.5, "AA")]
        [InlineData(4.49, "Fails")]
        public void Rating_UsesNormalTextThresholds(double ratio, string expected)
        {
            Assert.Equal(expected, ContrastCalculator.Rating(ratio));
        }
    }
}
