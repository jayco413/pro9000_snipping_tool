using System.Text.Json;
using System.Text.Json.Serialization;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// JSON round-tripping for <see cref="SessionManifest"/>. A damaged or newer-format session is treated as empty so
    /// it can never stop a window from opening.
    /// </summary>
    public static class SessionSerializer
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
        };

        public static string Serialize(SessionManifest manifest) => JsonSerializer.Serialize(manifest, Options);

        public static SessionManifest Deserialize(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new SessionManifest();
            }

            try
            {
                var manifest = JsonSerializer.Deserialize<SessionManifest>(json, Options);
                if (manifest == null || manifest.Version > SessionManifest.CurrentVersion)
                {
                    return new SessionManifest();
                }

                manifest.Windows = (manifest.Windows ?? new()).Where(w => w?.Tabs is { Count: > 0 }).ToList();
                foreach (var window in manifest.Windows)
                {
                    window.Tabs = window.Tabs.Where(t => t != null).ToList();
                    foreach (var tab in window.Tabs)
                    {
                        tab.Shapes = tab.Shapes?.Where(s => s != null).ToList() ?? new();
                    }

                    window.ActiveIndex = Math.Clamp(window.ActiveIndex, 0, window.Tabs.Count - 1);
                    if (!IsUsableSize(window.Width) || !IsUsableSize(window.Height))
                    {
                        // A window can't be given a zero, negative or infinite size; let it open at its default size.
                        window.Width = SessionWindow.DefaultWidth;
                        window.Height = SessionWindow.DefaultHeight;
                    }

                    if (!double.IsFinite(window.Left) || !double.IsFinite(window.Top))
                    {
                        window.Left = 0;
                        window.Top = 0;
                    }
                }

                return manifest;
            }
            catch (JsonException)
            {
                return new SessionManifest();
            }
        }

        private static bool IsUsableSize(double value) => double.IsFinite(value) && value >= 1;
    }
}
