# Windows Platform Options

Spine exposes a rich set of Windows-specific settings under `SpineOptions.Windows`. All properties only take effect on the Windows platform and are silently ignored on other targets.

---

## Configuration

Set options in `MauiProgram.cs`:

```csharp
builder.UseSpine(options =>
{
    options.AddAssembly(typeof(MauiProgram).Assembly);
    options.AppTitle = "My App";

    options.Windows.Backdrop = WindowBackdrop.Mica;
    options.Windows.BottomSheetBackdrop = WindowBackdrop.Acrylic;
    options.Windows.InitialWidth  = 500;
    options.Windows.InitialHeight = 800;
    options.Windows.MinWidth      = 400;
    options.Windows.MinHeight     = 400;
    options.Windows.IsResizable   = true;
    options.Windows.StartupPosition = WindowStartupPosition.Center;
    options.Windows.ShowInTaskbar = true;
    options.Windows.ShowTrayIcon  = true;
    options.Windows.TrayIconSvg   = "app_icon.svg";
    options.Windows.CloseToBackground = true;
    options.Windows.TrayIconTooltip = "My App";
});
```

An app that also runs on the Mac sets the tray icon, its tooltip, close-to-background and the window's sizes once, under `options.Desktop`: see [Both desktops at once](#both-desktops-at-once-optionsdesktop).

---

## Both desktops at once: `options.Desktop`

An app for Windows and the Mac sets what the two share once, under `options.Desktop`:

```csharp
builder.UseSpine(options =>
{
    options.Desktop.ShowTrayIcon = true;          // the Windows tray and the Mac's menu bar
    options.Desktop.TrayIconSvg = "app_icon.svg";
    options.Desktop.TrayIconTooltip = "My App";
    options.Desktop.CloseToBackground = true;     // closing hides the window on both
    options.Desktop.InitialWidth = 900;           // the size at the first start
    options.Desktop.InitialHeight = 700;
    options.Desktop.MinWidth = 400;               // the smallest the window can be made
    options.Desktop.MinHeight = 400;
});
```

| `options.Desktop` | Type | Not set (`null`) |
|---|---|---|
| `Backdrop` | `WindowBackdrop?` | Windows `Mica`, Mac `None` |
| `FitWindowToContent` | `bool?` | false |
| `ShowTrayIcon` | `bool?` | false |
| `TrayIconSvg` | `string?` | no SVG; the platform's `TrayIconPath` if it has one |
| `TrayIconTooltip` | `string?` | the app's name |
| `CloseToBackground` | `bool?` | false |
| `InitialWidth`, `InitialHeight` | `int?` | Windows 500 by 800; the Mac keeps the size macOS gives a new window |
| `MinWidth`, `MinHeight` | `int?` | the platform's own minimum |

**The platform's own option wins when it is set.** `options.Windows.CloseToBackground = false` under a desktop that says true leaves Windows closing as usual, and `options.MacOS.InitialWidth` / `InitialHeight` give the Mac another first size than Windows. A platform option the app never assigned takes the desktop's value; an empty tooltip or SVG name counts as not set. Options only one desktop has stay where they were (`Windows.StartInBackground`, `Windows.PersistWindowPosition`, `MacOS.InDockWhileOpen`, `TrayIconPath`).

Sizes are in the points the app lays out in, on both.

