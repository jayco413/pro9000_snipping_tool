using System.Windows.Input;
using System.Windows.Interop;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Input
{
    /// <summary>
    /// System-wide hotkeys delivered through a hidden message window.
    /// </summary>
    /// <remarks>
    /// NOTE: Win+Shift+S and Win+Shift+R are reserved by Windows for its own screenshot feature and cannot be registered.
    /// </remarks>
    public sealed class GlobalHotkeyManager : IDisposable
    {
        private const uint NoRepeat = 0x4000;
        private readonly HwndSource _source;
        private readonly Dictionary<int, Action> _handlers = new();
        private int _nextId = 0x5000;

        public GlobalHotkeyManager()
        {
            var parameters = new HwndSourceParameters("SnippingToolPro9000.Hotkeys") { Width = 0, Height = 0, WindowStyle = 0, ParentWindow = new IntPtr(-3) };
            _source = new HwndSource(parameters);
            _source.AddHook(WndProc);
        }

        /// <summary>
        /// Registers a hotkey. Returns false when another application already owns the combination.
        /// </summary>
        public bool Register(HotkeyModifiers modifiers, Key key, Action handler)
        {
            var id = _nextId++;
            var vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            if (!NativeMethods.RegisterHotKey(_source.Handle, id, (uint)modifiers | NoRepeat, vk))
            {
                return false;
            }

            _handlers[id] = handler;
            return true;
        }

        public void UnregisterAll()
        {
            foreach (var id in _handlers.Keys)
            {
                NativeMethods.UnregisterHotKey(_source.Handle, id);
            }

            _handlers.Clear();
        }

        public void Dispose()
        {
            UnregisterAll();
            _source.RemoveHook(WndProc);
            _source.Dispose();
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WmHotkey && _handlers.TryGetValue(wParam.ToInt32(), out var handler))
            {
                handled = true;
                handler();
            }

            return IntPtr.Zero;
        }
    }
}
