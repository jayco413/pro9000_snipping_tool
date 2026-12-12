namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// What to do with one keyboard event: whether to hide it from Windows, and which capture (if any) it starts.
    /// </summary>
    public readonly record struct KeyDecision(bool Swallow, ScreenshotKeyAction Action)
    {
        public static KeyDecision PassThrough => new(false, ScreenshotKeyAction.None);
    }
}
