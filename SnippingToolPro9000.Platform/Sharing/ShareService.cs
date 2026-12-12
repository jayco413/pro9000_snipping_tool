using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace SnippingToolPro9000.Platform.Sharing
{
    /// <summary>
    /// Opens the Windows share sheet for a file, anchored to a desktop window.
    /// </summary>
    public sealed class ShareService
    {
        private readonly HashSet<IntPtr> _subscribed = new();
        private readonly Dictionary<IntPtr, (string Path, string Title)> _pending = new();

        public void ShareFile(IntPtr hwnd, string path, string title)
        {
            // The handler is registered once per window, so it must read the latest request rather than capture it.
            _pending[hwnd] = (path, title);
            if (_subscribed.Add(hwnd))
            {
                var manager = DataTransferManagerInterop.GetForWindow(hwnd);
                manager.DataRequested += async (_, args) =>
                {
                    if (!_pending.TryGetValue(hwnd, out var request))
                    {
                        return;
                    }

                    var deferral = args.Request.GetDeferral();
                    try
                    {
                        args.Request.Data.Properties.Title = request.Title;
                        var item = await StorageFile.GetFileFromPathAsync(request.Path);
                        args.Request.Data.SetStorageItems(new IStorageItem[] { item });
                    }
                    finally
                    {
                        deferral.Complete();
                    }
                };
            }

            DataTransferManagerInterop.ShowShareUIForWindow(hwnd);
        }
    }
}
