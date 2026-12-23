# Screen Recording

## Recording

1. Switch the main window to **Record** and click **New**, or press **Ctrl+Shift+Alt+R**, or **Windows+Shift+R** if **Use Windows+Shift+S and Windows+Shift+R** is turned on in Settings.
2. Drag the area to record, choose **Window** and click a window, or choose full screen. Shift+Left/Right also
   switches between these.
3. Turn the microphone and system audio on or off in the recording toolbar, then click **Start**.
4. A 3-second countdown runs, then recording begins. The area stays outlined, and the outline and toolbar are not recorded.
5. Use **Pause**, **Resume**, **Stop** or **Discard** in the toolbar. You can also toggle the microphone and system audio while recording.

## Recording a window

In **Window** mode the recording follows the window you clicked, not an area of the screen:

- Other windows that cover it are not recorded; the video shows only that window.
- If you move the window, the outline and toolbar move with it and the recording keeps going.
- The video keeps the window's size from when recording started. If you resize the window, its picture is scaled
  to fit.
- If you minimize the window, the outline hides until it is back. If you close it, the recording stops and is kept.
- The mouse pointer is recorded when it is over the window.

From the command line, `--record window` starts a recording in Window mode.

## Audio

The microphone and system audio buttons are turned off and grayed out when the PC has no input or output device;
the recording then has no sound.

## Saving

Recordings are saved as MP4 files in `Videos\Screen Recordings` when **Automatically save original screen recordings** is on, and open in the editor's video player.

## Video player

Play or pause with the button or **Space**, and drag the seek bar to move through the video.

## Trim

Click **Trim**, drag the start and end handles, then save. The trimmed copy is saved to the location you choose; the original is not changed.

## Export as GIF

Click **Export GIF**, choose **Low quality** (8 frames per second, up to 640 pixels wide) or **High quality** (15 frames per second, up to 1280 pixels wide), then **Save as** or **Copy**. GIFs loop and include at most the first 30 seconds of the trimmed range.
