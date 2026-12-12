namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// One way of writing a picked color, shown as a labeled, copyable row in a color tab.
    /// </summary>
    /// <param name="Label">What the notation is, such as "HEX" or "CMYK".</param>
    /// <param name="Value">The color written in that notation.</param>
    public sealed record ColorNotation(string Label, string Value);
}
