# Issue #937 — SafeArea.PageMargin has no effect on a grid on iOS 26

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/937
**Branch:** issue/937-grid-cell-margin
**Status:** Showcase done; the report to MAUI is drafted and not posted

Step B7 of `docs/plans/out-of-the-box.md` (#924). Decided 2026-12-09: MAUI is asked, the owner reads the report before it is posted, and meanwhile the Showcase's grids that do not reorder get a margin per cell. Spine does not replace MAUI's grid layout.

## Plan

- The Showcase's four grids without reorder (Lightbox, Remote images, Transitions, the photo sheet) get the page margin on iOS 26: a margin per cell by its column, and the page margin on their headers and footer. The Reorder grid is left as it is.
- The draft of the report to `dotnet/maui` is committed as `issues/937-maui-report-draft.md`, unchanged. Nothing is posted.
- `regions.md` and `CLAUDE.md`'s page guideline say what holds on iOS 26.

## Changes

- `samples/MauiSpineSampleApp/Controls/GridPageMargin.cs` (new): `GridPageMargin.Cell="True"` on an item template's root and `GridPageMargin.Edge="True"` on a header or footer. Both do nothing except on iOS 26 and macOS 26 or later, so `SafeArea.PageMargin` keeps doing the work elsewhere.
- The four grids use it. `SafeArea.PageMargin="True"` and `HorizontalItemSpacing` stay.
- `docs/wiki/regions.md`: the grid paragraph says the header and footer are affected too, names macOS 26, and gives the margin per column. `CLAUDE.md` and the `spine-page` skill name the exception.
- `issues/937-maui-report-draft.md`: the draft, as written.
- The plan: B7's status.

## Decisions

- **A margin by column, not the same margin on every cell.** With slots that fill the full width and the layout's own gap kept, a cell in column `c` of `n` gets `left = M − c × 2M / n` and `right = 2M / n − left`. Every cell is then equally wide, the first starts at the page margin and the gap is `HorizontalItemSpacing`.
- **The margin is negative in the outer columns of a three-column grid** (−5.3 points at a margin of 16), so those cells are drawn a few points outside their slots. Nothing clips them on iOS, and a tap in that strip belongs to the neighbouring slot, which has its own margin there. This is why it is for grids that do not reorder.
- **The helper is in the Showcase, not in Spine.** It is a stand-in until MAUI answers; a cell finds its column from its item's index in `ItemsSource`, which is right for a plain grid and not for a grouped one.
- **Only where it is needed.** Android and earlier iOS keep `SafeArea.PageMargin`, which works there; a negative margin would be clipped on Android.
- **The margin is read when a cell gets its item**, not again when the window changes width (the page margin is 16 or 20 by width).
- **macOS 26 is affected too**: seen on the Mac before the change, grid and header at the window's edges.
- **The issue stays open** until MAUI has a way in or Spine decides on its own layout.

## Checked

- **iPhone 17 Pro simulator, iOS 26.4:** Lightbox, Remote images and Transitions before and after: header, cells and footer start at the page margin, the cells are equally wide, the gaps are the layout's. Remote images scrolled two screens: recycled cells keep their place. A tap on a photo in the third column opens that photo. The photo sheet's grid sits inside the sheet with the same margin.
- **Mac, macOS 27:** the same three pages before and after.
- **Built:** the Showcase for `net11.0-ios`, `net11.0-maccatalyst` and `net11.0-android`.
- **Not checked:** Android and iOS 18 at run time (the helper does nothing there), a rotation or a resized window, right-to-left.
