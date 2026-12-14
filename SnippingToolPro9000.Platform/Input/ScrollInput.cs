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
    }
}
