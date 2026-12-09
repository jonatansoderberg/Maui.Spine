# Issue #961 — Platform defaults: title typography, Mac one-row title bar, Android leading title, Windows window

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/961
**Branch:** issue/961-platform-defaults
**Status:** Completed

Steps C1 and C2 of `docs/plans/out-of-the-box.md` (#924), as decided on 2026-12-09.

## Plan

A new app looks like its platform without settings. Four defaults change and the header title gets a typography of
its own when the app gives it none. Each old behaviour stays one option away.

## Changes

- `PagePresenter`: without a `HeaderBarTitle` style in the app's resources the title label takes the platform's
  typography: 17 pt bold on iOS, 22 sp regular on Android, 15 pt bold with the Mac idiom (17 in a window scaled to
  match iPad, drawn at 77 %), 14 pt bold in a header bar on Windows. A style with the key replaces it, as before.
- `NavigableDefaults.PlatformTitleAlignment()`: `TitleAlignment.Left` on Windows, Android and Mac Catalyst,
  `Center` on iOS. Used by `RegionDefaults` and `TabDefaults`; `SheetDefaults` keeps `Center`.
- `MacOS.UnifiedTitleBar` defaults to true.
- `Windows.IsMaximizable` and `Windows.PersistWindowPosition` default to true.
- Wiki: `macos-options.md` (the one-row section now describes the default), `windows-options.md` (two defaults).

## Decisions

- **The Windows title bar is not changed.** The plan said "the header bar in the caption row"; asked again with the
  right picture of today (Spine's `TitleBar` control already is one row), the owner kept it.
- **The Mac title is at the leading edge by default.** It was not asked separately: a centred title in a unified
  toolbar is not the Mac's look, and `UnifiedTitleBar`'s own documentation says a leading title reads like a
  toolbar's. A page or an app sets `TitleAlignment.Center` to keep the centre.
- **Bold, not semibold.** MAUI's `FontAttributes` has no semibold; the platform's titles are semibold on iOS and the
  Mac. Bold is the nearer of the two weights there are.
- **Sheets keep a centred title on every platform.** A Material bottom sheet has no title of its own to follow.
- **`HeaderBarLargeTitle` is untouched**: it already takes the platform's large-title size and weight.

## What changes for an existing app

- Without a `HeaderBarTitle` style: the title becomes bold (regular before) at the sizes above. All nine apps read
  for the plan define the style, so none of them changes.
- Android: a title that relied on the default moves from the centre to the leading edge.
  `options.RegionDefaults.TitleAlignment = TitleAlignment.Center` puts it back.
- Mac: two rows become one and the title moves to the leading edge. `options.MacOS.UnifiedTitleBar = false` and
  `TitleAlignment.Center` put them back.
- Windows: the window can be maximized and opens where it was closed. `IsMaximizable = false` and
  `PersistWindowPosition = false` put it back.

## Checked

- `Plugin.Maui.Spine` builds for `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst`.
- Seen with the Showcase's own `HeaderBarTitle` style switched off for the run: iPhone 17 Pro simulator (17 pt bold,
  centred), a Pixel emulator (22 sp regular at the leading edge, after the back arrow) and the Mac (one row: window
  buttons, back, the title at the leading edge).
- Not seen: Windows (not built here either), a tab host, a large title beside the new default, TV.

## Follows when other PRs have merged

**Done in #981** (`issues/981-merged-pr-followups.md`), after the other PRs merged. The list is kept as it was written.

Two files were left as they are on master, because #925, #953 and #936 change the same lines:

- `docs/wiki/regions.md`: the "Platform defaults" table gets a row per platform (iOS `Center`; Android, Mac
  Catalyst and Windows `Left`), the note under it goes, and a paragraph says that without a `HeaderBarTitle` style
  the title has the platform's typography (17 pt bold on iOS, 22 sp regular on Android, 15 pt bold on the Mac,
  14 pt bold in a header bar on Windows). "The title's style" (added by #925) says the label has no font of its
  own; that sentence changes too.
- `samples/MauiSpineSampleApp/MauiProgram.cs`: the `RegionDefaults.TitleAlignment` block (Android and Windows
  `Left`, else `Center`) has to go: it keeps the Showcase's title centred on the Mac, against the new default.
  `Windows.PersistWindowPosition = true` and `Windows.IsMaximizable = true` repeat the defaults and can go too.
