using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using SnippingToolPro9000.Documents;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Capture;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// The title-bar tab strip: tabs share the width and scroll when they no longer
    /// fit, drag to reorder, drag out to tear off or onto another window to merge, middle-click or the close button to
    /// close, and a context menu for closing several at once or moving one to a new window.
    /// </summary>
    public partial class DocumentTabStrip : UserControl
    {
        public static readonly DependencyProperty TabWidthProperty =
            DependencyProperty.Register(nameof(TabWidth), typeof(double), typeof(DocumentTabStrip), new PropertyMetadata(MaxTabWidth));

        private const double MinTabWidth = 96;
        private const double MaxTabWidth = 240;

        // Space kept free on the right of the strip so there is always somewhere to grab and drag the window.
        private const double MinDragArea = 48;

        // How far above or below the strip the pointer can go before a dragged tab detaches from it.
        private const double DetachDistance = 28;

        private readonly CursorReader _cursor = new();
        private ITabHost? _host;
        private TabList<SnipDocument>? _tabs;
        private SnipDocument? _pressed;
        private Point _pressPoint;
        private bool _dragging;
        private TabDragGhost? _ghost;

        public DocumentTabStrip()
        {
            InitializeComponent();
            SizeChanged += (_, _) => UpdateTabLayout();
        }

        public double TabWidth
        {
            get => (double)GetValue(TabWidthProperty);
            set => SetValue(TabWidthProperty, value);
        }

        public void Attach(ITabHost host, TabList<SnipDocument> tabs)
        {
            _host = host;
            _tabs = tabs;
            TabItems.ItemsSource = tabs.Items;
            ((INotifyCollectionChanged)tabs.Items).CollectionChanged += (_, _) => UpdateTabLayout();
            tabs.ActiveChanged += (_, _) => Dispatcher.BeginInvoke(BringActiveIntoView, System.Windows.Threading.DispatcherPriority.Loaded);
            UpdateTabLayout();
        }

        /// <summary>The tab slot under a screen point, for dropping a tab dragged from another window.</summary>
        public int IndexAtScreen(Point screenPoint)
        {
            var count = _tabs?.Count ?? 0;
            var local = TabItems.PointFromScreen(screenPoint);
            return local.X >= TabItems.ActualWidth ? count : TabStripLayout.InsertionIndexAt(local.X, TabWidth, count);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_pressed == null || _tabs == null || _host == null || !IsMouseCaptured)
            {
                return;
            }

            var p = e.GetPosition(this);
            if (!_dragging)
            {
                if (Math.Abs(p.X - _pressPoint.X) < SystemParameters.MinimumHorizontalDragDistance
                    && Math.Abs(p.Y - _pressPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
                {
                    return;
                }

                _dragging = true;
            }

            var inStrip = p.Y > -DetachDistance && p.Y < ActualHeight + DetachDistance;
            if (inStrip)
            {
                HideGhost();
                var from = _tabs.IndexOf(_pressed);
                var to = TabStripLayout.IndexAt(e.GetPosition(TabItems).X, TabWidth, _tabs.Count);
                if (from >= 0 && from != to)
                {
                    _host.MoveTab(from, to);
                }

                return;
            }

            _ghost ??= new TabDragGhost(_pressed.Title, _pressed.IconGlyph);
            _ghost.MoveTo(_cursor.GetPosition());
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            var document = _pressed;
            var detached = _ghost != null;
            EndDrag();
            if (document != null && detached)
            {
                _host?.DropTab(document, _cursor.GetPosition());
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (_pressed != null)
            {
                // Capture was taken away (Alt+Tab, a dialog): abandon the drag where it is.
                _pressed = null;
                _dragging = false;
                HideGhost();
            }
        }

        private static SnipDocument? DocumentOf(object sender) => (sender as FrameworkElement)?.Tag as SnipDocument;

        private void OnTabMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (DocumentOf(sender) is not { } document || _host == null)
            {
                return;
            }

            _host.ActivateTab(document);
            _pressed = document;
            _pressPoint = e.GetPosition(this);
            _dragging = false;
            CaptureMouse();
            e.Handled = true;
        }

        private void OnTabMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (DocumentOf(sender) is not { } document || _host == null)
            {
                return;
            }

            if (e.ChangedButton == MouseButton.Middle)
            {
                _host.CloseTab(document);
                e.Handled = true;
            }
            else if (e.ChangedButton == MouseButton.Right)
            {
                ShowContextMenu((FrameworkElement)sender, document);
                e.Handled = true;
            }
        }

        private void OnTabClose(object sender, RoutedEventArgs e)
        {
            if (DocumentOf(sender) is { } document)
            {
                _host?.CloseTab(document);
            }
        }

        private void OnNewTab(object sender, RoutedEventArgs e) => _host?.NewTab();

        private void OnScrollLeft(object sender, RoutedEventArgs e) => TabScroller.ScrollToHorizontalOffset(TabScroller.HorizontalOffset - TabWidth);

        private void OnScrollRight(object sender, RoutedEventArgs e) => TabScroller.ScrollToHorizontalOffset(TabScroller.HorizontalOffset + TabWidth);

        private void OnStripMouseWheel(object sender, MouseWheelEventArgs e)
        {
            TabScroller.ScrollToHorizontalOffset(TabScroller.HorizontalOffset - e.Delta);
            e.Handled = true;
        }

        private void ShowContextMenu(FrameworkElement target, SnipDocument document)
        {
            if (_tabs == null || _host == null)
            {
                return;
            }

            var host = _host;
            var menu = MenuFactory.Create(target, PlacementMode.MousePoint);
            menu.Items.Add(MenuFactory.Item("Close tab", () => host.CloseTab(document), "Ctrl+W"));
            menu.Items.Add(MenuFactory.Item("Close other tabs", () => host.CloseOtherTabs(document), enabled: _tabs.Count > 1));
            menu.Items.Add(MenuFactory.Item("Close tabs to the right", () => host.CloseTabsToRight(document), enabled: _tabs.RightOf(document).Count > 0));
            menu.Items.Add(new Separator());
            menu.Items.Add(MenuFactory.Item("Move to new window", () => host.MoveTabToNewWindow(document), enabled: _tabs.Count > 1));
            menu.IsOpen = true;
        }

        private void EndDrag()
        {
            _pressed = null;
            _dragging = false;
            HideGhost();
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }
        }

        private void HideGhost()
        {
            _ghost?.Close();
            _ghost = null;
        }

        private void UpdateTabLayout()
        {
            var count = _tabs?.Count ?? 0;
            var fixedWidth = NewTabButton.ActualWidth + NewTabButton.Margin.Left + MinDragArea;
            var available = Math.Max(0, ActualWidth - fixedWidth);
            var (width, overflows) = TabStripLayout.Fit(available, count, MinTabWidth, MaxTabWidth);
            if (overflows)
            {
                // The scroll arrows take room from the tabs themselves.
                available = Math.Max(0, available - (2 * 30));
            }

            TabWidth = width;
            TabScroller.MaxWidth = available;
            ScrollLeftButton.Visibility = ScrollRightButton.Visibility = overflows ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BringActiveIntoView()
        {
            if (_tabs?.Active is { } active && TabItems.ItemContainerGenerator.ContainerFromItem(active) is FrameworkElement container)
            {
                container.BringIntoView();
            }
        }
    }
}
