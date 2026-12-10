# Issue #1027 — iOS, Mac: an open sheet keeps the old theme's surface when the theme changes

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1027
**Branch:** issue/1027-sheet-theme-surface
**Status:** Completed

## Plan

Found in the check of master before the next release: the Mac had not been run since A11, so the sample app was
run there and on the iPhone simulator through sheets, rows, icon buttons, page ends and theme changes.

A sheet's view controller got `OverrideUserInterfaceStyle` once, at presentation. After #1025 the sheet's content
follows a theme change, the card did not: on an iPhone a sheet opened in the light theme showed white text on its
light glass. Keep the style in step with the theme while the sheet is open.

## Changes

- `SpineSheetViewController.ApplyTheme()` sets the style on the controller and on the presentation's container
  view. It runs when the sheet is made, when it appears, and at every `RequestedThemeChanged` while it is open
  (the handler is held in a field: the event is weak; it is removed when the sheet has disappeared).
- Sample app: `SPINE_SHOWCASE_DO` runs steps on the page `SPINE_SHOWCASE_PAGE` opened (`wait`, `theme`, `sheet`,
  `close`, `back`, `scroll`, `scrollend`), so the Mac app can be checked by a script that only takes pictures.
- Plan: D11's row says what is fixed and what is left.

## Seen

- iPhone 17 Pro simulator (iOS 26.4): the content-fitting sheet through light to dark to light to dark and closed:
  the glass is dark in the dark theme and light in the light one, the text readable throughout. Before: light
  glass, white text.
- Mac Catalyst: the content-fitting sheet and the editing sheet through the same changes; opened, closed and
  opened again.
- The same script on the code before #1025 (Mac and simulator): the sheet's text kept the old theme too, so
  #1025 was an improvement on the Mac and half of one on the iPhone.
- Every test project but the live voice tests passes locally in Release: 21 projects, 1 933 passed, 48 skipped.

## Decisions

- **The segmented control behind the sheet is not fixed here.** A `SegmentedControl` on the page under a sheet
  keeps the old theme's look after a change made while the sheet was open, also after the sheet has closed. The
  code before #1025 does the same, and the control takes its colours from UIKit, not from Spine: it belongs to
  D11's "sheets that do not follow a theme change", with this as its evidence.
- **Not checked:** a tab page (the sample app has no tab host), Windows, Android (no Android code changed).
