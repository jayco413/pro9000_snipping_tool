using Windows.Media.Editing;
using Windows.Storage;

namespace SnippingToolPro9000.Platform.Media
{
    /// <summary>
    /// Builds a single-clip media composition from a video file.
    /// </summary>
    internal static class CompositionFactory
    {
        public static async Task<MediaComposition> CreateAsync(string path)
        {
            var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(path));
            var clip = await MediaClip.CreateFromFileAsync(file);
            var composition = new MediaComposition();
            composition.Clips.Add(clip);
            return composition;
        }
    }
}
