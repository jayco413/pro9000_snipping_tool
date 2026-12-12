using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    /// <summary>
    /// An undoable action that logs each undo and redo so tests can check the order they ran in.
    /// </summary>
    internal sealed class RecordingAction : IUndoableAction
    {
        private readonly string _name;
        private readonly List<string> _log;

        public RecordingAction(string name, List<string> log)
        {
            _name = name;
            _log = log;
        }

        public void Undo() => _log.Add("undo " + _name);

        public void Redo() => _log.Add("redo " + _name);
    }
}
