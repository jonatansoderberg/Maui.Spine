# Issue #965 — Mac: header buttons show glass under the pointer, and are plain at rest by default

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/965
**Branch:** issue/965-mac-hover-glass (stacked on issue/961-platform-defaults)
**Status:** In Progress — built, not yet seen on the Mac

Asked by the owner on 2026-12-09, on seeing the header buttons in the Mac's title bar row: the plain icons two of the
apps use (`HeaderBarGlass.Transient`) should show their glass when the pointer is over them, not only on the click,
and the Showcase's back button, which has glass at rest, should behave the same way.

## Plan

1. Transient glass follows the pointer as well as the touch.
2. `Transient` becomes the Mac's default for pages, so the Showcase and a new app get it without a setting and the
   two apps can drop theirs.

## Changes

- `GlassExtensions.Apple.cs`: the tracker behind `GlassStyle.Transient` has a `UIHoverGestureRecognizer` next to the
  touch events. The glass shows while the button is pressed or hovered; a disabled button does not answer the pointer.
  The press path is the same events as before.
- `SpineOptions`: `PlatformHeaderBarGlass()` gives `Transient` on Mac Catalyst and `Regular` elsewhere, set in
  `RegionDefaultsConfig` and `TabDefaultsConfig`. `SheetDefaultsConfig` keeps `Regular`.
- XML comments of `GlassStyle.Transient` and `HeaderBarGlass.Transient`.
- Wiki: `glass-buttons.md`, `macos-options.md` (the one-row section and the finding about a translucent window).

## Decisions

- **The Mac default changes in Spine, not only in the Showcase.** The owner asked for the Showcase to behave like the
  two apps; the Showcase shows Spine's defaults, and the header bar is in the title bar row by default since #961, so
  the default is where the change belongs. `options.RegionDefaults.HeaderBarGlass = HeaderBarGlass.Regular` puts the
  glass back at rest.
- **Sheets keep `Regular`.** A sheet's buttons are not in the title bar row. The two apps set `Transient` for sheets
  too; whether that should be the default is the owner's call.
- **The hover applies wherever there is a pointer,** so an iPad with a trackpad gets it too, also for the icons of a
  shared glass capsule (they are transient inside the group).
- **Hover and press show the same glass.** UIKit's glass button highlights itself while pressed, which tells the two
  apart.

## What changes for an existing app

- An app with `Transient` set: its buttons light up under the pointer. Nothing to change.
- A Mac app that left `HeaderBarGlass` alone: region and tab pages lose the glass circles at rest.

## Checked

- `Plugin.Maui.Spine` builds for `net10.0-maccatalyst`; the Showcase builds for `net11.0-maccatalyst`.
- **Not seen on the Mac:** the screen was locked when the build was ready, so neither the bare icons at rest nor the
  glass under the pointer has been looked at. Also not seen: an iPad with a pointer, a grouped capsule under the
  pointer, a disabled button, iOS after the tracker's change.

## Follows when other PRs have merged

- `docs/wiki/regions.md`, the `HeaderBarGlass` row of the attribute table: the default is `Transient` on the Mac
  (left out: #925 and #953 change the same table).
- `docs/wiki/page-actions.md`, the `HeaderBarGlass.Transient` paragraph: "only while one is pressed" becomes "while
  one is pressed or a pointer is over it", and it says that this is the default of region and tab pages on the Mac
  (left out for the same reason).
