namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// What an editor tab holds. A new tab starts <see cref="Empty"/> and takes the kind of the first capture or file
    /// loaded into it.
    /// </summary>
    public enum DocumentKind
    {
        Empty,
        Picture,
        Video,
        Text,
        Color,
    }
}
