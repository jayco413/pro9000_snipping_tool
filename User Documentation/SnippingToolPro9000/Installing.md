# Installing

## Install

1. Run `SnippingToolPro9000-Setup.msi`.
2. Click **Yes** when Windows asks for permission. The app installs for everyone on the PC, in a `Snipping Tool Pro 9000` folder under Program Files.
3. Open **Snipping Tool Pro 9000** from the Start menu.

## Screenshot keys and starting with Windows

The installer makes Snipping Tool Pro 9000 handle Windows' screenshot keys instead of the screenshot tool built into Windows:

| Key | Opens |
| --- | --- |
| Print Screen | A new snip |
| Windows+Shift+S | A new snip |
| Windows+Shift+R | A new recording |

The keys only work while the app is running, so the installer also starts it in the notification area whenever anyone signs in to Windows. The keys are turned on for each person the first time the app runs for them. To give a key back to Windows, turn off **Use the Print Screen key to open a snip** or **Use Windows+Shift+S and Windows+Shift+R** in Settings; your choice is kept when you update. To stop the app starting at sign-in, turn it off in **Task Manager** > **Startup apps**. The startup entry is shared by everyone on the PC, so turning it off there needs administrator permission and affects every user.

To install without taking over the keys, run the installer from a command prompt with `msiexec /i SnippingToolPro9000-Setup.msi TAKEOVERKEYS=0`. Later updates keep that choice unless you pass `TAKEOVERKEYS=1`. The app still starts at sign-in, so the Ctrl+Shift+Alt shortcuts keep working.

The installer includes everything the app needs; .NET does not have to be installed separately. The installer is not code-signed, so Windows SmartScreen may warn about it: choose **More info** > **Run anyway**.

## Pin to the taskbar

Start the app, right-click its taskbar button and choose **Pin to taskbar**. You can also right-click it in the Start menu and choose **Pin to taskbar**.

## Update

Run the installer for the newer version. It replaces the old version and keeps your settings. Close the app from the notification area first, or Windows will ask to close it for you.

## Uninstall

Open **Settings** > **Apps** > **Installed apps**, find **Snipping Tool Pro 9000**, and choose **Uninstall**. The screenshot keys go back to Windows and the app no longer starts at sign-in. Your saved screenshots and recordings are not removed. Settings stay in `%LOCALAPPDATA%\SnippingToolPro9000` until you delete that folder.
