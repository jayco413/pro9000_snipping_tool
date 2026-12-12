namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// What a screenshot key press claimed from Windows should do.
    /// </summary>
    public enum ScreenshotKeyAction
    {
        /// <summary>Not ours: Windows (or the app with focus) gets the key.</summary>
        None,
        Snip,
        Record,
    }
}
