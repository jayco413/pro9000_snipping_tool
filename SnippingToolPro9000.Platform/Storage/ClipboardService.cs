using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Platform.Imaging;

namespace SnippingToolPro9000.Platform.Storage
{
    /// <summary>
    /// Clipboard writes with retries, because another process briefly holding the clipboard is common.
    /// </summary>
    public sealed class ClipboardService
    {
        private readonly ImageFileWriter _writer = new();

        /// <summary>
        /// Puts the image on the clipboard as a bitmap and as PNG (PNG keeps transparency for apps that read it).
        /// </summary>
        public void SetImage(BitmapSource image)
        {
            var data = new DataObject();
            data.SetImage(image);
            data.SetData("PNG", new MemoryStream(_writer.EncodePng(image)), false);
            Set(data);
        }

        public void SetText(string text) => Set(new DataObject(DataFormats.UnicodeText, text));

        public void SetFile(string path)
        {
            var data = new DataObject();
            data.SetFileDropList(new StringCollection { path });
            Set(data);
        }

        private static void Set(DataObject data)
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    Clipboard.SetDataObject(data, true);
                    return;
                }
                catch (COMException) when (attempt < 5)
                {
                    Thread.Sleep(50);
                }
            }
        }
    }
}
