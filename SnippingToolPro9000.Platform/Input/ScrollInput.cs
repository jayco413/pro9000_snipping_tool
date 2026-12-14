using System.Runtime.InteropServices;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Input
{
    /// <summary>
    /// Turns the mouse wheel over a window and watches for Esc, for scrolling captures.
    /// </summary>
    public sealed class ScrollInput
    {
        /// <summary>
        /// Moves the pointer to <paramref name="at"/> and turns the wheel there.
        /// </summary>
        /// <param name="at">Where to scroll, in physical screen pixels.</param>
        /// <param name="notches">Wheel notches: positive scrolls down, negative scrolls up.</param>
        public void Scroll(PixelPoint at, int notches)
        {
            if (notches == 0)
            {
                return;
            }

            // The wheel goes to the window under the pointer, so put it back in case the user nudged the mouse.
            NativeMethods.SetCursorPos(at.X, at.Y);

            // One event per notch: some apps act on each event's sign and ignore how large the delta is.
            var delta = notches > 0 ? -NativeMethods.WheelDelta : NativeMethods.WheelDelta;
            var inputs = Enumerable.Range(0, Math.Abs(notches))
                .Select(_ => new NativeMethods.MouseInput { Type = NativeMethods.InputMouse, MouseData = delta, Flags = NativeMethods.MouseeventfWheel })
                .ToArray();
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.MouseInput>());
        }

        /// <summary>True while the Esc key is held down, whichever app has focus.</summary>
        public bool IsEscapeDown() => (NativeMethods.GetAsyncKeyState(NativeMethods.VkEscape) & 0x8000) != 0;

        /// <summary>
        /// Watches Esc until disposed. Call it on a thread that pumps messages (the UI thread). A capture checks for Esc
        /// only between steps, about every half second, and a quick tap falls between two checks; a low-level keyboard
        /// hook sees every press however short.
        /// </summary>
        public EscapeWatcher WatchEscape() => new(this);

        /// <summary>Remembers whether Esc was pressed since it was created.</summary>
        public sealed class EscapeWatcher : IDisposable
        {
            private readonly ScrollInput _input;
            private readonly NativeMethods.LowLevelKeyboardProc _proc;
            private IntPtr _hook;
            private bool _pressed;

            internal EscapeWatcher(ScrollInput input)
            {
                _input = input;

                // Keep the delegate in a field: the hook holds only a native pointer.
                _proc = HookCallback;
                _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WhKeyboardLl, _proc, NativeMethods.GetModuleHandle(null), 0);
            }

            /// <summary>True once Esc has been pressed (or, without a hook, while it is held down).</summary>
            public bool Pressed => _pressed |= _input.IsEscapeDown();

            public void Dispose()
            {
                if (_hook != IntPtr.Zero)
                {
                    NativeMethods.UnhookWindowsHookEx(_hook);
                    _hook = IntPtr.Zero;
                }
            }

            private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
            {
                if (nCode >= 0 && wParam == NativeMethods.WmKeyDown
                    && Marshal.PtrToStructure<NativeMethods.KbdLlHookStruct>(lParam).VkCode == NativeMethods.VkEscape)
                {
                    _pressed = true;
                }

                return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
            }
        }
    }
}
