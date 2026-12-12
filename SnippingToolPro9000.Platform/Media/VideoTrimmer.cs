using SnippingToolPro9000.Domain.Models;
using Windows.Media.Editing;
using Windows.Storage;

namespace SnippingToolPro9000.Platform.Media
{
    /// <summary>
    /// Trims recordings with the Windows media composition engine (keeps audio).
    /// </summary>
    public sealed class VideoTrimmer
    {
        public async Task TrimAsync(string inputPath, string outputPath, TrimRange range, IProgress<double>? progress = null)
        {
            ArgumentNullException.ThrowIfNull(range);
            var composition = await CompositionFactory.CreateAsync(inputPath);
            var clip = composition.Clips[0];
            clip.TrimTimeFromStart = range.Start;
            clip.TrimTimeFromEnd = clip.OriginalDuration - range.End < TimeSpan.Zero ? TimeSpan.Zero : clip.OriginalDuration - range.End;

            var directory = Path.GetDirectoryName(Path.GetFullPath(outputPath))!;
            Directory.CreateDirectory(directory);
            var folder = await StorageFolder.GetFolderFromPathAsync(directory);
            var file = await folder.CreateFileAsync(Path.GetFileName(outputPath), CreationCollisionOption.ReplaceExisting);
            var operation = composition.RenderToFileAsync(file, MediaTrimmingPreference.Precise);
            operation.Progress = (_, value) => progress?.Report(value / 100.0);
            var result = await operation;
            if (result != Windows.Media.Transcoding.TranscodeFailureReason.None)
            {
                throw new InvalidOperationException($"Trimming failed: {result}.");
            }
        }
    }
}
