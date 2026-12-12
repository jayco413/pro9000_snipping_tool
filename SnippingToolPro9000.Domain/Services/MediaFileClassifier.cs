namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Decides whether an opened file goes to the image editor or the video player.
    /// </summary>
    public static class MediaFileClassifier
    {
        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".jfif", ".ico", ".heic", ".webp",
        };

        private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".m4v", ".mov", ".wmv", ".avi",
        };

        public static bool IsImage(string path) => ImageExtensions.Contains(Path.GetExtension(path));

        public static bool IsVideo(string path) => VideoExtensions.Contains(Path.GetExtension(path));

        public static string OpenFileFilter =>
            "Images and videos|" + string.Join(';', ImageExtensions.Concat(VideoExtensions).Select(e => "*" + e)) +
            "|Images|" + string.Join(';', ImageExtensions.Select(e => "*" + e)) +
            "|Videos|" + string.Join(';', VideoExtensions.Select(e => "*" + e));
    }
}
