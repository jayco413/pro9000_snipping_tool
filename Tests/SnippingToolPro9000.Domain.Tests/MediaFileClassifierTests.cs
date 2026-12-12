using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class MediaFileClassifierTests
    {
        [Theory]
        [InlineData("shot.PNG", true, false)]
        [InlineData("clip.mp4", false, true)]
        [InlineData("notes.txt", false, false)]
        public void ClassifiesByExtension(string path, bool image, bool video)
        {
            Assert.Equal(image, MediaFileClassifier.IsImage(path));
            Assert.Equal(video, MediaFileClassifier.IsVideo(path));
        }

        [Fact]
        public void OpenFileFilter_HasThreeFilterPairs()
        {
            Assert.Equal(6, MediaFileClassifier.OpenFileFilter.Split('|').Length);
        }
    }
}
