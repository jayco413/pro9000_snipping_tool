using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Decides whether closing a tab asks to save it first.
    /// </summary>
    public static class TabClosePolicy
    {
        /// <summary>
        /// True when closing a tab of <paramref name="kind"/> should ask to save it. Pictures and recordings follow
        /// their "ask to save" settings; edited text always asks, like Notepad, because there is no setting for it and
        /// the edits exist nowhere else.
        /// </summary>
        public static bool ShouldAsk(DocumentKind kind, bool isDirty, bool askForPictures, bool askForRecordings)
        {
            if (!isDirty)
            {
                return false;
            }

            return kind switch
            {
                DocumentKind.Picture => askForPictures,
                DocumentKind.Video => askForRecordings,
                DocumentKind.Text => true,
                _ => false,
            };
        }
    }
}
