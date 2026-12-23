using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using SnippingToolPro9000.Capture;
using SnippingToolPro9000.Domain.Models;
using SnippingToolPro9000.Domain.Services;
using SnippingToolPro9000.Platform.Recording;
using SnippingToolPro9000.Platform.Storage;
using SnippingToolPro9000.Platform.Windowing;
using SnippingToolPro9000.Views;

namespace SnippingToolPro9000.Services
{
    /// <summary>
    /// Runs one screen recording of an area or a window: outline + toolbar, a 3-second countdown, then record/pause/stop/discard.
    /// </summary>
    public sealed class RecordingController
    {
        private const int CountdownSeconds = 3;
        private static bool s_windowCaptureWarm;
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
            // A window recording follows the window; any other recording is a fixed area of one monitor.
            var target = selection.Mode == CaptureMode.Window ? selection.TargetWindow : null;
            var region = target != null ? selection.Region : selection.Region.Intersect(selection.Monitor.Bounds).ToEvenSize();
            var autoSave = settings.AutoSaveRecordings;
            var folder = autoSave ? _services.RecordingsFolder : DefaultFolders.Temp;
            Directory.CreateDirectory(folder);
            var path = Domain.Services.CaptureFileNamer.MakeUnique(folder, _services.FileNamer.RecordingName(), File.Exists);

            var session = new ScreenRecordingSession();
            var frame = new RecordingFrameWindow(region);
            var toolbar = new RecordingToolbarWindow(region, selection.Monitor, settings.RecordMicrophoneByDefault, settings.RecordSystemAudioByDefault, ScreenRecordingSession.HasMicrophone, ScreenRecordingSession.HasSystemAudio);
            var dispatcher = Application.Current.Dispatcher;
            var clock = new Stopwatch();
            var ticker = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            var countdown = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            var tracker = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            var remaining = CountdownSeconds;
            var discard = false;
            var started = false;
            var finished = false;

            void Finish((string Path, bool AutoSaved)? result)
            {
                finished = true;
                ticker.Stop();
                countdown.Stop();
                tracker.Stop();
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
                    if (target != null)
                    {
                        if (WindowBounds.Read(target.Handle, out var bounds) == WindowVisibility.Closed)
                        {
                            throw new InvalidOperationException("The window was closed.");
                        }

                        session.StartWindow(path, target.Handle, bounds.IsEmpty ? region : bounds, toolbar.Microphone, toolbar.SystemAudio);
                        WindowPlacement.ForceForeground(new IntPtr(target.Handle));
                    }
                    else
                    {
                        session.Start(path, selection.Monitor, region, toolbar.Microphone, toolbar.SystemAudio);
                    }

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
                        if (target != null && !clock.IsRunning && clock.Elapsed == TimeSpan.Zero)
                        {
                            // The recording has a picture only once the window changes; a still window gets none, and
                            // the video would start black. The capture may still be starting, so redraw it for a second.
                            _ = dispatcher.InvokeAsync(async () =>
                            {
                                for (var i = 0; i < 10 && !finished; i++)
                                {
                                    WindowBounds.Repaint(target.Handle);
                                    await Task.Delay(100);
                                }
                            });
                        }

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
            if (target != null)
            {
                var shown = region;
                tracker.Tick += (_, _) =>
                {
                    switch (WindowBounds.Read(target.Handle, out var bounds))
                    {
                        case WindowVisibility.Closed:
                            // The window is gone: keep what was recorded, or cancel if recording never began.
                            tracker.Stop();
                            if (started)
                            {
                                session.Stop();
                            }
                            else
                            {
                                Finish(null);
                            }

                            break;
                        case WindowVisibility.Minimized:
                            frame.Hide();
                            break;
                        case WindowVisibility.Visible:
                            if (!frame.IsVisible)
                            {
                                frame.Show();
                            }

                            if (bounds != shown)
                            {
                                shown = bounds;
                                frame.SetRegion(bounds);
                                var monitors = _services.Monitors.GetMonitors().Select(m => m.Bounds).ToList();
                                toolbar.SetRegion(bounds, RecordingLayout.MonitorFor(bounds, monitors));
                            }

                            break;
                    }
                };
            }

            toolbar.MicrophoneToggled += (_, on) => session.SetMicrophone(on);
            toolbar.SystemAudioToggled += (_, on) => session.SetSystemAudio(on);

            frame.Show();
            toolbar.SetState(RecordingToolbarState.Ready);
            toolbar.Show();
            toolbar.Activate();
            if (target != null)
            {
                tracker.Start();
                WarmUpWindowCapture(target.Handle, region);
            }

            return completion.Task;
        }

        /// <summary>
        /// The first window capture in a session takes a moment to start, and its video opens black until it has. So
        /// the first time, while the toolbar waits for Start, a short throwaway recording of the window warms it up.
        /// </summary>
        private static void WarmUpWindowCapture(long handle, PixelRect size)
        {
            if (s_windowCaptureWarm)
            {
                return;
            }

            s_windowCaptureWarm = true;
            var dispatcher = Application.Current.Dispatcher;
            var path = Path.Combine(DefaultFolders.Temp, $"warm-up-{Guid.NewGuid():N}.mp4");
            var warmUp = new ScreenRecordingSession();
            void End() => dispatcher.BeginInvoke(() =>
            {
                warmUp.Dispose();
                TryDelete(path);
            });
            warmUp.Completed += (_, _) => End();
            warmUp.Failed += (_, _) => End();
            try
            {
                warmUp.StartWindow(path, handle, size, false, false);
            }
            catch (Exception ex)
            {
                // Only a warm-up: the real recording still starts (and reports its own errors).
                Debug.WriteLine($"Window capture warm-up failed: {ex.Message}");
                warmUp.Dispose();
                return;
            }

            var stop = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            stop.Tick += (_, _) =>
            {
                stop.Stop();
                warmUp.Stop();
            };
            stop.Start();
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
