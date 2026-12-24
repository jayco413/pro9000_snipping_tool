using System.Text.Json;
using System.Text.Json.Serialization;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// JSON round-tripping for <see cref="AppSettings"/>. Unknown or corrupt content falls back to defaults so a
    /// damaged settings file never stops the app from starting.
    /// </summary>
    public static class SettingsSerializer
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
        };

        public static string Serialize(AppSettings settings) => JsonSerializer.Serialize(settings, Options);

        public static AppSettings Deserialize(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new AppSettings();
            }

            try
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();
                settings.BorderThickness = Math.Clamp(settings.BorderThickness, 1, 20);
                settings.LastDelaySeconds = DelayOptions.Normalize(settings.LastDelaySeconds);
                if (!VideoSizePlanner.IsValidMegabytes(settings.CompressTargetMegabytes))
                {
                    settings.CompressTargetMegabytes = VideoSizeDefaults.TargetMegabytes;
                }
                return settings;
            }
            catch (JsonException)
            {
                return new AppSettings();
            }
        }
    }
}
