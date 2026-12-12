using System.Globalization;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Tab and window titles. A tab shows its file name once it has one; otherwise the kind of capture and its time.
    /// </summary>
    public static class TabTitleFormatter
    {
        public const string AppName = "Snipping Tool Pro 9000";

        public static string Title(DocumentKind kind, string? filePath, DateTime createdAt, string? detail = null, IFormatProvider? culture = null)
        {
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                return Path.GetFileName(filePath);
            }

            var time = createdAt.ToString("t", culture ?? CultureInfo.CurrentCulture);
            return kind switch
            {
                DocumentKind.Picture => $"Snip {time}",
                DocumentKind.Video => $"Recording {time}",
                DocumentKind.Text => $"Text {time}",
                DocumentKind.Color => string.IsNullOrWhiteSpace(detail) ? $"Color {time}" : detail,
                _ => "New tab",
            };
        }

        public static string WindowTitle(string? tabTitle) =>
            string.IsNullOrWhiteSpace(tabTitle) ? AppName : $"{tabTitle} - {AppName}";
    }
}
