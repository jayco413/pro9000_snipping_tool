using System.Runtime.InteropServices;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Interop;

namespace SnippingToolPro9000.Platform.Input
{
    /// <summary>
    /// Low-level keyboard hook that claims Windows' screenshot keys (Print Screen, Windows+Shift+S, Windows+Shift+R) so
    /// they open this app instead of the screenshot tool built into Windows. Windows reserves the Windows-key shortcuts, so a hotkey
    /// registration can't take them; a low-level hook sees keys before the shell does.
    /// </summary>
    /// <remarks>
    /// Every key press on the PC waits for a low-level hook, so the hook runs on its own thread with its own message
    /// loop rather than the UI thread, which can be busy saving or capturing. <see cref="Pressed"/> is raised on that
    /// thread.
    /// </remarks>
    public sealed class ScreenshotKeyHook : IDisposable
    {
        private const int VkShift = 0x10;
        private const int VkControl = 0x11;
        private const int VkAlt = 0x12;
        private const int VkLeftWin = 0x5B;
        private const int VkRightWin = 0x5C;

        private readonly NativeMethods.LowLevelKeyboardProc _proc;
        private readonly ScreenshotKeyTracker _tracker = new();
        private readonly object _gate = new();
        private Thread? _thread;
        private uint _threadId;
        private IntPtr _hook;

        public ScreenshotKeyHook()
        {
            // Keep the delegate in a field: the hook holds only a native pointer and the GC would otherwise collect it.
            _proc = HookCallback;
        }

        /// <summary>A claimed key was pressed. Raised on the hook's own thread.</summary>
        public event EventHandler<ScreenshotKeyAction>? Pressed;

        public bool IsInstalled => _thread != null;

        public void Configure(bool claimPrintScreen, bool claimWindowsShortcuts)
        {
            lock (_gate)
            {
                _tracker.ClaimPrintScreen = claimPrintScreen;
                _tracker.ClaimWindowsShortcuts = claimWindowsShortcuts;
            }
        }

        /// <summary>
        /// Installs the hook, replacing any existing one. Windows silently removes a hook that is too slow, so
        /// re-installing whenever the settings are applied also recovers from that.
        /// </summary>
        public void Install()
        {
            Uninstall();
            using var ready = new ManualResetEventSlim();
            _thread = new Thread(() => Run(ready)) { IsBackground = true, Name = "Screenshot key hook" };
            _thread.Start();
            ready.Wait();
        }

        public void Uninstall()
        {
            if (_thread == null)
            {
                return;
            }

            NativeMethods.PostThreadMessage(_threadId, NativeMethods.WmQuit, IntPtr.Zero, IntPtr.Zero);
            _thread.Join(TimeSpan.FromSeconds(2));
            _thread = null;
            lock (_gate)
            {
                _tracker.Reset();
            }
        }

        public void Dispose() => Uninstall();

        private static bool IsDown(int vk) => (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0;

        private static KeyModifierState CurrentModifiers() => new(
            IsDown(VkControl),
            IsDown(VkShift),
            IsDown(VkAlt),
            IsDown(VkLeftWin) || IsDown(VkRightWin));

        private static void TellShellWindowsKeyWasUsed()
        {
            var size = Marshal.SizeOf<NativeMethods.KeyboardInput>();
            var inputs = new[]
            {
                new NativeMethods.KeyboardInput { Type = NativeMethods.InputKeyboard, VirtualKey = NativeMethods.VkUnassigned },
                new NativeMethods.KeyboardInput { Type = NativeMethods.InputKeyboard, VirtualKey = NativeMethods.VkUnassigned, Flags = NativeMethods.KeyeventfKeyUp },
            };
            NativeMethods.SendInput((uint)inputs.Length, inputs, size);
        }

        private void Run(ManualResetEventSlim ready)
        {
            _threadId = NativeMethods.GetCurrentThreadId();
            _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WhKeyboardLl, _proc, NativeMethods.GetModuleHandle(null), 0);
            ready.Set();
            while (NativeMethods.GetMessage(out _, IntPtr.Zero, 0, 0) > 0)
            {
                // Nothing to dispatch: the loop only has to run for Windows to call the hook on this thread.
            }

            if (_hook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                var transition = wParam == NativeMethods.WmKeyDown || wParam == NativeMethods.WmSysKeyDown
                    ? KeyTransition.Down
                    : KeyTransition.Up;
                var data = Marshal.PtrToStructure<NativeMethods.KbdLlHookStruct>(lParam);
                var modifiers = CurrentModifiers();
                KeyDecision decision;
                lock (_gate)
                {
                    decision = _tracker.Handle(transition, data.VkCode, modifiers);
                }

                if (decision.Action != ScreenshotKeyAction.None)
                {
                    if (modifiers.Win)
                    {
                        TellShellWindowsKeyWasUsed();
                    }

                    Pressed?.Invoke(this, decision.Action);
                }

                if (decision.Swallow)
                {
                    return new IntPtr(1);
                }
            }

            return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
        }
    }
}
