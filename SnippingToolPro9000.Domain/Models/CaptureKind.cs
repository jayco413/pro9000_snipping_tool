namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// The kind of capture the main window's New button starts. Each produces a different kind of tab.
    /// </summary>
    public enum CaptureKind
    {
        Screenshot,
        Recording,
        Text,
        Color,
    }
}
