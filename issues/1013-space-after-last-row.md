# Issue #1013 — Space after the last row on pages that scroll under the bottom bar (B3)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1013
**Branch:** issue/1013-space-after-last-row
**Status:** Completed

Step B3 of `docs/plans/out-of-the-box.md`.

## Plan

Decided 2026-12-09: Spine itself keeps 24 points after the last row of every page that scrolls under the bottom
bar, so pages end the same distance above the bar and no page carries a bottom padding or spacer for it.

1. One public constant (24, the number `SpineForm.BottomSpace` already had) and one attached property the platform
   mappers apply on top of the bar's inset; Spine sets it where it gives the bottom inset.
2. The scroll-under default stays on when a page or the defaults remove only the bottom edge.
3. A public value for the bar's inset, for a floating button or a fixed footer: document the existing one if it is
   that value.
4. The Showcase's own bottom paddings go; before and after pictures on the iPhone simulator and the Android
   emulator, measured.
5. Docs: `regions.md`, `tab-host.md`, `rows.md`, `hero-collection-view.md`, `CLAUDE.md`, `upgrading.md`, the plan,
   the templates.

## Changes

- `HeaderBarConstants.PageBottomSpace` (`const double`, 24): the space after a scrolling page's last row.
  `SpineForm.BottomSpace` is now that constant.
- `SafeArea.BottomSpace` (attached, `double`, on a `ScrollView` or `CollectionView`): space after the last row on
  top of the bottom bar's inset. The mappers add it to the scrollable range: `UIScrollView.ContentInset` on iOS
  and Mac Catalyst (the scroll indicator's inset stays the bar's), bottom padding with `clipToPadding` off on
  Android, `Padding` on Windows. A `ScrollView` whose content fits the screen does not scroll because of it
  (`WindowMeasure` counts it in the height a window needs).
- Spine sets it to `PageBottomSpace` on the page's scroll view where it gives that view the bottom inset: by the
  scroll-under default (`NavigableMeta.ScrollUnderBottomBar`) and when the attribute or the defaults ask for
  `ScrollInset = Bottom`. A view with its own `SafeArea.BottomSpace` keeps it (`0` ends flush); a view with its
  own `SafeArea.ScrollInset` gets nothing from Spine.
- The default's condition is `BottomBarDefault.LeavesBottomToSpine` (a file of its own, unit-tested): on for a
  page that says nothing, and for one whose resolved edges are what Spine would set itself (`SafeAreaEdges` =
  all but `Bottom`, `ScrollInset` empty or `Bottom`), on the attribute or in `RegionDefaults` / `TabDefaults` /
  `SheetDefaults`. Off for any other set, for `SafeAreaEdges = PageEdges.All` or `ScrollInset = PageEdges.None`
  written on the page's own attribute, and with `ScrollUnderBottomBar = false`.
- `SpineForm` sets `SafeArea.BottomSpace` on itself in place of the 24-point bottom margin on its stack, so it
  keeps the space above a footer too and Spine adds nothing to it.
- Showcase: `SampleLayout` (55 pages) sets `SafeArea.BottomSpace` in place of its 24-point bottom padding; the
  bottom margins of the growing-content page (24), the header-row page (32) and the About sheet (24) are gone.
- Templates (`spine-app`, `spine-page`) and the reference app's note page: `{PagePadding Top=12}` without
  `Bottom=24`.
- Docs: "Scrolling under a bar" in `docs/wiki/regions.md` (the space, the new condition, the inset for a floating
  button or a fixed footer), `tab-host.md`, `rows.md`, `hero-collection-view.md`, `reference-app.md`, the page
  guidelines in `CLAUDE.md`, a line in `upgrading.md`, the plan.
- Tests: `BottomBarDefaultTests` (16 cases) in `Plugin.Maui.Spine.Core.Tests`.

## Seen

Gap from the lowest drawn pixel of the last row to the bottom of the screen, scrolled to the end, in points.
The bar's inset is 34 on the iPhone 17 Pro simulator (iOS 26.4, light) and 24 on the Pixel 10 Pro emulator (dark).

| Page (all pushed from the start page) | iPhone before | iPhone after | Android before | Android after |
|---|---|---|---|---|
| Buttons: `ScrollView` (`SampleLayout`, which had 24 of its own) | 58.0 | 58.0 | 48.0 | 48.0 |
| Search: `CollectionView` list, measured to the last row's second text line | 45.3 | 69.3 | 35.3 | 59.3 |
| Remote images: `CollectionView` grid, measured to the last photo's edge | 34.0 | 58.0 | 22.0 | 46.0 |

The list and the grid moved by exactly 24 on both platforms; the scroll page did not move, since Spine's space
took the place of the page's own padding. The list's row ends about 11 points below its last text line, which
puts the row's edge at 58 (iPhone) and 48 (Android). Android's grid is 2 points short of 48 before and after: the
mapper subtracts the grid's item spacing, as it did.

Not seen: a tab page (the Showcase has no `[NavigableTab]` page; the rule and the inset are the same code path
as a region's, and the tab bar's height is in the same inset), Mac Catalyst (built, not run) and Windows (not
built here).

## Decisions

- **Scrollable space, not drawn padding.** The space is part of the content inset, like the bar's inset: rows
  still draw to the bottom edge while scrolling and the scroll indicator is not shortened. A bottom margin added
  to the content would have needed a different mechanism per control and would shorten a list that fits.
- **One property, set by whoever owns the scroll view.** Spine cannot see a page's own spacer, so it does not try:
  the property is the one place the distance is said, `IsSet` decides who said it, and the upgrade note tells an
  app to delete its spacers.
- **No second inset value.** `ViewModelBase.SafeAreaInsets.Bottom` already is the bottom bar's inset on a page that
  scrolls under the bar (the home indicator or gesture bar, plus the tab bar inside the tab host) and zero where
  Spine pads the edge, so it is documented for floating buttons and fixed footers instead of adding another.
- **What the old condition protected is kept.** A page with a footer, a scroll view that does not reach the bottom
  edge, a view with its own `SafeArea.ScrollInset`, and a page that names other edges all behave as before. New:
  "all but `Bottom`" no longer counts as the page taking over, because that is what Spine does itself; a page that
  really wants its bottom edge padded writes `SafeAreaEdges = PageEdges.All` on its attribute, as before.
