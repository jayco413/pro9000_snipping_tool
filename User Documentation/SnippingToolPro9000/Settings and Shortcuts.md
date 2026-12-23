# Settings and Shortcuts

Open Settings with the gear button in the main window, or from the notification area icon's menu.

## Settings

| Setting | What it does |
| --- | --- |
| Use the Print Screen key to open a snip | Print Screen opens the snip overlay while the app runs. Turned on by the installer. |
| Use Windows+Shift+S and Windows+Shift+R | Windows+Shift+S opens the snip overlay and Windows+Shift+R starts a recording here, instead of in the screenshot tool built into Windows, while the app runs. Turned on by the installer. |
| Automatically copy changes | Copies screenshots to the clipboard as you mark them up. |
| Automatically save original screenshots | Saves every snip as a PNG. **Change** picks the folder. |
| Ask to save edited screenshots | Asks before closing a tab with unsaved markup. |
| Open new captures in a new window | Off (default): each new capture opens as a new tab in the window you used last. On: each opens in its own window. |
| Add border to each screenshot | Adds an outline in the chosen color and thickness (1 to 20 px). |
| Detect text in screenshots | Scans snips for text and shows the Text actions button. |
| Remove line breaks from copied text | Joins lines when copying from Text extractor or Text actions. |
| Color picker format | HEX, RGB or HSL: the format copied to the clipboard when you pick a color. The color tab shows every format. |
| Recording settings | Auto-copy, auto-save and its folder, ask to save, and whether the microphone and system audio start on. |
| Continue previous session | Keeps open tabs, including unsaved markup and recordings, when the last window closes and reopens them next time. On by default. |
| Keep running in the notification area | Keeps the app in the notification area after the last window closes, so hotkeys keep working. |
| Global keyboard shortcuts | Turns the system-wide shortcuts below on or off. |
| App theme | Light, dark or follow Windows. |

## Global hotkeys

| Shortcut | Action |
| --- | --- |
| Ctrl+Shift+Alt+S | New snip |
| Ctrl+Shift+Alt+R | New screen recording |
| Ctrl+Shift+Alt+T | Text extractor |
| Ctrl+Shift+Alt+C | Color picker |
| Print Screen | New snip (when turned on) |
| Windows+Shift+S | New snip (when turned on) |
| Windows+Shift+R | New recording (when turned on) |

An administrator can change the global hotkeys in `appsettings.json` next to the app. If another app already uses one of these shortcuts, a notification lists the shortcuts that could not be registered.

## Main window shortcuts

| Shortcut | Action |
| --- | --- |
| Ctrl+N or Alt+N | New capture of the selected kind (snip, recording, text or color) |
| Ctrl+T | New tab |
| Ctrl+W or Ctrl+F4 | Close tab |
| Ctrl+Tab / Ctrl+Shift+Tab | Next / previous tab (also Ctrl+Page Down / Ctrl+Page Up) |
| Ctrl+Alt+1 to Ctrl+Alt+9 | Go to tab 1-8, or the last tab (not while typing in a text tab, where these keys can type characters) |
| Ctrl+Shift+N | New window |
| Ctrl+Shift+W | Close window |
| Alt+M | Choose snip mode |
| Alt+D | Change delay |
| Ctrl+O | Open a file |
| Ctrl+S | Save |
| Ctrl+C | Copy (in a text tab: the selection, or all text) |
| Ctrl+P | Print |
| Ctrl+Z / Ctrl+Y | Undo / redo |
| Ctrl+R | Show or hide the ruler |
| Mouse wheel, Ctrl+Plus / Ctrl+Minus | Zoom in / out |
| Ctrl+0 / Ctrl+1 | Fit to window / actual size |
| Delete | Delete the selected shape |
| Enter / Esc | Apply / cancel crop; Esc also leaves the current tool |
| Space | Play or pause a video |

## Command line

| Switch | Action |
| --- | --- |
| `--snip [rectangle\|freeform\|window\|fullscreen\|scrolling]` | Start a snip, optionally in a given mode |
| `--record [rectangle\|window\|fullscreen]` | Start a screen recording, optionally in a given mode |
| `--text` | Start the text extractor |
| `--color` | Start the color picker |
| `--background` | Start in the notification area without opening a window |
| *file path* | Open an image or video |

If the app is already running, the switches are passed to the running copy.
