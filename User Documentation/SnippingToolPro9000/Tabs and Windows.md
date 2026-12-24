# Tabs and Windows

Every capture opens in its own tab, so a new snip never replaces one you are still working on. Tabs work like the tabs in a web browser.

## Kinds of tab

| Tab | What it shows | Toolbar |
| --- | --- | --- |
| Picture | A screenshot or opened image, with the markup tools. | Undo, markup tools, zoom, save, copy, share, more. |
| Video | A screen recording or opened video, with play, trim, GIF export and compression. | Trim, Export GIF, Compress, save, copy, share, more. |
| Text | Text from the text extractor in a text area you can select, correct and copy. Word, character and line counts show on the left. | Save as a text file, copy (the selection, or all text when nothing is selected), share, more. |
| Color | A color from the color picker, as a large swatch with every common notation. See [Text and Color Tools](Text%20and%20Color%20Tools.md). | Copy (in the format chosen in Settings), more. |
| New tab | An empty tab. The next capture goes into it. | None. |

The tab shows the file name once the capture is saved or was opened from a file; otherwise it shows the kind and time, such as *Snip 2:41 PM*. A color tab shows the color's HEX value. Hover over a tab to see its full path.

## Where new captures go

- A capture goes into a new tab in the window you used last, or into the active tab if that tab is empty.
- Turn on **Open new captures in a new window** in Settings to give each capture its own window instead.
- Dragging files onto a window opens one tab per file. **Ctrl+O** with several files does the same, unless **Open new captures in a new window** is on, which gives each file its own window.
- A capture started with a shortcut key while no window is open opens a window for it.

## Working with tabs

| To | Do this |
| --- | --- |
| Open a new tab | Select **+** next to the tabs, or press **Ctrl+T**. |
| Switch tabs | Select a tab, press **Ctrl+Tab** / **Ctrl+Shift+Tab** (or **Ctrl+Page Down** / **Ctrl+Page Up**), or **Ctrl+Alt+1** to **Ctrl+Alt+8** for a position and **Ctrl+Alt+9** for the last tab. |
| Close a tab | Select its **X**, middle-click it, or press **Ctrl+W** (or **Ctrl+F4**). Closing the last tab closes the window. |
| Close several tabs | Right-click a tab and choose **Close other tabs** or **Close tabs to the right**. |
| Reorder tabs | Drag a tab left or right along the tab bar. |
| Move a tab to its own window | Drag it off the tab bar and drop it anywhere, or right-click it and choose **Move to new window**. Dragging away the only tab in a window moves the window. |
| Move a tab to another window | Drag it onto the other window and drop it; it lands where you drop it on that window's tab bar. |
| Open a new window | Press **Ctrl+Shift+N**, or choose **New window** from **See more** (**...**). |
| Close the window | Press **Ctrl+Shift+W**, or use the window's close button. |

When there are more tabs than fit, they shrink to a minimum width and arrows appear at each end of the tab bar. Scroll the mouse wheel over the tabs to move along them.

A dot (●) in place of a tab's **X** means it has unsaved changes: markup, a recording, or edits to extracted text that have not been saved. Hover over the tab to get the **X** back.

## Continue previous session

With **Continue previous session** on (the default), closing the last window, exiting from the notification area, or signing out of Windows keeps every open tab. The next time a window opens, the tabs come back in the same windows, in the same order, with the same tab active. This includes unsaved markup and unsaved recordings. Markup comes back editable, but undo history starts again.

When the setting is off, or when you close a window while other windows are still open, the window's tabs close. If **Ask to save edited screenshots** or **Ask to save unsaved recordings** is on, each unsaved tab asks first; a text tab you have edited always asks. **Cancel** stops the window from closing.

Kept tabs stay on disk until the last window next closes, so if the app or Windows stops unexpectedly they are still there next time. After a crash you get the tabs as they were when they were last kept, so tabs you closed or saved since then can come back. If the tabs can't be kept (for example, the disk is full), a message says so and the window stays open. If you turn **Continue previous session** off while tabs are being kept, they still come back once, so that unsaved work is never thrown away without asking.
