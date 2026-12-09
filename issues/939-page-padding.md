# Issue #939 — Page padding with a top and a bottom; TopTabs and Chat use the page margin

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/939
**Branch:** issue/939-page-padding
**Status:** Completed

## Plan

Steps B1 and B5 of `docs/plans/out-of-the-box.md` (#924).

- B1: a markup extension, `{PagePadding Top=12, Bottom=24}`, that gives `HeaderBarConstants.PageMargin` at the sides
  and the top and bottom the page asks for, so a page needs neither two properties nor a number for the sides.
- B5: `TopTabs.BarMargin` and `ChatStyleOptions.Padding` take their sides from `HeaderBarConstants.PageMargin`
  instead of a literal 16.

## Changes

- `PagePaddingExtension` (`Plugin.Maui.Spine.Extensions`): `Top`, `Bottom`; without either it equals
  `HeaderBarConstants.PagePadding`.
- `TopTabs.BarMargin` defaults to the page margin at the sides (8 above and below as before);
  `ChatStyleOptions.Padding` to the page margin × 12. Nothing changes where the page margin is 16; on the wide
  iPhones and iPad both move in by 4 points, to the line the header bar's buttons sit on.
- Showcase: six sheets write `Padding="{PagePadding …}"` instead of `Margin="{x:Static …PagePadding}"` plus a
  `Padding` for the top and bottom.
- Docs: `regions.md` and `CLAUDE.md` name the extension next to `PagePadding`; `segmented-control.md` and `chat.md`
  give the new defaults.

## Decisions

- **`Top` and `Bottom` only.** No `Vertical` shorthand and no named presets: the standard top and bottom of a grouped
  page live in `SpineForm` (#930), and other pages have no common value yet.
- **The extension is not bindable and not re-evaluated.** `PageMargin` is fixed per device, like the constant it
  wraps.
- **`settings-pages.md` is left alone**: #930 replaces its hand-written stack with `SpineForm`.

## Verification

- Core, Chat: built for iOS, Android and Mac Catalyst; 112 core tests pass.
- Showcase built for `net11.0-ios` (source-generated XAML) and run on the iPhone 17 Pro simulator (iOS 26.4): the
  options sheet's content starts on the line of its close button.
- Not seen: a device where the page margin is 20 (Pro Max, iPad), Android, Windows, an app on XamlC.
