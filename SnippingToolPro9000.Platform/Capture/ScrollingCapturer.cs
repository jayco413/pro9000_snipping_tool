using System.Diagnostics;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Input;
using SnippingToolPro9000.Platform.Interop;
using SnippingToolPro9000.Platform.Windowing;

namespace SnippingToolPro9000.Platform.Capture
{
    /// <summary>
    /// Scrolls a window from top to bottom with the mouse wheel, capturing it at each step, and stitches the captures
    /// into one tall image.
    /// </summary>
    public sealed class ScrollingCapturer
    {
        // Time for the capture overlay to disappear before the first capture.
        private static readonly TimeSpan StartDelay = TimeSpan.FromMilliseconds(250);

        // Many apps animate scrolling, so after each step the area is captured until two captures in a row match.
        private static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(120);
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(60);
        private static readonly TimeSpan SettleTimeout = TimeSpan.FromMilliseconds(1000);

        // How long to wait for the area to start changing after a turn of the wheel before deciding it is at the end.
        private static readonly TimeSpan ChangeTimeout = TimeSpan.FromMilliseconds(800);

        private const int ScrollToTopNotches = 10;
        private const int MaxScrollToTopSteps = 60;
        private const int MaxSteps = 500;

        private readonly ScreenCapturer _screen;
        private readonly ScrollInput _input;
        private readonly Action<string>? _trace;
        private readonly string? _frameFolder;
        private int _dumps;

        /// <param name="trace">Optional diagnostics: receives one line per step (for tests and troubleshooting).</param>
        /// <param name="frameFolder">Optional diagnostics: where to save the two frames of every step.</param>
        public ScrollingCapturer(ScreenCapturer screen, ScrollInput input, Action<string>? trace = null, string? frameFolder = null)
        {
            _frameFolder = frameFolder;
            _screen = screen;
            _input = input;
            _trace = trace;
        }

        /// <summary>
        /// Captures <paramref name="target"/> from the top of its content to the bottom. Scrolling stops at the end of
        /// the content, at <see cref="ScrollStitcher.DefaultMaxHeight"/> pixels, or when the user presses Esc; what was
        /// captured up to then is returned.
        /// </summary>
        public async Task<BitmapSource> CaptureAsync(ScrollTarget target)
        {
            ArgumentNullException.ThrowIfNull(target);
            var region = target.Bounds;
            using var escape = _input.WatchEscape();
            WindowPlacement.ForceForeground(NativeMethods.GetAncestor(new IntPtr(target.Handle), NativeMethods.GaRoot));
            await Task.Delay(StartDelay);

            var frame = await CaptureSettledAsync(region);
            frame = await ScrollToTopAsync(target, frame, escape);
            _trace?.Invoke($"start {region.Width}x{region.Height}");

            var stitcher = new ScrollStitcher(frame);
            var notches = 1;
            var rowsPerNotch = 0.0;
            var reachedEnd = false;
            for (var step = 0; step < MaxSteps && !stitcher.IsFull && !escape.Pressed; step++)
            {
                _input.Scroll(target.Point, notches);
                var next = await CaptureAfterScrollAsync(region, frame);
                var match = await Task.Run(() => stitcher.Add(next));
                _trace?.Invoke($"step {step} notches={notches} {match.Kind} offset={match.Offset} band={match.Top}-{match.Bottom}");
                DumpFrames(frame, next);
                if (match.Kind == ScrollMatchKind.Scrolled)
                {
                    frame = next;

                    // A short step probably ran into the end of the content: don't grow the step from it, and stop at
                    // the next step that does not line up rather than back up. If the app simply scrolls less per
                    // notch than first measured, the next step is a full one at the new rate and capture goes on.
                    reachedEnd = ScrollStepPlanner.IsShortStep(notches, match, rowsPerNotch);
                    rowsPerNotch = (double)match.Offset / notches;
                    if (!reachedEnd)
                    {
                        notches = ScrollStepPlanner.NextNotches(notches, match);
                    }

                    continue;
                }

                if (match.Kind == ScrollMatchKind.Unchanged || notches == 1 || reachedEnd)
                {
                    break;
                }

                // Probably scrolled past the overlap: some apps speed up when the wheel turns quickly. Go back and
                // take a smaller step; the stitcher still holds the last frame that lined up.
                _trace?.Invoke($"recover: back {notches}, retry with {notches / 2}");
                _input.Scroll(target.Point, -notches);
                frame = await CaptureAfterScrollAsync(region, next);
                notches /= 2;
            }

            var result = stitcher.Build();
            _trace?.Invoke($"end {result.Width}x{result.Height}{(escape.Pressed ? " (Esc)" : string.Empty)}");
            return ToBitmap(result);
        }

