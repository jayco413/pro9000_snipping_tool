namespace SnippingToolPro9000.Platform.Storage
{
    /// <summary>
    /// Default auto-save folders (Pictures\Screenshots and Videos\Screen Recordings).
    /// </summary>
    public static class DefaultFolders
    {
        public static string Screenshots => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");

        public static string Recordings => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Screen Recordings");

        public static string Temp
        {
            get
            {
                var path = Path.Combine(Path.GetTempPath(), "SnippingToolPro9000");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// A path for a new temp file in its own folder, so the readable name shown to share targets and Paint is kept
        /// while two files made in the same second never overwrite each other.
        /// </summary>
        public static string NewTempFile(string fileName)
        {
            var folder = Path.Combine(Temp, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, fileName);
        }

        /// <summary>
        /// Deletes temp files and folders last written before <paramref name="cutoffUtc"/>. Recent ones are kept because
        /// the clipboard, a share target or Paint may still be reading them. Cleanup is housekeeping, so it never throws
        /// for file-system problems.
        /// </summary>
        public static void CleanTemp(DateTime cutoffUtc)
        {
            try
            {
                foreach (var entry in new DirectoryInfo(Temp).EnumerateFileSystemInfos())
                {
                    if (entry.LastWriteTimeUtc < cutoffUtc)
                    {
                        TryDelete(entry);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The temp folder itself is unavailable; try again next start.
            }
        }

        private static void TryDelete(FileSystemInfo entry)
        {
            try
            {
                if (entry is DirectoryInfo directory)
                {
                    directory.Delete(recursive: true);
                }
                else
                {
                    entry.Delete();
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // In use or protected: try again next start.
            }
        }
    }
}
