namespace SnippingToolPro9000.Domain.Services
{
    /// <summary>
    /// Undo/redo history for the editor. Also tracks whether there are edits since the last save,
    /// which drives "Ask to save edited screenshots".
    /// </summary>
    public sealed class UndoRedoStack
    {
        private readonly List<IUndoableAction> _undo = new();
        private readonly List<IUndoableAction> _redo = new();
        private int _savedDepth;
        private bool _savePointLost;

        public event EventHandler? Changed;

        public bool CanUndo => _undo.Count > 0;

        public bool CanRedo => _redo.Count > 0;

        public int UndoCount => _undo.Count;

        /// <summary>
        /// True when the visible state differs from the state at the last <see cref="MarkSaved"/>.
        /// </summary>
        public bool IsDirty => _savePointLost || _undo.Count != _savedDepth;

        /// <summary>
        /// Records an action that the caller has already applied. Clears the redo history.
        /// </summary>
        public void Push(IUndoableAction action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (_redo.Count > 0 && _savedDepth > _undo.Count)
            {
                // The saved state lived in the redo branch we are discarding; it can never be reached again.
                _savePointLost = true;
            }

            _redo.Clear();
            _undo.Add(action);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public bool Undo()
        {
            if (!CanUndo)
            {
                return false;
            }

            var action = _undo[^1];
            _undo.RemoveAt(_undo.Count - 1);
            action.Undo();
            _redo.Add(action);
            Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public bool Redo()
        {
            if (!CanRedo)
            {
                return false;
            }

            var action = _redo[^1];
            _redo.RemoveAt(_redo.Count - 1);
            action.Redo();
            _undo.Add(action);
            Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void MarkSaved()
        {
            _savedDepth = _undo.Count;
            _savePointLost = false;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
            _savedDepth = 0;
            _savePointLost = false;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
