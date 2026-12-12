using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Builds popup menus. A context menu inherits its font from its placement target, and most of our toolbar buttons
    /// use the icon font, which turned every menu item into boxes; menus made here always use the normal UI font.
    /// </summary>
    public static class MenuFactory
    {
        public static ContextMenu Create(UIElement target, PlacementMode placement = PlacementMode.Bottom)
        {
            var menu = new ContextMenu { PlacementTarget = target, Placement = placement };
            menu.SetValue(TextElement.FontFamilyProperty, SystemFonts.MessageFontFamily);
            menu.SetValue(TextElement.FontSizeProperty, 14.0);
            return menu;
        }

        public static MenuItem Item(string header, Action action, string? gesture = null, bool enabled = true)
        {
            var item = new MenuItem { Header = header, InputGestureText = gesture ?? string.Empty, IsEnabled = enabled };
            item.Click += (_, _) => action();
            return item;
        }
    }
}
