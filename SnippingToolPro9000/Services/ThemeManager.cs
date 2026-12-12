using System.Windows;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Services
{
    /// <summary>
    /// Applies the WPF Fluent (Windows 11) theme in light, dark or system mode.
    /// </summary>
    public static class ThemeManager
    {
        public static void Apply(AppTheme theme)
        {
            // NOTE: ThemeMode is marked experimental (WPF0001) in .NET 10 but is the supported way to get Fluent styling.
#pragma warning disable WPF0001
            Application.Current.ThemeMode = theme switch
            {
                AppTheme.Light => ThemeMode.Light,
                AppTheme.Dark => ThemeMode.Dark,
                _ => ThemeMode.System,
            };
#pragma warning restore WPF0001
        }
    }
}
