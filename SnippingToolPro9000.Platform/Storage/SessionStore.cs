using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Platform.Storage
{
    /// <summary>
    /// The saved session in %LOCALAPPDATA%\SnippingToolPro9000\Session: a manifest plus the files its tabs refer to.
    /// A new session is written to a staging folder and swapped in whole, so a failed save never leaves half a session.
    /// </summary>
    public sealed class SessionStore
    {
        private const string ManifestName = "session.json";

        public SessionStore(string? folder = null)
        {
            Folder = folder ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SnippingToolPro9000", "Session");
        }

        public string Folder { get; }

        private string StagingFolder => Folder + ".new";

        public bool HasSession => File.Exists(Path.Combine(Folder, ManifestName));

        /// <summary>Loads the saved session; a missing or unreadable one is empty.</summary>
        public SessionManifest Load()
        {
            try
            {
                var path = Path.Combine(Folder, ManifestName);
                return File.Exists(path) ? SessionSerializer.Deserialize(File.ReadAllText(path)) : new SessionManifest();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new SessionManifest();
            }
        }

        /// <summary>The full path of a file the saved session refers to.</summary>
        public string PathOf(string fileName) => Path.Combine(Folder, Path.GetFileName(fileName));

        /// <summary>Starts a new session and returns the empty folder its files are written to.</summary>
        public string BeginWrite()
        {
            DeleteFolder(StagingFolder);
            Directory.CreateDirectory(StagingFolder);
            return StagingFolder;
        }

        /// <summary>Writes the manifest and replaces the previous session with the staged one.</summary>
        public void Commit(SessionManifest manifest)
        {
            ArgumentNullException.ThrowIfNull(manifest);
            File.WriteAllText(Path.Combine(StagingFolder, ManifestName), SessionSerializer.Serialize(manifest));
            DeleteFolder(Folder);
            Directory.Move(StagingFolder, Folder);
        }

        /// <summary>Forgets the saved session.</summary>
        public void Clear()
        {
            DeleteFolder(Folder);
            DeleteFolder(StagingFolder);
        }

        private static void DeleteFolder(string path)
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
    }
}
