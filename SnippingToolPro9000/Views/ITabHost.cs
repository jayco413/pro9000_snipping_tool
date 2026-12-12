using SnippingToolPro9000.Documents;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Views
{
    /// <summary>
    /// What the tab strip asks of the window that owns it. The strip handles input; the window owns the tabs.
    /// </summary>
    public interface ITabHost
    {
        void NewTab();

        void ActivateTab(SnipDocument document);

        void CloseTab(SnipDocument document);

        void CloseOtherTabs(SnipDocument document);

        void CloseTabsToRight(SnipDocument document);

        void MoveTabToNewWindow(SnipDocument document);

        void MoveTab(int from, int to);

        /// <summary>A tab was dragged out of the strip and released at <paramref name="screenPoint"/>.</summary>
        void DropTab(SnipDocument document, PixelPoint screenPoint);
    }
}
