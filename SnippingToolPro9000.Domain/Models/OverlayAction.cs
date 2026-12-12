namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// What the capture overlay does with the user's selection.
    /// </summary>
    public enum OverlayAction
    {
        /// <summary>Capture the selection as an image.</summary>
        Snip,

        /// <summary>Run OCR on the selection and copy the text.</summary>
        TextExtractor,

        /// <summary>Pick a single pixel color and copy its value.</summary>
        ColorPicker,

        /// <summary>Select a region to record as video.</summary>
        Record,
    }
}
