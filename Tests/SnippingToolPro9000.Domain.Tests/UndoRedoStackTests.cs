using SnippingToolPro9000.Domain.Services;

namespace SnippingToolPro9000.Domain.Tests
{
    public class UndoRedoStackTests
    {
        [Fact]
        public void UndoAndRedo_RunActionsInStackOrder()
        {
            var log = new List<string>();
            var stack = new UndoRedoStack();
            stack.Push(new RecordingAction("a", log));
            stack.Push(new RecordingAction("b", log));

            Assert.True(stack.Undo());
            Assert.True(stack.Undo());
            Assert.False(stack.Undo());
            Assert.True(stack.Redo());

            Assert.Equal(new[] { "undo b", "undo a", "redo a" }, log);
            Assert.True(stack.CanRedo);
        }

        [Fact]
        public void Push_ClearsRedoBranch()
        {
            var stack = new UndoRedoStack();
            stack.Push(new DelegateAction(() => { }, () => { }));
            stack.Undo();

            stack.Push(new DelegateAction(() => { }, () => { }));

            Assert.False(stack.CanRedo);
            Assert.Equal(1, stack.UndoCount);
        }

        [Fact]
        public void IsDirty_TracksTheSavePoint()
        {
            var stack = new UndoRedoStack();
            Assert.False(stack.IsDirty);

            stack.Push(new DelegateAction(() => { }, () => { }));
            Assert.True(stack.IsDirty);

            stack.MarkSaved();
            Assert.False(stack.IsDirty);

            stack.Undo();
            Assert.True(stack.IsDirty);

            stack.Redo();
            Assert.False(stack.IsDirty);
        }

        [Fact]
        public void IsDirty_StaysTrueWhenTheSavedStateIsDiscarded()
        {
            var stack = new UndoRedoStack();
            stack.Push(new DelegateAction(() => { }, () => { }));
            stack.Push(new DelegateAction(() => { }, () => { }));
            stack.MarkSaved();
            stack.Undo();
            stack.Push(new DelegateAction(() => { }, () => { }));

            // Same depth as when saved, but the content differs.
            Assert.Equal(2, stack.UndoCount);
            Assert.True(stack.IsDirty);
        }

        [Fact]
        public void Changed_IsRaisedForEachMutation()
        {
            var stack = new UndoRedoStack();
            var count = 0;
            stack.Changed += (_, _) => count++;

            stack.Push(new DelegateAction(() => { }, () => { }));
            stack.Undo();
            stack.Redo();
            stack.MarkSaved();
            stack.Clear();

            Assert.Equal(5, count);
        }
    }
}
