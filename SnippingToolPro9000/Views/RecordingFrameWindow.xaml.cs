using System.Windows;
using System.Windows.Interop;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Windowing;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// Click-through outline drawn just outside the recording area. It is excluded from capture so it never appears in the video.
    /// </summary>
    public partial class RecordingFrameWindow : Window
    {
        private const int FramePixels = 3;
        private PixelRect _bounds;

        public RecordingFrameWindow(PixelRect region)
        {
            InitializeComponent();
            _bounds = RecordingLayout.Outline(region, FramePixels);
            Left = _bounds.X;
            Top = _bounds.Y;
            SourceInitialized += (_, _) =>
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                WindowPlacement.MakeClickThrough(hwnd);
                CaptureExclusion.Exclude(hwnd);
                WindowPlacement.SetBounds(hwnd, _bounds);
            };
            DpiChanged += (_, _) => WindowPlacement.SetBounds(new WindowInteropHelper(this).Handle, _bounds);
        }

        /// <summary>Moves the outline to surround <paramref name="region"/>.</summary>
        public void SetRegion(PixelRect region)
        {
            _bounds = RecordingLayout.Outline(region, FramePixels);
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                WindowPlacement.SetBounds(hwnd, _bounds);
            }
        }

        public void SetPaused(bool paused) =>
            Frame.BorderBrush = paused ? System.Windows.Media.Brushes.Orange : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xE8, 0x11, 0x23));
    }
}
