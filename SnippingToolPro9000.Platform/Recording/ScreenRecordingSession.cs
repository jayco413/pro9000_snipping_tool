using ScreenRecorderLib;
using SnippingToolPro9000.Domain.Models;

namespace SnippingToolPro9000.Platform.Recording
{
    /// <summary>
    /// Records a region of one monitor, or one window, to MP4 (H.264 + AAC) with optional system audio and microphone.
    /// Events are raised on a recorder thread; UI callers must marshal to their dispatcher.
    /// </summary>
    public sealed class ScreenRecordingSession : IDisposable
    {
        private Recorder? _recorder;
        private CaptureAudioSource? _microphone;
        private LoopbackAudioSource? _systemAudio;

        public event EventHandler<RecordingState>? StateChanged;

        public event EventHandler<string>? Completed;

        public event EventHandler<string>? Failed;

        public RecordingState State { get; private set; } = RecordingState.Idle;

        public bool MicrophoneEnabled => _microphone?.IsAudioCaptureEnabled == true;

        public bool SystemAudioEnabled => _systemAudio?.IsAudioCaptureEnabled == true;

        public static bool HasMicrophone => AudioEndpoints.HasInput;

        public static bool HasSystemAudio => AudioEndpoints.HasOutput;

        /// <summary>
        /// Starts recording <paramref name="region"/> (virtual-desktop pixels) which must lie on <paramref name="monitor"/>.
        /// </summary>
        public void Start(string outputPath, MonitorInfo monitor, PixelRect region, bool microphone, bool systemAudio)
        {
            ArgumentNullException.ThrowIfNull(monitor);
            var local = region.Intersect(monitor.Bounds).Offset(-monitor.Bounds.X, -monitor.Bounds.Y).ToEvenSize();
            if (local.Width < 2 || local.Height < 2)
            {
                throw new ArgumentException("Recording region is too small.", nameof(region));
            }

            var source = new DisplayRecordingSource(monitor.DeviceName)
            {
                SourceRect = new ScreenRect(local.X, local.Y, local.Width, local.Height),
                IsCursorCaptureEnabled = true,
                IsBorderRequired = false,
            };
            Record(outputPath, source, new OutputOptions { RecorderMode = RecorderMode.Video }, microphone, systemAudio);
        }

        /// <summary>
        /// Starts recording one window, whatever covers it and wherever it moves. The video keeps the window's size at
        /// the start (<paramref name="size"/>, in pixels); if the window is resized, its picture is scaled to fit.
        /// </summary>
        public void StartWindow(string outputPath, long windowHandle, PixelRect size, bool microphone, bool systemAudio)
        {
            var even = size.ToEvenSize();
            if (even.Width < 2 || even.Height < 2)
            {
                throw new ArgumentException("The window is too small to record.", nameof(size));
            }

            var source = new WindowRecordingSource(new IntPtr(windowHandle))
            {
                IsCursorCaptureEnabled = true,
                IsBorderRequired = false,
            };
            var output = new OutputOptions
            {
                RecorderMode = RecorderMode.Video,
                OutputFrameSize = new ScreenSize(even.Width, even.Height),
                Stretch = StretchMode.Uniform,
            };
            Record(outputPath, source, output, microphone, systemAudio);
        }

        private void Record(string outputPath, RecordingSourceBase source, OutputOptions output, bool microphone, bool systemAudio)
        {
            if (_recorder != null)
            {
                throw new InvalidOperationException("A recording is already in progress.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            // The Default sources carry the real device ids; a source built without one fails inside the native recorder.
            // Either is null when the machine has no such device, and the recording then simply has no track for it.
            // The library is asked only when a device exists: with none, its device listing crashes the process.
            _microphone = HasMicrophone ? CaptureAudioSource.Default : null;
            _systemAudio = HasSystemAudio ? LoopbackAudioSource.Default : null;
            var audioSources = new List<AudioSourceBase>();
            if (_systemAudio != null)
            {
                _systemAudio.IsAudioCaptureEnabled = systemAudio;
                audioSources.Add(_systemAudio);
            }

            if (_microphone != null)
            {
                _microphone.IsAudioCaptureEnabled = microphone;
                audioSources.Add(_microphone);
            }

            var options = new RecorderOptions
            {
                SourceOptions = new SourceOptions { RecordingSources = new List<RecordingSourceBase> { source } },
                OutputOptions = output,
                AudioOptions = new AudioOptions
                {
                    IsAudioEnabled = audioSources.Count > 0,
                    AudioSources = audioSources,
                },
                VideoEncoderOptions = new VideoEncoderOptions
                {
                    Framerate = 30,
                    Quality = 70,
                    IsFixedFramerate = false,
                    IsHardwareEncodingEnabled = true,
                    IsMp4FastStartEnabled = true,
                },
                MouseOptions = new MouseOptions { IsMousePointerEnabled = true },
            };

            _recorder = Recorder.CreateRecorder(options);
            _recorder.OnStatusChanged += (_, e) => SetState(e.Status switch
            {
                RecorderStatus.Recording => RecordingState.Recording,
                RecorderStatus.Paused => RecordingState.Paused,
                RecorderStatus.Finishing => RecordingState.Finishing,
                _ => RecordingState.Idle,
            });
            _recorder.OnRecordingComplete += (_, e) => Completed?.Invoke(this, e.FilePath);
            _recorder.OnRecordingFailed += (_, e) => Failed?.Invoke(this, e.Error);
            _recorder.Record(outputPath);
        }

        public void Pause() => _recorder?.Pause();

        public void Resume() => _recorder?.Resume();

        public void Stop() => _recorder?.Stop();

        public void SetMicrophone(bool enabled)
        {
            if (_microphone == null || _recorder == null)
            {
                return;
            }

            _microphone.IsAudioCaptureEnabled = enabled && HasMicrophone;
            _recorder.GetDynamicOptionsBuilder().SetUpdatedAudioSource(_microphone).Apply();
        }

        public void SetSystemAudio(bool enabled)
        {
            if (_systemAudio == null || _recorder == null)
            {
                return;
            }

            _systemAudio.IsAudioCaptureEnabled = enabled;
            _recorder.GetDynamicOptionsBuilder().SetUpdatedAudioSource(_systemAudio).Apply();
        }

        public void Dispose()
        {
            _recorder?.Dispose();
            _recorder = null;
        }

        private void SetState(RecordingState state)
        {
            State = state;
            StateChanged?.Invoke(this, state);
        }
    }
}