On the Mac the initial size means the first start only, as here with `PersistWindowPosition`: [macOS options](macos-options.md#the-windows-first-and-smallest-size) has the details.

---

## Window size and position

| Property | Type | Default | Description |
|---|---|---|---|
| `InitialWidth` | `int` | `500` | Initial window width in effective pixels (scaled with the display, as MAUI's sizes are). Not set, it is `options.Desktop.InitialWidth` |
| `InitialHeight` | `int` | `800` | Initial window height in effective pixels. Not set, it is `options.Desktop.InitialHeight` |
| `MinWidth` | `int` | `0` | Minimum window width in effective pixels (0 = no minimum). Not set, it is `options.Desktop.MinWidth` |
| `MinHeight` | `int` | `0` | Minimum window height in effective pixels (0 = no minimum). Not set, it is `options.Desktop.MinHeight` |
| `PersistWindowPosition` | `bool` | `true` | The window opens where it was closed, at the size it had. `false` opens it at `StartupPosition` every time |
| `StartupPosition` | `WindowStartupPosition` | `Center` | Where the window opens on first run |

### `WindowStartupPosition` values

| Value | Description |
|---|---|
| `TopLeft` | Top-left corner of the screen |
| `TopCenter` | Horizontally centered at the top |
| `TopRight` | Top-right corner of the screen |
| `CenterLeft` | Vertically centered on the left edge |
| `Center` | Centered on the screen (default) |
| `CenterRight` | Vertically centered on the right edge |
| `BottomLeft` | Bottom-left corner of the screen |
| `BottomCenter` | Horizontally centered at the bottom |
| `BottomRight` | Bottom-right corner of the screen |

---

## Window chrome

| Property | Type | Default | Description |
|---|---|---|---|
| `IsResizable` | `bool` | `true` | Whether the window border can be dragged to resize |
| `IsMaximizable` | `bool` | `true` | Whether the maximize button is shown. `false` suits a window of one size |
| `IsMinimizable` | `bool` | `true` | Whether the minimize button is shown |
| `IsAlwaysOnTop` | `bool` | `false` | Keep the window above all other windows |

The window opens without a visible focus. WinUI would give the first tab stop, usually the header bar's first button,
keyboard focus with its focus rectangle. Spine gives that first focus to the window's root view instead, which draws
none. Tab then goes to the first button with its rectangle, as in Windows' own apps.

---

## Taskbar and tray

| Property | Type | Default | Description |
|---|---|---|---|
| `ShowInTaskbar` | `bool` | `true` | Whether the window appears in the taskbar and Alt+Tab |
| `ShowTrayIcon` | `bool` | `false` | Show a system-tray icon. Not set, it is `options.Desktop.ShowTrayIcon` |
| `TrayIconSvg` | `string?` | `null` | SVG filename (e.g. `"app_icon.svg"`) rendered at runtime (the main package brings `Plugin.Maui.Spine.Svg`). Takes precedence over `TrayIconPath` when set. Not set, it is `options.Desktop.TrayIconSvg` |
| `TrayIconPath` | `string` | `"Resources/Raw/light_theme.ico"` | Path to a pre-built tray icon (relative to app package). Used when `TrayIconSvg` is null |
| `TrayIconTooltip` | `string` | `""` | Tooltip text when hovering the tray icon. Empty, it is `options.Desktop.TrayIconTooltip` |
| `CloseToBackground` | `bool` | `false` | Hide the window instead of exiting when closed. Not set, it is `options.Desktop.CloseToBackground` |
| `StartInBackground` | `bool` | `false` | Start with the window hidden, only the tray icon (needs `ShowTrayIcon`) |

### Starting in the tray

An app started at login should not open its window. Pass an argument from the login entry and set
`StartInBackground` from it; a start by the user shows the window as before:

```csharp
// The Run value (HKCU\...\CurrentVersion\Run) is "<exe>" --background
options.Windows.StartInBackground = Environment.GetCommandLineArgs().Contains("--background");
```

The window is created as usual, cloaked until its first activation, then hidden as `CloseToBackground` hides it, so it
never flashes. A click on the tray icon, or starting the app again (single instance), shows it.

An app that COM starts (`-RegisterProcessAsComServer`, the widget board's provider in [widgets](widgets.md#windows)) starts
hidden the same way, with or without a tray icon, and without taking focus from the app that asked for it. Starting the app
again shows its window.

### Tray icon setup

Enable the tray icon and pair it with `CloseToBackground` to allow the user to restore the app from the tray.

**Preferred approach — SVG rendered at runtime**:

```csharp
options.Windows.ShowTrayIcon      = true;
options.Windows.TrayIconSvg       = "app_icon.svg";
options.Windows.TrayIconTooltip   = "My App";
options.Windows.CloseToBackground = true;
```

**Alternative — pre-built `.ico` file:**

```csharp
options.Windows.ShowTrayIcon      = true;
options.Windows.TrayIconPath      = "Resources/Raw/tray.ico";
options.Windows.TrayIconTooltip   = "My App";
options.Windows.CloseToBackground = true;
```

Tray menu items are populated automatically from shortcuts registered via `options.Shortcuts.UseHandler<MyHandler>()`, unless a shortcut passes `showInTray: false`. See [Shortcuts](shortcuts.md).

---

## Window backdrop

Spine supports Windows system backdrop materials (Mica and Acrylic) that adapt automatically to light/dark theme.

| Property | Type | Default | Description |
|---|---|---|---|
| `Backdrop` | `WindowBackdrop?` | `null` | System backdrop for the main app window. `null` takes `options.Desktop.Backdrop`, and without that `Mica` |
| `BottomSheetBackdrop` | `WindowBackdrop` | `None` | System backdrop for the bottom sheet surface |

An app for both desktops sets the backdrop once, for Windows and the Mac, with `options.Desktop.Backdrop`; the platform's own option, when set, wins over it:

```csharp
options.Desktop.Backdrop = WindowBackdrop.Acrylic;  // Windows and Mac Catalyst
options.Windows.Backdrop = WindowBackdrop.Mica;      // ...except Windows
```

### `WindowBackdrop` values

| Value | Effect |
|---|---|
| `None` | No system backdrop; the window uses a standard opaque background |
| `Mica` | Mica material (Windows 11+). Subtle desktop tint that follows the wallpaper |
| `Acrylic` | Desktop Acrylic material (Windows 10 1903+). Translucent frosted-glass look |

```csharp
options.Windows.Backdrop = WindowBackdrop.Mica;               // main window
options.Windows.BottomSheetBackdrop = WindowBackdrop.Acrylic;  // sheet surface
```

---

## Window sizes from the content

A page that suggests window sizes for its content (`SuggestWindowSizes` on its view model, see [macOS options](macos-options.md#window-sizes-from-the-content)) has them in the window's own system menu: right-click the title row (the header bar in the caption row, or Spine's title bar), or press Alt+Space. They sit above Close, after a separator, and the size the window has is checked. Commands (`WindowSize.IsCommand`, such as "Fit to content") come after the sizes behind a separator of their own, unchecked.

- A size is the window's client area in the app's points, as `WindowHeightFor(width)` measures it: the page's `ScrollView` content at that width, with what lies around it.
- Choosing one restores a maximised window, gives it that client size, and keeps its top left corner on the screen it is on. A size taller than the screen's work area is cut to it, and the page scrolls.
- The items are rebuilt each time the menu opens, so they follow the content; with no sizes the menu has only Windows' own items.
- `options.Windows.FitWindowToContent = true` (or `options.Desktop.FitWindowToContent = true` for both desktops): once at launch, when the first page's content does not fit, the window takes the suggestion for its width. A maximised window is left alone.
- `FitWindowToContent()` on the page view model fits it now, smaller or larger, as on the Mac.

| Property | Type | Default | Description |
|---|---|---|---|
| `FitWindowToContent` | `bool?` | `null` | Fit the window to the first page's suggestion at launch. `null` takes `options.Desktop.FitWindowToContent`, and without that false |

---

## Single-instance enforcement

| Property | Type | Default | Description |
|---|---|---|---|
| `AllowMultipleInstances` | `bool` | `false` | When `false`, a second launch redirects to the existing instance |

By default, only one instance of the app is allowed to run. A second launch activates the running instance and exits immediately. Set `AllowMultipleInstances = true` to allow side-by-side instances.

---

## Title bar (desktop header)

When `IsTitleBarVisible = true` (the default on Windows), Spine renders a custom `TitleBar` control that:

- Displays `SpineOptions.AppTitle` as the window title, and gives it to the window itself (taskbar, Alt+Tab) when the app hasn't set `Window.Title`
- Shows the current page's `Title` (from the ViewModel) as the subtitle
- Hosts the active page's `PageActions`: the leading one (back) before the title, and every trailing one after it, the first at the edge by the caption buttons, as the header bar orders them
- Keeps to the caption buttons' row: 32 points high, each action 46 × 32 like minimise, maximise and close, with their hover and press shades
- Holds the search field of a page with `[PageSearch]` in its centre, `TitleBar.Content` (see [Search](search.md#in-windows-title-bar))
- Passes its binding context, the root region (`CurrentRegionViewModel`, `PrimaryPageAction`, …), on to what is in `LeadingContent`, `Content` and `TrailingContent`, as an inherited context: a view with a binding context of its own keeps it. MAUI's `TitleBar` doesn't pass it on itself

| Property | Type | Default | Description |
|---|---|---|---|
| `SearchInTitleBar` | `bool` | `true` | Put the search field of a page that shows the title bar in `TitleBar.Content`. Whatever the app has put there is kept and comes back when no page searches. `false` leaves `TitleBar.Content` to the app and shows the field in a row below the header bar instead |

```csharp
options.Windows.SearchInTitleBar = false; // the app owns TitleBar.Content; search goes in the row
```

> **Behaviour change.** `SearchInTitleBar` defaults to `true`. A page with `[PageSearch]` and the desktop defaults (title bar shown, header bar hidden) showed no search field before; it now shows one in the title bar. A page that shows both bars has its field move from the row below the header bar to the title bar. Set `SearchInTitleBar = false` to keep the earlier layout.

Spine creates the window's `TitleBar` itself. An app that replaces `Window.TitleBar` with its own should set `SearchInTitleBar = false`: otherwise Spine logs an error naming the page and the option (category `Plugin.Maui.Spine.Search`) and shows the field in the row instead.

The title bar follows the page it shows, the current page of the installed host's root region: with tabs the selected tab's, after `SetRootAsync` swaps the host the new host's. Its visibility (`IsTitleBarVisible`), the page actions at either end, the subtitle and the search field all change with a navigation, a tab switch or a host swap.

To globally disable the custom title bar in favor of Spine's in-page header bar:

```csharp
options.RegionDefaults.IsTitleBarVisible  = false;
options.RegionDefaults.IsHeaderBarVisible = true;
options.RegionDefaults.TitlePlacement     = TitlePlacement.HeaderBar;
```

The header bar then moves up into the title bar's row, beside the caption buttons: one row with the page's title in the app's `HeaderBarTitle` style and every page action, as a Mac window with `options.MacOS.UnifiedTitleBar` has. That is the way to give a Mac app's one-row header the same look on Windows; its buttons take clicks there, since Spine keeps the window's passthrough regions itself.
