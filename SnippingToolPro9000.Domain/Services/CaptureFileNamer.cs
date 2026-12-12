using System.Globalization;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Produces time-stamped capture file names
    /// ("Screenshot 2026-12-08 132600.png", "Screen Recording 2026-12-08 132600.mp4").
    /// </summary>
    public sealed class CaptureFileNamer
    {
        private const string TimestampFormat = "yyyy-MM-dd HHmmss";
        private readonly IClock _clock;

        public CaptureFileNamer(IClock clock)
        {
            _clock = clock;
        }

        public string ScreenshotName(string extension = ".png") => Build("Screenshot", extension);

        public string RecordingName(string extension = ".mp4") => Build("Screen Recording", extension);

        /// <summary>
        /// Returns a full path in <paramref name="folder"/> that does not collide with an existing file,
        /// appending " (2)", " (3)", ... the way Explorer does.
        /// </summary>
        public static string MakeUnique(string folder, string fileName, Func<string, bool> exists)
        {
            ArgumentNullException.ThrowIfNull(exists);
            var candidate = Path.Combine(folder, fileName);
            if (!exists(candidate))
            {
                return candidate;
            }

            var stem = Path.GetFileNameWithoutExtension(fileName);
            var ext = Path.GetExtension(fileName);
            for (var i = 2; ; i++)
            {
                candidate = Path.Combine(folder, $"{stem} ({i}){ext}");
                if (!exists(candidate))
                {
                    return candidate;
                }
            }
        }

        private string Build(string prefix, string extension)
        {
            if (!extension.StartsWith('.'))
            {
                extension = "." + extension;
            }

            return $"{prefix} {_clock.Now.ToString(TimestampFormat, CultureInfo.InvariantCulture)}{extension}";
        }
    }
}
