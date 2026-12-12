namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// Deployment configuration from appsettings*.json (as opposed to per-user <see cref="AppSettings"/>).
    /// </summary>
    public sealed class AppConfiguration
    {
        public HotkeyConfiguration Hotkeys { get; set; } = new();

        public string FeedbackUrl { get; set; } = "https://github.com/jayco413/pro9000_snipping_tool/issues";
    }
}
