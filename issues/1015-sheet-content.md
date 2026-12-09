# Issue #1015 — Sheet content: background, default detents, a detent that fits the content (B4)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1015
**Branch:** issue/1015-sheet-content
**Status:** Completed

Step B4 of `docs/plans/out-of-the-box.md`.

## Plan

Decided 2026-12-09: the whole package. A sheet shows its own surface unless the page sets a background; the app's
usual detents once; a detent that fits the content; no new padding constant. Grabber and corner radius are not in
this step.

## Changes

- `SheetDetent.FitContent` (`"FitContent"`, preset `FitContentDetent`, `IsFitContent`): the height the sheet's
  content needs, capped at the largest sheet. `SheetFit` measures it: what the sheet's region has around the
  page's content (header bar, top padding, footer, safe area) plus the content at its natural height, a
  `ScrollView`'s content with its insets and the space after the last row. It measures again when the content's
  measure is invalidated or its size changes, and when another page comes to the front.
  - iOS 16+ and Mac Catalyst: a custom detent that reads the fitted height (less the bottom safe area, which a
    custom detent leaves out); `InvalidateDetents` inside `AnimateChanges` when it changes. On the Mac the fitted
    height is also the sheet's preferred content size. iOS 15 has no custom detents: `Medium`.
  - Android: the behaviour's peek height, half-expanded ratio and expanded offset are set again from the fitted
    height, plus what the sheet has around the region (the handle).
  - Windows: not changed. A detent that is neither a percentage nor a height resolves to `Medium` there.
- `SheetDefaults.AllowedDetents` and `InitialDetent`: the detents of a sheet that lists none
  (`SheetDetent.WithDefaults`, `SheetDetent.Resolve`). Nothing set: `Medium`, as before.
- `SheetDefaults.BackgroundColor` and `DarkBackgroundColor`: the sheet's surface (the sheet view on iOS and the
  Mac, the Material shape's fill on Android, the sheet's brush on Windows). **Withdrawn before release in #1021**,
  with the Showcase sample "With its own background": the owner decided that sheets have no background of their
  own, so a sheet keeps the platform's surface and Spine has no setting that colours it.
- Showcase: "As tall as its content" (`FitSheetPage`, with buttons that add and remove a line) and "With its own
  background" (`TintedSheetPage`) on the Bottom sheets page. `BackgroundPageOverlay.Dimmed` removed from three
  sheets; top paddings of 24 removed from two; the bottom paddings of two scrolling sheets removed (Spine's 24
  after the last row would have added to them since #1013).
- Docs: `docs/wiki/sheets.md` ("A sheet as tall as its content", "The app's usual detents", "The sheet's
  background", the recommended markup under "Layout inside a sheet"), a line in `upgrading.md`, the plan.
- Tests: `SheetDetentTests` in `Plugin.Maui.Spine.Core.Tests` (parsing, defaults, resolution).

## Seen

- iPhone 17 Pro simulator (iOS 26.4, light): the fitted sheet ends 64 points below its last control at the bottom of
  the screen (24 after the last row, the 34-point home indicator inset and the 6 points an iOS 26 sheet floats
  above the screen's edge); two lines added made it 56 points taller (two 20-point lines with 8 between). It
  opens at the fitted height.
- The same sheet with a red implicit `Page` style (`ApplyToDerivedTypes`) in the Showcase: the page behind is
  red, the sheet is its own glass surface with the red showing through it, not a red page.
- A sheet page with `BackgroundColor` set keeps it: the colour fills the page's area, below the header bar and
  above the home indicator strip, which stay the sheet's surface.
- Pixel 10 Pro emulator (dark): the fitted sheet ends 47.7 points below its last control at the bottom of the screen
  (24 after the last row and the 24-point gesture bar inset); one line added made it one line taller.

Not seen: dark mode on the iPhone, `SheetDefaults.BackgroundColor` and the default detents in a running app (unit
tests only for the detents), a fitted sheet with a footer, with the keyboard up, or beside a second detent, iOS 15,
Mac Catalyst (built, not run) and Windows (not built).

## Decisions

- **The name is `FitContent`**: a detent constant like the other four, usable in the attribute and in
  `ISheetDetentsProvider`, and it says what the height follows.
- **Nothing tells a style's background from the page's own.** The step set out to keep an app's implicit `Page`
  style out of sheets. It does not reach them: a `SpinePage` is a `ContentView`, which an implicit `Page` style
  does not match, and the sheet's region is not inside the host page, so Spine's own look-up of the page's colour
  stops at the sheet. Checked with a red implicit `Page` style. So the rule is the plain one: a
  `BackgroundColor` on the sheet page is the page's own, however it was set, and without one the surface shows.
  The `SheetPage` style two apps carry has nothing left to undo.
- **Measured after layout, not before.** The region is sized by the platform, so the first measurement comes with
  the sheet's first layout, as it starts to rise. A region that has been resized around content MAUI has not yet
  arranged is a layout half done: the last answer stands until the content follows, which keeps the height from
  chasing itself.
- **Windows waits.** The popup's resizing could not be built or run here; `Medium` is the documented fallback.
