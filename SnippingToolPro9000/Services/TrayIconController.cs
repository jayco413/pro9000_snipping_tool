using System.Windows;
using Forms = System.Windows.Forms;

namespace SnippingToolPro9000.Services
{
    /// <summary>
    /// Notification-area icon: menu for captures and exit, plus balloon notifications (shown as Windows toasts).
    /// </summary>
    public sealed class TrayIconController : IDisposable
    {
        private readonly Forms.NotifyIcon _icon;
        private Action? _balloonClick;

        public TrayIconController(AppController controller)
        {
            using var iconStream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/TrayIcon.ico")).Stream;
            _icon = new Forms.NotifyIcon
            {
                // Ask for the small-icon frame: the default picks the large-icon size, which Windows blurs down to the tray slot.
                Icon = new System.Drawing.Icon(iconStream, Forms.SystemInformation.SmallIconSize),
                Text = "Snipping Tool Pro 9000",
                Visible = true,
            };

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("New snip", null, (_, _) => controller.StartSnipFromBackground());
            menu.Items.Add("New recording", null, (_, _) => controller.StartRecordingFromBackground());
            menu.Items.Add("Text extractor", null, (_, _) => controller.StartTextExtractor());
            menu.Items.Add("Color picker", null, (_, _) => controller.StartColorPicker());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Open Snipping Tool Pro 9000", null, (_, _) => controller.OpenEditor());
            menu.Items.Add("Settings", null, (_, _) => controller.OpenSettings());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Exit", null, (_, _) => controller.Exit());
            _icon.ContextMenuStrip = menu;
            _icon.MouseClick += (_, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                {
                    controller.OpenEditor();
                }
            };
            _icon.BalloonTipClicked += (_, _) => _balloonClick?.Invoke();
        }

        public void Notify(string title, string text, Action? onClick = null)
        {
            _balloonClick = onClick;
            _icon.ShowBalloonTip(5000, title, text, Forms.ToolTipIcon.None);
        }

        public void Dispose()
        {
            _icon.Visible = false;
            _icon.Dispose();
        }
    }
}
