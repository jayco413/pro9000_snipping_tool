namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// A span of OCR words that Quick Redact should cover.
    /// </summary>
    public sealed record SensitiveTextMatch(SensitiveTextKind Kind, string Text, IReadOnlyList<OcrWord> Words, PixelRect Bounds);
}
