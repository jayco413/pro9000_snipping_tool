using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Editor;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// A color tab's content: a large swatch, every notation for the color with a copy button, tints and shades, and
    /// the complementary color.
    /// </summary>
    public partial class ColorResultView : UserControl
    {
        public ColorResultView()
        {
            InitializeComponent();
        }

        /// <summary>Raised with the text to put on the clipboard when a copy button is pressed.</summary>
        public event EventHandler<string>? CopyRequested;

        public Color? Color { get; private set; }

        public void Show(Color color)
        {
            Color = color;
            Swatch.Background = new SolidColorBrush(color);
            HexText.Text = ColorFormatter.ToHex(color.R, color.G, color.B);
            NameText.Text = NamedColors.ExactName(color.R, color.G, color.B) ?? $"Nearest named color: {NamedColors.Nearest(color.R, color.G, color.B)}";
            Notations.ItemsSource = ColorDescriber.Describe(color.R, color.G, color.B);

            Palette.Children.Clear();
            foreach (var hex in ColorDescriber.TintsAndShades(color.R, color.G, color.B))
            {
                var chip = new Button
                {
                    Width = 26,
                    Height = 26,
                    Margin = new Thickness(0, 0, 2, 0),
                    Padding = new Thickness(0),
                    Background = BrushFactory.ToBrush(hex),
                    BorderThickness = new Thickness(1),
                    ToolTip = $"{hex} (select to copy)",
                    Template = ChipTemplate(),
                };
                chip.Click += (_, _) => CopyRequested?.Invoke(this, hex);
                Palette.Children.Add(chip);
            }

            var complement = ColorDescriber.Complement(color.R, color.G, color.B);
            ComplementSwatch.Background = BrushFactory.ToBrush(complement);
            ComplementText.Text = complement;
        }

        private static ControlTemplate ChipTemplate()
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
            border.SetValue(Border.BorderBrushProperty, new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x40, 0x80, 0x80, 0x80)));
            border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
            return new ControlTemplate(typeof(Button)) { VisualTree = border };
        }

        private void OnCopyRow(object sender, RoutedEventArgs e)
        {
            if (((FrameworkElement)sender).Tag is string value)
            {
                CopyRequested?.Invoke(this, value);
            }
        }

        private void OnComplement(object sender, RoutedEventArgs e) => CopyRequested?.Invoke(this, ComplementText.Text);
    }
}
