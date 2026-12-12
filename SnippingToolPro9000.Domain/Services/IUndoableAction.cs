namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// An edit that has already been applied and knows how to reverse and re-apply itself.
    /// </summary>
    public interface IUndoableAction
    {
        void Undo();

        void Redo();
    }
}
