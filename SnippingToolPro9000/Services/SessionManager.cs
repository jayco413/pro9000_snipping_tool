using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Documents;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Capture;
using SnippingToolPro9000.Platform.Storage;
using SnippingToolPro9000.Views;

namespace SnippingToolPro9000.Services
{
    /// <summary>
    /// Saves every open tab when the app or its last window closes and rebuilds them the next time a window opens,
    /// like Notepad's "continue previous session". Pictures keep their markup (ink, shapes and crop) but not their undo
    /// history. Unsaved recordings move into the session folder so temp cleanup cannot delete them.
    /// </summary>
    public sealed class SessionManager
    {
        private readonly SessionStore _store;
        private readonly IClock _clock;

        public SessionManager(SessionStore store, IClock clock)
        {
            _store = store;
            _clock = clock;
        }

        public bool HasSession => _store.HasSession;

        public void Clear() => _store.Clear();

        /// <summary>
        /// Writes the windows and their tabs. Unsaved recordings move into the session; if any part of the save fails
        /// they are moved back and shown again before the exception is rethrown, so nothing is lost.
        /// </summary>
        public void Save(IReadOnlyList<EditorWindow> windows)
        {
            var moved = new List<(SnipDocument Doc, string From, string To)>();
            try
            {
                Write(windows, moved);
            }
            catch
            {
                RollBack(moved);
                throw;
            }
        }

        private void Write(IReadOnlyList<EditorWindow> windows, List<(SnipDocument Doc, string From, string To)> moved)
        {
            var folder = _store.BeginWrite();
            var manifest = new SessionManifest();
            var fileNumber = 0;
            foreach (var window in windows)
            {
                var saved = new SessionWindow
                {
                    Left = window.RestoreBounds.Left,
                    Top = window.RestoreBounds.Top,
                    Width = window.RestoreBounds.Width,
                    Height = window.RestoreBounds.Height,
                    Maximized = window.WindowState == WindowState.Maximized,
                };
                foreach (var doc in window.Documents)
                {
                    if (doc == window.ActiveDocument)
                    {
                        saved.ActiveIndex = saved.Tabs.Count;
                    }

                    if (SaveTab(doc, folder, ++fileNumber, moved) is { } tab)
                    {
                        saved.Tabs.Add(tab);
                    }
                }

                if (saved.Tabs.Count > 0)
                {
                    manifest.Windows.Add(saved);
                }
            }

            if (manifest.IsEmpty)
            {
                _store.Clear();
                return;
            }

            _store.Commit(manifest);
        }

        /// <summary>
        /// Rebuilds the saved tabs. Tabs whose files have gone missing are skipped. The session itself is kept until the
        /// next save replaces it or the last window closes without keeping one, so a crash in between loses nothing.
        /// </summary>
        public IReadOnlyList<(SessionWindow Window, IReadOnlyList<SnipDocument> Documents)> Restore()
        {
            var manifest = _store.Load();
            var result = new List<(SessionWindow, IReadOnlyList<SnipDocument>)>();
            foreach (var window in manifest.Windows)
            {
                var docs = new List<SnipDocument>();
                foreach (var tab in window.Tabs)
                {
                    try
                    {
                        if (RestoreTab(tab) is { } doc)
                        {
                            docs.Add(doc);
                        }
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException or ArgumentException)
                    {
                        // One damaged tab must not cost the user the rest of the session.
                    }
                }

                if (docs.Count > 0)
                {
                    result.Add((window, docs));
                }
            }

            return result;
        }

