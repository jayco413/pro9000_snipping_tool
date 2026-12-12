using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Editor;
using SnippingToolPro9000.Views;

namespace SnippingToolPro9000.Documents
{
    /// <summary>
    /// One editor tab: a picture, video, text or color capture (or nothing yet), with the views that show it and the
    /// state that travels with it when the tab moves between windows.
    /// </summary>
    public sealed class SnipDocument : INotifyPropertyChanged
    {
        private readonly IClock _clock;
        private DocumentKind _kind;
        private string? _filePath;
        private bool _isActive;
        private bool _restoredDirty;
        private bool _videoIsUnsaved;
        private bool _textEdited;
        private bool _loadingText;
        private string _status = string.Empty;
        private bool _textBadgeVisible;

        public SnipDocument(IClock clock)
        {
            _clock = clock;
            CreatedAt = clock.Now;
            Surface = new EditorSurface { Visibility = Visibility.Collapsed };
            Video = new VideoPlayerView { Visibility = Visibility.Collapsed };
            TextView = new TextResultView { Visibility = Visibility.Collapsed };
            ColorView = new ColorResultView { Visibility = Visibility.Collapsed };
            Surface.History.Changed += (_, _) => OnPropertyChanged(nameof(IsDirty));
            TextView.TextChanged += OnTextEdited;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public DateTime CreatedAt { get; private set; }

        public EditorSurface Surface { get; }

        public VideoPlayerView Video { get; }

        public TextResultView TextView { get; }

        public ColorResultView ColorView { get; }

        /// <summary>The views this tab can show, in the order they are stacked in a window.</summary>
        public IReadOnlyList<UIElement> Views => new UIElement[] { Surface, Video, TextView, ColorView };

        public DocumentKind Kind
        {
            get => _kind;
            private set
            {
                _kind = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IconGlyph));
                OnTitleChanged();
            }
        }

        public bool IsEmpty => Kind == DocumentKind.Empty;

        /// <summary>Where the content was opened from or last saved to.</summary>
        public string? FilePath
        {
            get => _filePath;
            private set
            {
                _filePath = value;
                OnTitleChanged();
            }
        }

        /// <summary>The recording being shown (a temp file until it is saved, unless it was auto-saved).</summary>
        public string? VideoPath { get; private set; }

        public bool VideoIsUnsaved
        {
            get => _videoIsUnsaved;
            private set
            {
                _videoIsUnsaved = value;
                OnPropertyChanged(nameof(IsDirty));
            }
        }

        public Color? PickedColor => ColorView.Color;

        public string Title => TabTitleFormatter.Title(
            Kind,
            FilePath,
            CreatedAt,
            PickedColor is { } c ? ColorFormatter.ToHex(c.R, c.G, c.B) : null);

        public string ToolTip => FilePath ?? Title;

        /// <summary>Segoe Fluent Icons glyph for the tab.</summary>
        public string IconGlyph => Kind switch
        {
            DocumentKind.Picture => "",
            DocumentKind.Video => "",
            DocumentKind.Text => "",
            DocumentKind.Color => "",
            _ => "",
        };

        /// <summary>True when the tab has changes that closing it would lose (drives the dot on the tab).</summary>
        public bool IsDirty => Kind switch
        {
            DocumentKind.Picture => Surface.History.IsDirty || _restoredDirty,
            DocumentKind.Video => VideoIsUnsaved,
            DocumentKind.Text => _textEdited,
            _ => false,
        };

        public bool IsActive
        {
            get => _isActive;
            set
            {
                if (_isActive != value)
                {
                    _isActive = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>Status-bar text for this tab.</summary>
        public string Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
            }
        }

        /// <summary>Discards OCR results that finish after the image changed.</summary>
        public int OcrGeneration { get; set; }

        public bool TextBadgeVisible
        {
            get => _textBadgeVisible;
            set
            {
                _textBadgeVisible = value;
                OnPropertyChanged();
            }
        }

        /// <summary>Set once the tab is closed, so late async work (OCR, trim) leaves it alone.</summary>
        public bool IsClosed { get; private set; }

        public void LoadImage(BitmapSource image, string? filePath)
        {
            ReleaseVideo();
            Surface.Load(image);
            _restoredDirty = false;
            TextBadgeVisible = false;
            OcrGeneration++;
            Reset(DocumentKind.Picture, filePath);
        }

        /// <summary>Rebuilds a picture tab from a saved session.</summary>
        public void RestoreImage(BitmapSource image, StrokeCollection? ink, IReadOnlyList<ShapeSpec> shapes, Rect? crop, string? filePath, bool dirty)
        {
            ReleaseVideo();
            Surface.Restore(image, ink, shapes, crop);
            _restoredDirty = dirty;
            Reset(DocumentKind.Picture, filePath);
        }

        public void LoadVideo(string path, bool unsaved)
        {
            ReleaseVideo();
            VideoPath = path;
            VideoIsUnsaved = unsaved;
            Video.Load(path);
            Reset(DocumentKind.Video, unsaved ? null : path);
        }

        /// <param name="edited">True when restoring text the user had changed and not saved.</param>
        public void LoadText(string text, string? filePath = null, bool edited = false)
        {
            ReleaseVideo();
            _loadingText = true;
            try
            {
                TextView.Text = text;
            }
            finally
            {
                _loadingText = false;
            }

            _textEdited = edited;
            Reset(DocumentKind.Text, filePath);
        }

        /// <summary>Shows an unsaved recording again after a failed session save let go of it.</summary>
        public void ReattachUnsavedVideo(string path)
        {
            var createdAt = CreatedAt;
            LoadVideo(path, unsaved: true);
            RestoreCreatedAt(createdAt);
        }

        public void LoadColor(Color color)
        {
            ReleaseVideo();
            ColorView.Show(color);
            Reset(DocumentKind.Color, null);
        }

        /// <summary>Records a successful save (or Save as) to <paramref name="path"/>.</summary>
        public void MarkSaved(string path)
        {
            if (Kind == DocumentKind.Picture)
            {
                _restoredDirty = false;
                Surface.History.MarkSaved();
            }

            if (Kind == DocumentKind.Video)
            {
                VideoIsUnsaved = false;
            }

            _textEdited = false;

            FilePath = path;
            OnPropertyChanged(nameof(IsDirty));
        }

        /// <summary>Releases the recording file so it can be trimmed over, moved or deleted.</summary>
        public void ReleaseVideo()
        {
            if (VideoPath != null)
            {
                Video.Unload();
                VideoPath = null;
                VideoIsUnsaved = false;
            }
        }

        public void Close()
        {
            IsClosed = true;
            ReleaseVideo();
        }

        /// <summary>Keeps the original capture time when a tab is restored from a saved session.</summary>
        public void RestoreCreatedAt(DateTime createdAt)
        {
            CreatedAt = createdAt;
            OnTitleChanged();
        }

        /// <summary>The tab title; also what screen readers announce for the tab.</summary>
        public override string ToString() => Title;

        private void Reset(DocumentKind kind, string? filePath)
        {
            CreatedAt = _clock.Now;
            _filePath = filePath;
            Kind = kind;
            OnPropertyChanged(nameof(IsDirty));
        }

        private void OnTextEdited(object? sender, EventArgs e)
        {
            if (!_loadingText && Kind == DocumentKind.Text && !_textEdited)
            {
                _textEdited = true;
                OnPropertyChanged(nameof(IsDirty));
            }
        }

        private void OnTitleChanged()
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(ToolTip));
        }

        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
