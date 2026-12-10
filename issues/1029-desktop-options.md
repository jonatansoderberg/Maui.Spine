# Issue #1029 — Desktop options in one place: tray icon, close to background and window sizes for Mac and Windows (C10)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1029
**Branch:** issue/1029-desktop-options
**Status:** Completed

## Plan

Step C10 of `docs/plans/out-of-the-box.md`, decided as "everything shared goes on `options.Desktop`".

- `DesktopOptions` gets nullable `ShowTrayIcon`, `TrayIconSvg`, `TrayIconTooltip`, `CloseToBackground`, `InitialWidth`, `InitialHeight`, `MinWidth`, `MinHeight`, beside `Backdrop` and `FitWindowToContent`.
- "The platform's option when set, else the desktop's, else the platform's default", as `WindowsBackdrop` / `MacBackdrop` already do. The platform options keep their public types (`bool`, `int`), so "set" is remembered in a nullable field behind each.
- The Mac gets `InitialWidth` / `InitialHeight` and `MinWidth` / `MinHeight`. Find out what macOS restores by itself and define the initial size from that.
- The resolution is a small file without dependencies, linked into the Core tests.
- Windows cannot be built or run here: the Windows code only switches to the resolved values.

## Changes

- `Core/DesktopSetting.cs`: `Resolve(platform, common, fallback)` for values and for text (an empty platform text counts as not set).
- `SpineOptions.DesktopOptions`: the eight new members. `SpineOptions`: internal `WindowsShowTrayIcon`, `WindowsCloseToBackground`, `WindowsTrayIconSvg`, `WindowsTrayIconTooltip`, `WindowsInitialWidth` / `Height`, `WindowsMinWidth` / `Height` and the same eight for the Mac.
- `WindowsPlatformOptions`: `InitialWidth`, `InitialHeight`, `MinWidth`, `MinHeight`, `CloseToBackground` and `ShowTrayIcon` keep their type and default and remember whether the app assigned them.
- `MacOSPlatformOptions`: `ShowTrayIcon` and `CloseToBackground` remember whether they were assigned; new `InitialWidth`, `InitialHeight`, `MinWidth`, `MinHeight` (`int?`).
- `SpineApplication.Windows.cs` and `SpineApplication.MacCatalyst.cs` read the resolved values.
- Mac: `ApplyWindowSizes` on every adoption of the AppKit window. The minimum goes to MAUI's `Window.MinimumWidth` / `MinimumHeight` and to `setContentMinSize:`; the initial size goes to `setFrame:display:animate:` once.
- Showcase: the tray icon, close-to-background and the minimum size moved to `options.Desktop`; `SPINE_SHOWCASE_WINDOW=900x700` gives the Mac an initial size for a check; script steps `quit`, `closewindow` and `window`.
- Tests: `DesktopSettingTests` (five).
- Docs: "Both desktops at once" in `macos-options.md` and `windows-options.md`, "The window's first and smallest size" in `macos-options.md`, the tray sample in `shortcuts.md`, a line in `upgrading.md`, the plan.

## Decisions

- **macOS restores the window by itself, so the Mac's initial size is applied once.** Measured with the Showcase: started with an initial size, quit from the app, started again without one: same frame. (A killed process does not save its frame.) So the size is applied at the first start and at the first start after the option's value changes; the applied value is kept in the app's preferences (`spine.mac.initial-window-size`). Windows already behaves this way through `PersistWindowPosition`.
- **The size is given 0.3 s after the window comes on screen** (and checked once more at 1 s). Given at the first AppKit notification it was lost: UIKit placed the window again afterwards (seen: the frame went back to the restored one).
- **Spine sets the AppKit minimum itself.** With only UIKit's size restrictions, 400 points became an AppKit minimum of 238 in the Showcase (scaled to match iPad), which is 309 of the app's points; 308 AppKit points is right. `setContentMinSize:` is re-applied on every adoption, and read back as 308 after five seconds and after a resize.
- **Sizes are in the app's points on both desktops**, as `WindowSizeMenu` already treats them.
- **`TrayIconPath` stays per platform**: the two take different file kinds (an `.ico` on Windows).
- **No app's sizes were moved**, and the Mac's default stays "the size macOS gives": an app that sets nothing sees no change.
- **Not checked:** Windows was neither built nor run. On the Mac the minimum was read from the window, not tried with a drag (driving the pointer needs an approval nobody was there to give), and the menu-bar icon was confirmed as the app's status-bar window (34 by 33 points in the menu bar), not in a picture: the menu bar is drawn outside the app's windows and a screen picture at night showed none.
