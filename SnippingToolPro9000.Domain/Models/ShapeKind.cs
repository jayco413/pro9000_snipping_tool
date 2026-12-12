namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// The shapes offered by the editor's Shapes tool.
    /// </summary>
    public enum ShapeKind
    {
        Rectangle,
        Ellipse,
        Line,
        Arrow,

        /// <summary>An emoji placed as a movable, resizable glyph.</summary>
        Emoji,

        /// <summary>An opaque box added by Quick Redact.</summary>
        Redaction,
    }
}
