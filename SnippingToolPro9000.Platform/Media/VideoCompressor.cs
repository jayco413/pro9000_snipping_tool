using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Storage;
using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Media.Transcoding;
using Windows.Storage;

namespace SnippingToolPro9000.Platform.Media
{
    /// <summary>
    /// Re-encodes a recording, or part of it, so the MP4 comes out at or under a file size. The encoder can
    /// overshoot its bitrate, so a file that is still too big is encoded again with a smaller budget.
    /// </summary>
    public sealed class VideoCompressor
    {
        public const int MaxAttempts = 4;

        /// <summary>Reads what the size planner needs to know about <paramref name="range"/> of the recording.</summary>
        public async Task<VideoSource> ProbeAsync(string inputPath, TrimRange range)
        {
            ArgumentNullException.ThrowIfNull(range);
            var composition = await CompositionFactory.CreateAsync(inputPath);
            return Describe(composition.Clips[0], range);
        }

        /// <summary>
        /// Writes <paramref name="outputPath"/> at or under <paramref name="targetBytes"/>, or throws
        /// <see cref="InvalidOperationException"/> when it can't.
        /// </summary>
        public async Task<VideoCompressionResult> CompressAsync(
            string inputPath,
            string outputPath,
            TrimRange range,
            long targetBytes,
            IProgress<VideoCompressionProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(range);
            if (range.IsFull && new FileInfo(inputPath).Length is var size && size <= targetBytes)
            {
                // Already small enough: a copy keeps the original quality.
                var whole = await ProbeAsync(inputPath, range);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
                File.Copy(inputPath, outputPath, true);
                return new VideoCompressionResult(size, new VideoSizePlan(whole.Width, whole.Height, whole.FrameRate, whole.VideoBitrate, 0, true), 0);
            }

            var composition = await CompositionFactory.CreateAsync(inputPath);
            var clip = composition.Clips[0];
            clip.TrimTimeFromStart = range.Start;
            clip.TrimTimeFromEnd = clip.OriginalDuration - range.End < TimeSpan.Zero ? TimeSpan.Zero : clip.OriginalDuration - range.End;
            var source = Describe(clip, range);
            var audio = clip.EmbeddedAudioTracks.Count > 0 ? clip.EmbeddedAudioTracks[0].GetAudioEncodingProperties() : null;

            var tempFolder = await StorageFolder.GetFolderFromPathAsync(DefaultFolders.Temp);
            var budgetScale = 1.0;
            var raised = false;
            string? best = null;
            VideoCompressionResult? bestResult = null;
            try
            {
                for (var attempt = 1; attempt <= MaxAttempts; attempt++)
                {
                    var plan = VideoSizePlanner.Plan(source, targetBytes, budgetScale);
                    if (!plan.Fits)
                    {
                        if (bestResult != null)
                        {
                            break;
                        }

                        throw new InvalidOperationException(
                            $"{range.Length.TotalSeconds:0.#} seconds of video can't fit in {Megabytes(targetBytes)} MB. Try {VideoSizePlanner.MinimumMegabytes(source)} MB or more, or trim it shorter.");
                    }

                    var file = await tempFolder.CreateFileAsync($"compress-{Guid.NewGuid():N}.mp4", CreationCollisionOption.ReplaceExisting);
                    var bytes = await RenderAsync(composition, file, plan, audio, attempt, progress, cancellationToken);
                    if (bytes > targetBytes)
                    {
                        TryDelete(file.Path);
                        budgetScale = VideoSizePlanner.NextBudgetScale(budgetScale, targetBytes, bytes);
                        continue;
                    }

                    if (bestResult == null || bytes > bestResult.Bytes)
                    {
                        TryDelete(best);
                        (best, bestResult) = (file.Path, new VideoCompressionResult(bytes, plan, attempt));
                    }
                    else
                    {
                        TryDelete(file.Path);
                    }

                    // One more try with a bigger budget when much of the size went unused.
                    if (raised || VideoSizePlanner.IsGoodEnough(source, plan, targetBytes, bytes))
                    {
                        break;
                    }

                    raised = true;
                    budgetScale = VideoSizePlanner.NextBudgetScale(budgetScale, targetBytes, bytes);
                }

                if (best == null || bestResult == null)
                {
                    throw new InvalidOperationException(
                        $"The video still came out over {Megabytes(targetBytes)} MB after {MaxAttempts} tries. Try a larger size or trim it shorter.");
                }

                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
                File.Copy(best, outputPath, true);
                return bestResult;
            }
            finally
            {
                TryDelete(best);
            }
        }

