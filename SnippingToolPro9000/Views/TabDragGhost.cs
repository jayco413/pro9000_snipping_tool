using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Windowing;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// The floating preview that follows the pointer while a tab is dragged out of its window. It is click-through, so
    /// the window under the pointer can still be found when the tab is dropped.
    /// </summary>
    public sealed class TabDragGhost : Window
    {
        private const double GhostWidth = 220;
        private const double GhostHeight = 40;

        public TabDragGhost(string title, string glyph)
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            Width = GhostWidth;
            Height = GhostHeight;
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(new TextBlock { Text = glyph, FontFamily = (FontFamily)Application.Current.FindResource("IconFont"), FontSize = 12, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new TextBlock { Text = title, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = GhostWidth - 50, VerticalAlignment = VerticalAlignment.Center });
            var card = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(12, 0, 12, 0), Child = row, Opacity = 0.92 };
            card.SetResourceReference(Border.BackgroundProperty, "SolidBackgroundFillColorBaseBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "SurfaceStrokeColorDefaultBrush");
            row.SetResourceReference(TextElement.ForegroundProperty, "TextFillColorPrimaryBrush");
            Content = card;
            SourceInitialized += (_, _) => WindowPlacement.MakeClickThrough(new WindowInteropHelper(this).Handle);
        }

        /// <summary>Places the preview just below and right of the pointer, in physical pixels.</summary>
        public void MoveTo(PixelPoint pointer)
        {
            if (!IsVisible)
            {
                Show();
            }

            var dpi = VisualTreeHelper.GetDpi(this);
            var bounds = new PixelRect(
                pointer.X - (int)(24 * dpi.DpiScaleX),
                pointer.Y + (int)(8 * dpi.DpiScaleY),
                (int)(GhostWidth * dpi.DpiScaleX),
                (int)(GhostHeight * dpi.DpiScaleY));
            WindowPlacement.SetBounds(new WindowInteropHelper(this).Handle, bounds);
        }
    }
}
