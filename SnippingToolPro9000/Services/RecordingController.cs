using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using SnippingToolPro9000.Capture;
using SnippingToolPro9000.Platform.Recording;
using SnippingToolPro9000.Platform.Storage;
using SnippingToolPro9000.Views;

namespace SnippingToolPro9000.Services
{
    /// <summary>
    /// Runs one screen recording: outline + toolbar, a 3-second countdown, then record/pause/stop/discard.
    /// </summary>
    public sealed class RecordingController
    {
        private const int CountdownSeconds = 3;
        private readonly AppServices _services;

        public RecordingController(AppServices services)
        {
            _services = services;
        }

        /// <summary>
        /// Returns the finished recording's path and whether it was auto-saved, or null when discarded or failed.
        /// </summary>
        public Task<(string Path, bool AutoSaved)?> RunAsync(OverlayResult selection)
        {
            var completion = new TaskCompletionSource<(string Path, bool AutoSaved)?>();
            var settings = _services.Settings;
            var region = selection.Region.Intersect(selection.Monitor.Bounds).ToEvenSize();
            var autoSave = settings.AutoSaveRecordings;
            var folder = autoSave ? _services.RecordingsFolder : DefaultFolders.Temp;
            Directory.CreateDirectory(folder);
            var path = Domain.Services.CaptureFileNamer.MakeUnique(folder, _services.FileNamer.RecordingName(), File.Exists);

            var session = new ScreenRecordingSession();
            var frame = new RecordingFrameWindow(region);
            var toolbar = new RecordingToolbarWindow(region, selection.Monitor, settings.RecordMicrophoneByDefault, settings.RecordSystemAudioByDefault, ScreenRecordingSession.HasMicrophone);
            var dispatcher = Application.Current.Dispatcher;
            var clock = new Stopwatch();
            var ticker = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            var countdown = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            var remaining = CountdownSeconds;
            var discard = false;
            var started = false;
            var finished = false;

            void Finish((string Path, bool AutoSaved)? result)
            {
                finished = true;
                ticker.Stop();
                countdown.Stop();
                toolbar.Close();
                frame.Close();
                session.Dispose();
                completion.TrySetResult(result);
            }

            ticker.Tick += (_, _) => toolbar.SetElapsed(clock.Elapsed);
            countdown.Tick += (_, _) =>
            {
                remaining--;
                toolbar.SetCountdown(remaining);
                if (remaining > 0)
                {
                    return;
                }

                countdown.Stop();
                try
                {
                    session.Start(path, selection.Monitor, region, toolbar.Microphone, toolbar.SystemAudio);
                    started = true;
                }
                catch (Exception ex)
                {
                    // Any start failure must end the session, or the capture state stays locked and hidden windows never return.
                    MessageBox.Show($"Recording couldn't start.\n\n{ex.Message}", "Snipping Tool Pro 9000", MessageBoxButton.OK, MessageBoxImage.Warning);
                    Finish(null);
                }
            };

            session.StateChanged += (_, state) => dispatcher.BeginInvoke(() =>
            {
                switch (state)
                {
                    case RecordingState.Recording:
                        clock.Start();
                        ticker.Start();
                        frame.SetPaused(false);
                        toolbar.SetState(RecordingToolbarState.Recording);
                        break;
                    case RecordingState.Paused:
                        clock.Stop();
                        frame.SetPaused(true);
                        toolbar.SetState(RecordingToolbarState.Paused);
                        break;
                    case RecordingState.Finishing:
                        clock.Stop();
                        toolbar.SetState(RecordingToolbarState.Finishing);
                        break;
                }
            });
            session.Completed += (_, file) => dispatcher.BeginInvoke(() =>
            {
                if (discard)
                {
                    TryDelete(file);
                    Finish(null);
                }
                else
                {
                    Finish((file, autoSave));
                }
            });
            session.Failed += (_, error) => dispatcher.BeginInvoke(() =>
            {
                if (!discard)
                {
                    MessageBox.Show($"Recording failed.\n\n{error}", "Snipping Tool Pro 9000", MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                TryDelete(path);
                Finish(null);
            });

            toolbar.StartRequested += (_, _) =>
            {
                toolbar.SetState(RecordingToolbarState.Countdown);
                toolbar.SetCountdown(remaining);
                countdown.Start();
            };
            toolbar.PauseToggled += (_, _) =>
            {
                if (session.State == RecordingState.Paused)
                {
                    session.Resume();
                }
                else if (session.State == RecordingState.Recording)
                {
                    session.Pause();
                }
            };
            toolbar.StopRequested += (_, _) => session.Stop();
            toolbar.DiscardRequested += (_, _) =>
            {
                discard = true;
                if (started)
                {
                    session.Stop();
                }
                else
                {
                    Finish(null);
                }
            };
            toolbar.Closing += (_, e) =>
            {
                if (finished)
                {
                    return;
                }

                // Alt+F4 on the toolbar: keep a running recording (stop and save it); otherwise just cancel.
                e.Cancel = true;
                if (started)
                {
                    session.Stop();
                }
                else
                {
                    Finish(null);
                }
            };
            toolbar.MicrophoneToggled += (_, on) => session.SetMicrophone(on);
            toolbar.SystemAudioToggled += (_, on) => session.SetSystemAudio(on);

            frame.Show();
            toolbar.SetState(RecordingToolbarState.Ready);
            toolbar.Show();
            toolbar.Activate();
            return completion.Task;
        }

        private static void TryDelete(string file)
        {
            try
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
            catch (IOException)
            {
                // A file still held by the encoder is left in place; it lives in the temp or recordings folder.
            }
        }
    }
}
