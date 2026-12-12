using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Platform.Storage
{
    /// <summary>
    /// Stores settings as JSON in %LOCALAPPDATA%\SnippingToolPro9000\settings.json.
    /// </summary>
    public sealed class JsonFileSettingsStore : ISettingsStore
    {
        private readonly string _path;

        public JsonFileSettingsStore(string? path = null)
        {
            _path = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SnippingToolPro9000", "settings.json");
        }

        /// <summary>
        /// Loads saved settings; a missing, locked or unreadable file falls back to the defaults so the app still starts.
        /// </summary>
        public AppSettings Load()
        {
            LastLoadFailed = false;
            try
            {
                return File.Exists(_path) ? SettingsSerializer.Deserialize(File.ReadAllText(_path)) : new AppSettings();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LastLoadFailed = true;
                return new AppSettings();
            }
        }

        public bool LastLoadFailed { get; private set; }

        public void Save(AppSettings settings)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, SettingsSerializer.Serialize(settings));
            File.Move(temp, _path, overwrite: true);
        }
    }
}
