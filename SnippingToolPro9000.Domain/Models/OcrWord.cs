namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// One recognized word with its bounds in image pixels. <see cref="LineIndex"/> groups words into lines in reading order.
    /// </summary>
    public sealed record OcrWord(string Text, PixelRect Bounds, int LineIndex);
}
