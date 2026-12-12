namespace SnippingToolPro9000.Domain.Models
{
    /// <summary>
    /// One saved tab. File names are relative to the session folder; <see cref="FilePath"/> and a saved
    /// <see cref="VideoPath"/> are absolute paths the user chose.
    /// </summary>
    public sealed class SessionTab
    {
        public DocumentKind Kind { get; set; }

        /// <summary>Where the tab's content was last opened from or saved to, if anywhere.</summary>
        public string? FilePath { get; set; }

        public bool IsDirty { get; set; }

        public DateTime CreatedAt { get; set; }

        /// <summary>Picture: the unedited base image (PNG) in the session folder.</summary>
        public string? ImageFile { get; set; }

        /// <summary>Picture: pen and highlighter strokes (ink serialized format) in the session folder.</summary>
        public string? InkFile { get; set; }

        public List<ShapeSpec> Shapes { get; set; } = new();

        /// <summary>Picture: the crop rectangle in image pixels, or null for the whole image.</summary>
        public double[]? Crop { get; set; }

        /// <summary>Video: an absolute path when the recording is saved, otherwise a file in the session folder.</summary>
        public string? VideoPath { get; set; }

        public bool VideoInSession { get; set; }

        public string? Text { get; set; }

        /// <summary>Color: #RRGGBB.</summary>
        public string? Color { get; set; }
    }
}
