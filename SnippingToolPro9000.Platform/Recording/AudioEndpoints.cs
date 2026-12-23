using System.Runtime.InteropServices;

namespace SnippingToolPro9000.Platform.Recording
{
    /// <summary>
    /// Counts active audio devices through Windows' own device enumerator. ScreenRecorderLib's device listing crashes
    /// the process (an access violation, which cannot be caught) on a machine with no audio devices, such as a VM, so
    /// it is only called once this says a device of that kind exists.
    /// </summary>
    public static class AudioEndpoints
    {
        private const int Render = 0;
        private const int Capture = 1;
        private const int DeviceStateActive = 1;

        /// <summary>True when an output device exists, so system audio can be recorded.</summary>
        public static bool HasOutput => Count(Render) > 0;

        /// <summary>True when an input device (microphone) exists.</summary>
        public static bool HasInput => Count(Capture) > 0;

        private static int Count(int dataFlow)
        {
            object? enumerator = null;
            IMMDeviceCollection? devices = null;
            try
            {
                enumerator = new MMDeviceEnumerator();
                if (((IMMDeviceEnumerator)enumerator).EnumAudioEndpoints(dataFlow, DeviceStateActive, out devices) != 0 || devices == null)
                {
                    return 0;
                }

                return devices.GetCount(out var count) == 0 ? (int)count : 0;
            }
            catch (COMException)
            {
                // No audio service: no devices.
                return 0;
            }
            finally
            {
                if (devices != null)
                {
                    Marshal.ReleaseComObject(devices);
                }

                if (enumerator != null)
                {
                    Marshal.ReleaseComObject(enumerator);
                }
            }
        }

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumerator
        {
        }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig]
            int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        }

        [ComImport]
        [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig]
            int GetCount(out uint count);
        }
    }
}
