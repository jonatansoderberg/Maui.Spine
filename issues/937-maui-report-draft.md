# Draft report for dotnet/maui: no way to inset a CollectionView's sections on iOS 26

**Status:** Draft. Not posted. The owner reads it first (plan step B7, issue #937).
**Where it would go:** a new issue in `dotnet/maui`, type "Feature request / enhancement" (it can be filed as a bug if
the maintainers see the lost behaviour as a regression).
**Searched first (2026-12-09):** `ContentInsetsReference`, "CollectionView iOS 26 layout margins", "section insets" in
dotnet/maui issues: nothing open or closed that asks for this.

---

## Title

[iOS 26] CollectionView (Items2): sections ignore the collection view's layout margins, so content cannot be inset while the list reaches the screen's edges

## Description

On iOS 26 a `CollectionView` (the `Items2` handler) sets `ContentInsetsReference = None` on every section it builds, in
three places in `LayoutFactory2.cs` (list, grid and carousel sections):

```csharp
// Disable section-level safe area insets — MAUI handles safe area via CellSafeAreaOverride.
// On iOS 26.1+, the default (.automatic → .safeArea) actively insets cells at section level.
if (OperatingSystem.IsIOSVersionAtLeast(26))
    section.ContentInsetsReference = UIContentInsetsReference.None;
```

The change came with #34667 and fixes a real problem (cells inset twice by the safe area). A side effect is that a
section now also ignores `UICollectionViewCompositionalLayoutConfiguration.ContentInsetsReference`, so the native way
to inset a list's content from its sides no longer works:

```csharp
collectionView.DirectionalLayoutMargins = new NSDirectionalEdgeInsets(0, 16, 0, 16);
layout.Configuration.ContentInsetsReference = UIContentInsetsReference.LayoutMargins;
```

Both values are in place at run time; the section-level `None` wins and the cells, the header and the footer reach the
screen's edges.

## Why it matters

On iOS 26 the scroll view should reach the sides of the page: the navigation bar's scroll edge effect is drawn inside
the scroll view and no wider, and the scroll indicator belongs at the screen's edge. The content should still sit on
the page's margin. With a compositional layout that is one line (layout margins as the inset reference). In MAUI on
iOS 26 the alternatives are all worse:

- `Margin` on the `CollectionView`: the scroll view is narrower than the page, so the bar's scroll edge effect stops
  short of the sides and the indicator moves in.
- Left and right `ContentInset` on the `UICollectionView`: the layout keeps the full width, so the content is shifted
  and scrolls sideways.
- A margin on every cell: fine for a one-column list, wrong for a grid, where it doubles the gap between the columns
  (the outer cells would need a different margin than the inner ones, and the cells are no longer equally wide).

## Steps to reproduce

1. A page with a `CollectionView` that has `ItemsLayout="VerticalGrid, 3"` (a `GridItemsLayout`) and some items.
2. In the handler's mapping (or `HandlerChanged`), on iOS, set `DirectionalLayoutMargins` on the `UICollectionView` to
   16 on the leading and trailing sides, and set `ContentInsetsReference = LayoutMargins` on the compositional
   layout's configuration.
3. Run on iOS 26.

**Expected:** the grid's cells, header and footer are laid out 16 points from each side, as on iOS 18.
**Actual:** they start at x = 0.

## Versions

Seen with .NET MAUI 11.0.10 on the iOS 26.4 simulator; the same lines are in 10.0.110 and 10.0.130. Not checked on
iOS 18 after the change, on Mac Catalyst or with the first `Items` handler.

## What would help (any one)

1. **Leave the reference alone when the app asked for layout margins:** set the section's reference to `None` only
   when the layout configuration's reference is still `Automatic` (or `SafeArea`). An app that set `LayoutMargins`
   gets what UIKit documents.
2. **A property for it:** a horizontal content padding on `CollectionView` / `ItemsLayout` that the layout factory maps
   to `section.ContentInsets` on Apple platforms (and to padding with `clipToPadding=false` on Android).
3. **A hook:** a protected virtual on `CollectionViewHandler2` (or on the layout factory) that receives each
   `NSCollectionLayoutSection` after it is built, so a library can set `ContentInsets` without copying the layout code.

## Workaround today

Lists: a margin on each row. Grids: none that keeps equal cells and equal gaps without replacing the handler's
`SelectLayout()` and repeating the private `CustomUICollectionViewCompositionalLayout`.

---

## Notes for the owner (not part of the report)

- No app, project or personal name is in the text. The repro is described in words; a small public repro project would
  make the report much more likely to be picked up, and would be a new public repository or a gist under your account,
  so that is your call.
- Option 1 is the smallest change for MAUI and needs no new API; I would lead with it.
- The claim about #34667 comes from the commit that added the lines (found by searching the repository's commits for
  `ContentInsetsReference`); I read the current source, not the PR's whole diff.
- A second draft, about the splash screen's incremental builds, is in `issues/1009-maui-splash-report-draft.md`.
