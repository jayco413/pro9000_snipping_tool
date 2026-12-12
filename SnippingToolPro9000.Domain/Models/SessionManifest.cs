namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// The windows and tabs saved when the app closes, restored the next time a window opens
    /// ("continue previous session").
    /// </summary>
    public sealed class SessionManifest
    {
        public const int CurrentVersion = 1;

        public int Version { get; set; } = CurrentVersion;

        public List<SessionWindow> Windows { get; set; } = new();

        public bool IsEmpty => Windows.Count == 0;
    }
}
