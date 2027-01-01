# Theming

| File | Holds |
|---|---|
| `App.axaml` | The order of the resources and styles, and the converters |
| `Themes/Colors.axaml` | The brushes, for the light and the dark theme |
| `Themes/Icons.axaml` | The icons, as path data |
| `Themes/ScrollBars.axaml` | Scroll bars as in Windows 11 |
| `Themes/Controls.axaml` | Text, buttons, cards, badges, flyouts, side tabs, the tree of characters, timeline lines and pins, rows of the audio graph |
| `Themes/Windows.axaml` | The window, the title bar and the caption buttons |
| `AppTheming.cs` | Applies the theme, accent color and transparency settings |
| `Views/WindowTheming.cs` | The blur and the tint of a window |

## Colors

- Use `{DynamicResource ...}` for a brush, so that it follows a change of the theme.
- A new brush goes into both theme dictionaries in `Colors.axaml`.
- `NarratorBrush` is the narrator in the audio graph. `LaneColors` calculates the colors of the characters for both themes, and
  they start again after the last one. A character without a voice is grey, unless it tells a chapter (`LaneBrushes`).
- For the accent color, use `AccentTextBrush` for text and icons, and the class `primary` for a button.

## The accent color

Fluent reads the OS accent color as `SystemAccentColor` and 6 shades of it. A custom color writes these 7 keys to the
application resources, which come before the theme's. To go back, `AppTheming.SetAccent(app, null)` removes them
(`ThemingTests`).

## The transparent window

A window with the class `chrome` calls `WindowTheming.Apply(this)` in its constructor.

| OS setting | Window |
|---|---|
| Transparency effects on, with blur | The blurred desktop under the theme tint; the setting gives the see-through share |
| Transparency effects on, no blur | Almost solid, because a sharp desktop behind text is hard to read |
| Transparency effects off | The class `solid`: the theme background |

`WindowTheming` checks the OS setting again when a window becomes active. Each card on the window is a half-transparent
brush, such as `ListCardBackgroundBrush`, so the tint shows through it.

## The title bar

The content extends into the title bar. Avalonia draws the caption buttons in the right 139 px of it. `MainWindow.axaml`
keeps this space free, and the rest of the bar moves the window. Set `IsHitTestVisible="False"` on text in the bar.

- `Button.caption`: a button beside the caption buttons, 45 x 30 px, with a `Path` glyph of 1 px lines.
- `Button.titleBar`: a button at the left of the bar.

## Buttons

| Class | Use |
|---|---|
| `primary` | The one main action of a dialog, a page or a drawer; also with `toolbar`, for an icon |
| `dialog` | The other buttons of a dialog |
| `icon`, `icon active` | An icon with a box, beside a text button; `active` while a choice leaves something out |
| `toolbar`, `toolbar small` | An icon, with a tooltip that says what it does |
| `toolbar active` | An icon button whose filter is on |
| `link` | Text that opens another page |
| `tile`, `tile selected` | A large icon with its name below it, such as a book; `selected` while the drawer shows it |
| `quiet` | A `ComboBox` that looks like text until it is open |

## The app icon

Replace `Assets/app-icon.ico` (16 to 256 px) and its source, `Assets/app-logo.svg`. The title bar draws the same lines:
`LogoLines` in `Themes/Icons.axaml`, with `LogoBrush` in `Themes/Colors.axaml`.