        /// <summary>Scrolls up until the content stops moving; returns the capture at the top.</summary>
        private async Task<PixelFrame> ScrollToTopAsync(ScrollTarget target, PixelFrame frame, ScrollInput.EscapeWatcher escape)
        {
            for (var step = 0; step < MaxScrollToTopSteps && !escape.Pressed; step++)
            {
                _input.Scroll(target.Point, -ScrollToTopNotches);
                var next = await CaptureAfterScrollAsync(target.Bounds, frame);

                // Scrolling up moves the content down the screen, so the new capture is the "earlier" one.
                var moved = await Task.Run(() => ScrollOffsetFinder.Find(next, frame).Kind == ScrollMatchKind.Scrolled);
                frame = next;
                if (!moved)
                {
                    break;
                }
            }

            return frame;
        }

        /// <summary>
        /// Captures the area after a turn of the wheel: once it starts to change, then once it stops. Returns a capture
        /// that matches <paramref name="previous"/> when nothing moved, which is the end of the content.
        /// </summary>
        private async Task<PixelFrame> CaptureAfterScrollAsync(PixelRect region, PixelFrame previous)
        {
            // An app can take a moment to act on the wheel. Two matching captures before it does would look settled,
            // and the same as the last frame, which would end the capture early.
            var elapsed = Stopwatch.StartNew();
            var frame = Capture(region);
            while (frame.SamePixels(previous) && elapsed.Elapsed < ChangeTimeout)
            {
                await Task.Delay(PollInterval);
                frame = Capture(region);
            }

            return frame.SamePixels(previous) ? frame : await SettleAsync(region, frame);
        }

        private async Task<PixelFrame> CaptureSettledAsync(PixelRect region)
        {
            await Task.Delay(SettleDelay);
            return await SettleAsync(region, Capture(region));
        }

        /// <summary>Captures the area until two captures in a row match, starting from <paramref name="frame"/>.</summary>
        private async Task<PixelFrame> SettleAsync(PixelRect region, PixelFrame frame)
        {
            var elapsed = Stopwatch.StartNew();
            while (elapsed.Elapsed < SettleTimeout)
            {
                await Task.Delay(PollInterval);
                var next = Capture(region);
                if (next.SamePixels(frame))
                {
                    return next;
                }

                frame = next;
            }

            // Still changing (an animation, a video): use the latest capture.
            return frame;
        }

        private PixelFrame Capture(PixelRect region)
        {
            var image = _screen.CaptureRegion(region);
            var stride = image.PixelWidth * PixelFrame.BytesPerPixel;
            var pixels = new byte[stride * image.PixelHeight];
            image.CopyPixels(pixels, stride, 0);
            return new PixelFrame(image.PixelWidth, image.PixelHeight, pixels);
        }

        private void DumpFrames(PixelFrame older, PixelFrame newer)
        {
            if (_frameFolder == null)
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(_frameFolder);
                _dumps++;
                foreach (var (frame, name) in new[] { (older, "a"), (newer, "b") })
                {
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(ToBitmap(frame)));
                    using var file = File.Create(Path.Combine(_frameFolder, $"{DateTime.Now:HHmmss}-{_dumps:D2}-{name}.png"));
                    encoder.Save(file);
                }

                _trace?.Invoke($"frames saved: {_dumps:D2}");
            }
            catch (IOException)
            {
                // Diagnostics only.
            }
        }

        private static BitmapSource ToBitmap(PixelFrame frame)
        {
            var bitmap = BitmapSource.Create(frame.Width, frame.Height, 96, 96, PixelFormats.Bgra32, null, frame.Pixels, frame.Stride);
            bitmap.Freeze();
            return bitmap;
        }
    }
}
