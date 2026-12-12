namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// An <see cref="IUndoableAction"/> built from a pair of callbacks.
    /// </summary>
    public sealed class DelegateAction : IUndoableAction
    {
        private readonly Action _undo;
        private readonly Action _redo;

        public DelegateAction(Action undo, Action redo)
        {
            _undo = undo ?? throw new ArgumentNullException(nameof(undo));
            _redo = redo ?? throw new ArgumentNullException(nameof(redo));
        }

        public void Undo() => _undo();

        public void Redo() => _redo();
    }
}
