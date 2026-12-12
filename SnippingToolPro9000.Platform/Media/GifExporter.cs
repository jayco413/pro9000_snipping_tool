using System.Windows.Media.Imaging;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using Windows.Media.Editing;

namespace SnippingToolPro9000.Platform.Media
{
    /// <summary>
    /// Exports part of a recording as a looping animated GIF (first 30 seconds at most).
    /// </summary>
    public sealed class GifExporter
    {
        private const int BatchSize = 30;

        public async Task<byte[]> ExportAsync(string videoPath, TrimRange range, GifQuality quality, int videoWidth, int videoHeight, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
        {
            var plan = GifExportPlanner.Plan(range, quality);
            var composition = await CompositionFactory.CreateAsync(videoPath);
            var scale = videoWidth > plan.MaxWidth ? (double)plan.MaxWidth / videoWidth : 1.0;
            var width = Math.Max(2, (int)(videoWidth * scale));
            var height = Math.Max(2, (int)(videoHeight * scale));

            var frames = new List<byte[]>(plan.FrameTimes.Count);
            for (var i = 0; i < plan.FrameTimes.Count; i += BatchSize)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var batch = plan.FrameTimes.Skip(i).Take(BatchSize).ToList();
                var thumbnails = await composition.GetThumbnailsAsync(batch, width, height, VideoFramePrecision.NearestFrame);
                foreach (var thumbnail in thumbnails)
                {
                    // The stream wraps the thumbnail, so it must be closed before the thumbnail is disposed.
                    using (thumbnail)
                    {
                        frames.Add(EncodeFrame(thumbnail));
                    }
                }

                progress?.Report((double)frames.Count / plan.FrameTimes.Count);
            }

            return GifAnimationWriter.Combine(frames, plan.DelayCentiseconds);
        }

        private static byte[] EncodeFrame(Windows.Storage.Streams.IRandomAccessStream thumbnail)
        {
            using var stream = thumbnail.AsStreamForRead();
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var encoder = new GifBitmapEncoder();
            encoder.Frames.Add(decoder.Frames[0]);
            using var gif = new MemoryStream();
            encoder.Save(gif);
            return gif.ToArray();
        }
    }
}
