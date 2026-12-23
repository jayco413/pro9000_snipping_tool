using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Parses launch arguments:
    /// <c>--snip [rectangle|window|fullscreen|freeform]</c>, <c>--record [rectangle|window|fullscreen]</c>, <c>--text</c>, <c>--color</c>,
    /// <c>--background</c>, or a path to an image or video to open.
    /// </summary>
    public static class CommandLineParser
    {
        public static StartupRequest Parse(IReadOnlyList<string> args)
        {
            ArgumentNullException.ThrowIfNull(args);
            OverlayAction? action = null;
            CaptureMode? mode = null;
            string? file = null;
            var background = false;
            for (var i = 0; i < args.Count; i++)
            {
                var arg = args[i].Trim();
                switch (arg.ToLowerInvariant())
                {
                    case "--snip":
                        action = OverlayAction.Snip;
                        if (i + 1 < args.Count && TryParseMode(args[i + 1], out var m))
                        {
                            mode = m;
                            i++;
                        }

                        break;
                    case "--record":
                        action = OverlayAction.Record;
                        if (i + 1 < args.Count && TryParseMode(args[i + 1], out var r))
                        {
                            // A recording cannot be freeform or scrolling; those start as a rectangle.
                            mode = RecordingLayout.NormalizeMode(r);
                            i++;
                        }

                        break;
                    case "--text":
                        action = OverlayAction.TextExtractor;
                        break;
                    case "--color":
                        action = OverlayAction.ColorPicker;
                        break;
                    case "--background":
                        background = true;
                        break;
                    default:
                        if (!arg.StartsWith("--", StringComparison.Ordinal) && arg.Length > 0)
                        {
                            file = arg;
                        }

                        break;
                }
            }

            return new StartupRequest(action, mode, file, background);
        }

        public static bool TryParseMode(string text, out CaptureMode mode)
        {
            switch (text.Trim().ToLowerInvariant())
            {
                case "rectangle":
                case "rect":
                    mode = CaptureMode.Rectangle;
                    return true;
                case "window":
                    mode = CaptureMode.Window;
                    return true;
                case "fullscreen":
                case "full":
                    mode = CaptureMode.FullScreen;
                    return true;
                case "freeform":
                    mode = CaptureMode.Freeform;
                    return true;
                case "scrolling":
                case "scroll":
                    mode = CaptureMode.Scrolling;
                    return true;
                default:
                    mode = CaptureMode.Rectangle;
                    return false;
            }
        }
    }
}