        private static SessionTab? SaveTab(SnipDocument doc, string folder, int number, List<(SnipDocument Doc, string From, string To)> moved)
        {
            var tab = new SessionTab { Kind = doc.Kind, FilePath = doc.FilePath, IsDirty = doc.IsDirty, CreatedAt = doc.CreatedAt };
            switch (doc.Kind)
            {
                case DocumentKind.Picture when doc.Surface.Image is { } image:
                    tab.ImageFile = $"{number}.png";
                    using (var stream = File.Create(Path.Combine(folder, tab.ImageFile)))
                    {
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(image));
                        encoder.Save(stream);
                    }

                    if (doc.Surface.InkStrokes.Count > 0)
                    {
                        tab.InkFile = $"{number}.isf";
                        using var ink = File.Create(Path.Combine(folder, tab.InkFile));
                        doc.Surface.InkStrokes.Save(ink);
                    }

                    tab.Shapes = doc.Surface.ShapeLayer.Specs.ToList();
                    var crop = doc.Surface.CropRect;
                    tab.Crop = new[] { crop.X, crop.Y, crop.Width, crop.Height };
                    return tab;
                case DocumentKind.Video when doc.VideoIsUnsaved && doc.VideoPath is { } temp:
                    // The player holds the file open; it has to let go before the file can move.
                    doc.ReleaseVideo();
                    tab.VideoPath = $"{number}{Path.GetExtension(temp)}";
                    tab.VideoInSession = true;
                    tab.FilePath = null;
                    var destination = Path.Combine(folder, tab.VideoPath);
                    moved.Add((doc, temp, destination));
                    MoveOrCopy(temp, destination);
                    return tab;
                case DocumentKind.Video when (doc.FilePath ?? doc.VideoPath) is { } saved:
                    tab.VideoPath = saved;
                    return tab;
                case DocumentKind.Text:
                    tab.Text = doc.TextView.Text;
                    return tab;
                case DocumentKind.Color when doc.PickedColor is { } color:
                    tab.Color = ColorFormatter.ToHex(color.R, color.G, color.B);
                    return tab;
                case DocumentKind.Empty:
                    return tab;
                default:
                    return null;
            }
        }

        private SnipDocument? RestoreTab(SessionTab tab)
        {
            var doc = new SnipDocument(_clock);
            switch (tab.Kind)
            {
                case DocumentKind.Picture when tab.ImageFile != null && File.Exists(_store.PathOf(tab.ImageFile)):
                    var image = ImageNormalizer.LoadFile(_store.PathOf(tab.ImageFile));
                    StrokeCollection? ink = null;
                    if (tab.InkFile != null && File.Exists(_store.PathOf(tab.InkFile)))
                    {
                        using var stream = File.OpenRead(_store.PathOf(tab.InkFile));
                        ink = new StrokeCollection(stream);
                    }

                    Rect? crop = tab.Crop is { Length: 4 } c ? new Rect(c[0], c[1], c[2], c[3]) : null;
                    doc.RestoreImage(image, ink, tab.Shapes, crop, tab.FilePath, tab.IsDirty);
                    break;
                case DocumentKind.Video when tab.VideoInSession && tab.VideoPath != null && File.Exists(_store.PathOf(tab.VideoPath)):
                    // A copy in temp, where unsaved recordings live; the session keeps its own until it is replaced.
                    // A copy keeps the original write time, and temp cleanup goes by age, so it is marked as new.
                    var temp = DefaultFolders.NewTempFile(Path.GetFileName(tab.VideoPath));
                    File.Copy(_store.PathOf(tab.VideoPath), temp, overwrite: true);
                    File.SetLastWriteTimeUtc(temp, DateTime.UtcNow);
                    doc.LoadVideo(temp, unsaved: true);
                    break;
                case DocumentKind.Video when !tab.VideoInSession && tab.VideoPath != null && File.Exists(tab.VideoPath):
                    doc.LoadVideo(tab.VideoPath, unsaved: false);
                    break;
                case DocumentKind.Text:
                    doc.LoadText(tab.Text ?? string.Empty, tab.FilePath, tab.IsDirty);
                    break;
                case DocumentKind.Color when ColorFormatter.TryParseHex(tab.Color, out _, out var r, out var g, out var b):
                    doc.LoadColor(Color.FromRgb(r, g, b));
                    break;
                case DocumentKind.Empty:
                    break;
                default:
                    return null;
            }

            doc.RestoreCreatedAt(tab.CreatedAt);
            return doc;
        }

        private static void RollBack(List<(SnipDocument Doc, string From, string To)> moved)
        {
            foreach (var (doc, from, to) in moved)
            {
                var path = from;
                try
                {
                    if (File.Exists(from))
                    {
                        // The move fell back to a copy (or failed part-way): the original is intact, so drop the copy.
                        File.Delete(to);
                    }
                    else if (File.Exists(to))
                    {
                        MoveOrCopy(to, from);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    if (!File.Exists(from))
                    {
                        // Leave the file where it is and show it from there; it is still the user's only copy.
                        path = to;
                    }
                }

                if (File.Exists(path))
                {
                    doc.ReattachUnsavedVideo(path);
                }
            }
        }

        private static void MoveOrCopy(string source, string destination)
        {
            try
            {
                File.Move(source, destination, overwrite: true);
            }
            catch (IOException)
            {
                // Another process (a share target, the clipboard) may still have it open: keep a copy instead.
                File.Copy(source, destination, overwrite: true);
            }
        }
    }
}