        private static async Task<long> RenderAsync(
            MediaComposition composition,
            StorageFile file,
            VideoSizePlan plan,
            AudioEncodingProperties? audio,
            int attempt,
            IProgress<VideoCompressionProgress>? progress,
            CancellationToken cancellationToken)
        {
            var operation = composition.RenderToFileAsync(file, MediaTrimmingPreference.Precise, CreateProfile(plan, audio));
            operation.Progress = (_, value) => progress?.Report(new VideoCompressionProgress(attempt, value / 100.0, plan));
            TranscodeFailureReason reason;
            using (cancellationToken.Register(operation.Cancel))
            {
                try
                {
                    reason = await operation;
                }
                catch (Exception) when (cancellationToken.IsCancellationRequested)
                {
                    TryDelete(file.Path);
                    throw new OperationCanceledException(cancellationToken);
                }
            }

            if (cancellationToken.IsCancellationRequested || reason != TranscodeFailureReason.None)
            {
                TryDelete(file.Path);
                cancellationToken.ThrowIfCancellationRequested();
                throw new InvalidOperationException($"Compressing failed: {reason}.");
            }

            return new FileInfo(file.Path).Length;
        }

        private static string Megabytes(long bytes) => (bytes / (double)VideoSizePlanner.BytesPerMegabyte).ToString("0.##", System.Globalization.CultureInfo.CurrentCulture);

        private static void TryDelete(string? path)
        {
            if (path == null)
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A leftover temp file is cleaned up with the rest of the temp folder.
            }
        }

        private static VideoSource Describe(MediaClip clip, TrimRange range)
        {
            var video = clip.GetVideoEncodingProperties();
            var frameRate = video.FrameRate.Denominator == 0 ? 0 : video.FrameRate.Numerator / (double)video.FrameRate.Denominator;
            return new VideoSource(range.Length, (int)video.Width, (int)video.Height, frameRate, video.Bitrate, clip.EmbeddedAudioTracks.Count > 0);
        }

        private static MediaEncodingProfile CreateProfile(VideoSizePlan plan, AudioEncodingProperties? sourceAudio)
        {
            var profile = MediaEncodingProfile.CreateMp4(VideoEncodingQuality.HD720p);
            profile.Video.Width = (uint)plan.Width;
            profile.Video.Height = (uint)plan.Height;
            profile.Video.Bitrate = (uint)plan.VideoBitrate;
            profile.Video.FrameRate.Numerator = (uint)Math.Round(plan.FrameRate * 1000);
            profile.Video.FrameRate.Denominator = 1000;
            profile.Video.PixelAspectRatio.Numerator = 1;
            profile.Video.PixelAspectRatio.Denominator = 1;
            if (plan.AudioBitrate > 0 && sourceAudio != null)
            {
                // AAC takes 44.1 or 48 kHz and one or two channels.
                var sampleRate = sourceAudio.SampleRate == 44100 ? 44100u : 48000u;
                var channels = sourceAudio.ChannelCount == 1 ? 1u : 2u;
                profile.Audio = AudioEncodingProperties.CreateAac(sampleRate, channels, (uint)plan.AudioBitrate);
            }
            else
            {
                profile.Audio = null;
            }

            return profile;
        }
    }

    /// <summary>The finished file's size, the settings it was encoded with and how many tries it took (0 when the file was copied as it was).</summary>
    public sealed record VideoCompressionResult(long Bytes, VideoSizePlan Plan, int Attempts);

    /// <summary>How far an attempt has got (0 to 1) and the settings it uses.</summary>
    public sealed record VideoCompressionProgress(int Attempt, double Fraction, VideoSizePlan Plan);
}
