using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class TabClosePolicyTests
    {
        [Theory]
        [InlineData(DocumentKind.Picture, true, false, true)]
        [InlineData(DocumentKind.Picture, false, true, false)]
        [InlineData(DocumentKind.Video, false, true, true)]
        [InlineData(DocumentKind.Video, true, false, false)]
        [InlineData(DocumentKind.Text, false, false, true)]
        [InlineData(DocumentKind.Color, true, true, false)]
        [InlineData(DocumentKind.Empty, true, true, false)]
        public void ShouldAsk_DirtyTab_FollowsKindAndSettings(DocumentKind kind, bool askPictures, bool askRecordings, bool expected)
        {
            Assert.Equal(expected, TabClosePolicy.ShouldAsk(kind, true, askPictures, askRecordings));
        }

        [Theory]
        [InlineData(DocumentKind.Picture)]
        [InlineData(DocumentKind.Video)]
        [InlineData(DocumentKind.Text)]
        public void ShouldAsk_CleanTab_NeverAsks(DocumentKind kind)
        {
            Assert.False(TabClosePolicy.ShouldAsk(kind, false, true, true));
        }
    }
}
