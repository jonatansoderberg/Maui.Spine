# Issue #965 — Mac: header buttons show glass under the pointer, and are plain at rest by default

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/965
**Branch:** issue/965-mac-hover-glass (stacked on issue/961-platform-defaults)
**Status:** Completed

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

- **A press grows a glass button by a share of its own size on the Mac** (asked by the owner on trying the hover:
  "it gets very large when clicked; it should grow relative to its original size"). Measured on the Showcase's start
  page: 25 points at rest, 40 while pressed. On Mac Catalyst a `Glass.Style` button is now a plain button with
  `StillGlassView` behind it, a `UIVisualEffectView` of Spine's own with glass that is not interactive: it
  materialises for transient glass under the pointer or a press, and scales by `MacPressGrowth` (12 %) while
  pressed. `Material.Interactive` is ignored on the Mac, where the swell came from on that page.
- `GlassAppearance` leaves pointer glass out when it looks for a button's glass, so the header bar shows and hides a
  transient button as the bare icon it is at rest.

## Decisions

- **The Mac default changes in Spine, not only in the Showcase.** The owner asked for the Showcase to behave like the
  two apps; the Showcase shows Spine's defaults, and the header bar is in the title bar row by default since #961, so
  the default is where the change belongs. `options.RegionDefaults.HeaderBarGlass = HeaderBarGlass.Regular` puts the
  glass back at rest.
- **Sheets keep `Regular`.** A sheet's buttons are not in the title bar row. The two apps set `Transient` for sheets
  too; whether that should be the default is the owner's call.
- **The hover applies wherever there is a pointer,** so an iPad with a trackpad gets it too, also for the icons of a
  shared glass capsule (they are transient inside the group).
- **Hover and press show the same glass; the press is 12 % larger.** The number was mine and the owner confirmed it
  on the Mac on 2026-12-09; `MacPressGrowth` in `GlassExtensions.Apple.cs` is the one place to change it.
- **Two things were tried first and dropped.** A copy of the glass button configuration's effect with `Interactive`
  off: the configuration has no effect of its own to change. A plain configuration with a glass effect as its
  background: UIKit drew a square stand-in each time the configuration was rebuilt for a press.
- **The glass buttons of the Mac lose UIKit's own press response** (the swell and the highlight that follows the
  pointer). That is the point; iOS and iPadOS keep it.

## What changes for an existing app

- An app with `Transient` set: its buttons light up under the pointer. Nothing to change.
- A Mac app that left `HeaderBarGlass` alone: region and tab pages lose the glass circles at rest.

## Checked

- `Plugin.Maui.Spine` builds for `net10.0-maccatalyst` and `net10.0-ios`; the Showcase builds for
  `net11.0-maccatalyst`.
- On the Mac, in the Showcase, from series of window captures during a held press: the start page's gear grows from
  25 to about 28 points (40 before); a page's back button is a bare chevron at rest and gets a round glass disc
  while pressed; the header's icons are still there after pressing and going back and forth.
- The glass under the pointer was seen once, with the owner's own pointer over a button, before the still glass was
  built. It has not been seen since: a synthetic click does not move the pointer.
- Not seen: a prominent action (`Confirm`) and a `Regular` sheet button with the still glass, light mode, the glass
  buttons sample page, a text button, a menu button, an iPad with a pointer, a disabled button, iOS after the
  tracker's change.

## Follows when other PRs have merged

**Done in #981** (`issues/981-merged-pr-followups.md`), after the other PRs merged. The list is kept as it was written.

- `docs/wiki/regions.md`, the `HeaderBarGlass` row of the attribute table: the default is `Transient` on the Mac
  (left out: #925 and #953 change the same table).
- `docs/wiki/page-actions.md`, the `HeaderBarGlass.Transient` paragraph: "only while one is pressed" becomes "while
  one is pressed or a pointer is over it", and it says that this is the default of region and tab pages on the Mac
  (left out for the same reason).
