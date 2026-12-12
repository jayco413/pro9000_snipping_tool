# Text and Color Tools

## Text extractor

Text extraction is its own kind of capture: instead of a picture, you get a text tab.

1. In the main window select the **Text extractor** button (next to Snip and Record) and click **New**, press **Ctrl+Shift+Alt+T** from anywhere, or select **Text extractor** on the snip overlay's toolbar.
2. Drag around the text.
3. The recognized text is copied to the clipboard and opens in a new text tab.

In the text tab the text is in an ordinary text area: select any part of it, fix recognition mistakes (edited text shows the unsaved dot on its tab and asks to be saved when you close it), and copy it with **Ctrl+C** (the selection, or all text when nothing is selected). **Save** writes a `.txt` file and **Share** sends one. The bar shows word, character and line counts.

Text recognition runs on your device using the Windows OCR engine for your display language.

## Text actions

When **Detect text in screenshots** is on, a **Text actions** button appears on snips that contain text. In Text actions:

- Recognized words are highlighted. Drag across words to select them.
- **Copy all text** copies everything; **Copy selected** (or **Ctrl+C**) copies the selection. **Ctrl+A** selects all words.
- **Quick redact** blacks out email addresses, phone numbers or both. Redactions are shapes, so they can be undone or moved.

**Remove line breaks from copied text** in Settings joins all lines into one.

## Color picker

Picking a color is its own kind of capture too: you get a color tab.

1. In the main window select the **Color picker** button and click **New**, press **Ctrl+Shift+Alt+C** from anywhere, or select **Color picker** on the snip overlay's toolbar.
2. A magnifier follows the pointer and shows the color under it. Scroll or press **Ctrl+Plus** and **Ctrl+Minus** to zoom the magnifier.
3. Click, or press **Enter**, to pick the color.

The color is copied to the clipboard in the **Color picker format** chosen in Settings (HEX `#0C0C0C`, RGB `rgb(12, 12, 12)` or HSL `hsl(0, 0%, 5%)`) and opens in a new color tab. The tab's title is the color's HEX value.

The color tab shows a large swatch and these notations, each with a copy button (you can also select part of any value and press **Ctrl+C**):

| Notation | Example for red |
| --- | --- |
| HEX | `#FF0000` |
| HTML name | `red`, or `None (nearest: …)` when the color has no CSS/HTML name |
| RGB and RGB % | `rgb(255, 0, 0)`, `rgb(100%, 0%, 0%)` |
| HSL | `hsl(0, 100%, 50%)` |
| HSV / HSB | `hsv(0, 100%, 100%)` |
| CMYK | `cmyk(0%, 100%, 100%, 0%)` (a simple conversion without a print profile) |
| Decimal | `16711680` |
| Float (0-1) | `1, 0, 0` |
| C# / WPF | `Color.FromRgb(255, 0, 0)` |
| Win32 COLORREF | `0x000000FF` (blue, green, red order) |
| Contrast on white / black | The WCAG contrast ratio, with AAA (7:1 or more), AA (4.5:1 or more) or Fails for normal-size text |

Under the swatch are **Tints and shades** (the color mixed with white and with black; select one to copy its HEX) and the **Complementary** color (select to copy).
