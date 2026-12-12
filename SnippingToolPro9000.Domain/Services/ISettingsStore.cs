using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Loads and persists <see cref="AppSettings"/>.
    /// </summary>
    public interface ISettingsStore
    {
        AppSettings Load();

        /// <summary>True when the last <see cref="Load"/> couldn't read existing settings and returned the defaults.</summary>
        bool LastLoadFailed { get; }

        void Save(AppSettings settings);
    }
}
