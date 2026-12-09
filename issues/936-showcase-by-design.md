# Issue #936 — Showcase: follow Spine's own defaults and conventions

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/936
**Branch:** issue/936-showcase-by-design
**Status:** Completed

## Plan

Step H1 and the first part of H2 of `docs/plans/out-of-the-box.md`. The Showcase is what a new app is copied from, so
it takes the framework's defaults and follows the page rules of `CLAUDE.md`. This issue takes what can be changed
without redesigning a page; the rest stays in the plan (the start page's hand-placed header buttons, the sample
scaffold, a tab host sample, the type scale).

## Changes

- **The bottom bar default.** `MauiProgram.cs` no longer sets `RegionDefaults.SafeAreaEdges` and
  `RegionDefaults.ScrollInset`; the Photos sheet, the Hero page and the Header bar page no longer repeat them. The
  Scroll inset page keeps its own (its options turn the inset off), and its code sample now says that a page needs
  nothing.
- **Page margin.** Top tabs: the two lists use `SafeArea.PageMargin`, the third tab `PagePadding`. The footer in the
  Sheets page's code sample uses `PagePadding`.
- **`SecondaryText`** is defined in `LightTokens.xaml` and `DarkTokens.xaml` (`#6C6C70` / `#AEAEB2`, the pair the
  pages already write out); six labels on the Highlight and Charts pages asked for it and got the default colour.
- **Root namespace** `MauiBottomSheetPoc` → `MauiSpineSampleApp` (`App`, `ContextItem`, `ShortcutHandler`, Android's
  `Resource`, the embedded team logos).
- `{PageCommand …}` instead of `RelativeSource AncestorType` (Sign in, Transitions, Photos, the photo sheet);
  `Tap.Command` instead of a tap gesture recognizer (Push).
- Removed: `UseHighlights()` (`UseSpine()` registers it), the unused `FooterHeight`, the `Headline` / `SubHeadline`
  styles, the unregistered OpenSans fonts, `AboutAssets.txt`, two commented-out options.
- A missing build setting says which `-p:` property to pass instead of "Sequence contains no matching element".
- The AI client page's prompt is in English; the Strings page greets "Alex"; the Sign in page's request ends with
  the page.

### The rest of H2 (second PR)

- **Icon set page:** the grid takes `SafeArea.PageMargin`, with `GridPageMargin.Cell` on the cells and
  `GridPageMargin.Edge` on the header for iOS 26 (#937). The header's literal `Padding="20,8,20,16"` is gone; the
  icons now start at the page margin instead of at the screen's edge.
- **Late-action sheet:** `OnAppearingAsync` starts the 300 ms "loading" instead of awaiting it. A sheet comes up when
  `OnAppearingAsync` has finished, so the sheet was held back by the wait and its late action was never late.
- **Avatars page:** the posters and the server's list are asked for when the page first appears, not in the view
  model's constructor.
- **Assistant page:** `OnStreamed` was an `async void` method called from an event handler; it is
  `OnStreamedAsync`, awaited by the handler.
- **Dialogs through `INavigationService`:** the photo viewer's info alert (`Windows[0].Page.DisplayAlertAsync`) is
  `ShowAlertAsync`, and the sample guard asks with `ShowConfirmAsync` (injected) instead of looking up the window's
  page. `docs/wiki/guards.md` shows the same guard.

## Decisions

- **The project file's page entries and `GlobalXmlns.cs` are not touched**: #920 and #934 remove them.
- **The Icon set page keeps its grid without `SafeArea.PageMargin`.** The property does nothing on a grid on iOS 26
  (#937: MAUI gives every section `ContentInsetsReference = None`), so the page would have lost its header's margin
  and gained none on the cells. It follows once #937 is fixed, as do the grids that already set the property
  (Lightbox, Remote images, Reorder, Transitions, the photo sheet), which reach the screen's edges today.
- **`Margin` + `Padding` on a sheet's scroll content stays** (`EditSheetPage`, `LoginSheetPage`, `OptionsSheet`):
  the side margin and a bottom padding cannot be one `Padding` until `PagePadding` takes a top and a bottom (step B1).
- **Second part: what stays.** `Example.OnOptionsClicked` is an `async void` event handler by signature. The
  scaffold's info line keeps its `TapGestureRecognizer` (the sample scaffold is not part of this step). `Padding="20"`
  inside a card (Mesh, Highlight, Transition detail) and `Margin="20,0"` on the Materials page's glass sample are the
  sample's own design, not page margins. The notes under a section with `Margin="16,0"` wait for B6, the labels with
  `TextColor="Gray"` for C5 (the token is a different grey). The start page's `Task.Delay` is the launch hook for
  `SPINE_SHOWCASE_PAGE`, on a region, and the State page's delay is its pretend network. `MainThread` hops answer
  events raised off the main thread.
