# Issue #1019 — Icon buttons: ready ImageButton styles in three sizes (C9)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1019
**Branch:** issue/1019-icon-buttons
**Status:** Completed

Step C9 of `docs/plans/out-of-the-box.md`.

## Plan

Decided 2026-12-09: one ready style, in a few standard sizes.

1. Keyed `ImageButton` styles merged the way the label and button role styles are: SVG on, transparent background,
   the glyph in the theme's text colour, and the touch size and glyph size of a standard size.
2. Three sizes: the header bar's button, its compact button, and a smaller one for rows, after reading what two
   apps drew for themselves.
3. The Showcase's `SvgImageButtonStyle` goes; the Showcase and the docs use the new keys.
4. A Showcase sample, looked at in light and dark on the iPhone simulator and the Android emulator beside a
   header-bar button; docs.

## Changes

- `SpineIconButtonStyles` and `SpineIconButtonSize` (`Regular`, `Compact`, `Row`) in `Plugin.Maui.Spine`, namespace
  `Plugin.Maui.Spine.Core`: `Style(size)`, `Size(size)`, `GlyphSize(size)` and the keys `IconButton`,
  `CompactIconButton`, `RowIconButton`.
- A style sets `SvgImageSource.EnableSvg`, `TintColor` (the `PrimaryText` resource, dynamic), `Padding` (half of
  side minus glyph), `LineWidthScale` (the header bar's) and `RoundLineEnds`; a transparent background, the side as
  `WidthRequest` and `HeightRequest`, no padding or border; the role buttons' pressed and disabled states; on
  Android a corner radius of half the side, so the ripple is a circle.
- `ThemeService.AddSpineResources` adds the three keys beside those of `SpineStyles`, each only when the app has
  no resource of that name. `SpineStyles.ButtonStates` became internal so both sets share the states.
- Sizes: regular = `HeaderBarConstants.Height` and `GlyphSize`; compact = `CompactButtonHeight` and
  `CompactGlyphSize`, never larger than the regular (Windows' bar button is 32); row = 40 and 22 (Mac idiom 28 and
  18, Windows 32 and 20).
- Showcase: `SvgImageButtonStyle` is gone from `Styles.xaml`. The Glass page's three buttons use `IconButton` and
  lost their hand-written size and padding. The start page's two hero buttons and the fish button of the SVG page
  set `SvgImageSource.EnableSvg="True"` themselves and are otherwise as they were. The Buttons page has an
  "Icon buttons" example: the three sizes, the same three with their squares shaded, and two rows with
  `RowIconButton`s (a tinted one and a disabled one).
- Docs: "Icon buttons" in `docs/wiki/buttons.md`; `svg.md`, `design-tokens.md`, the SVG package's
  `copilot-instructions.md`, the glass proposal's mention, the controls skill, `upgrading.md`, the plan.

## Seen

iPhone 17 Pro simulator (iOS 26.4) and the Pixel 10 Pro emulator, the Showcase's Buttons page, with the theme
switched from light to dark while the page was open:

- The glyphs follow the theme on both, without the page being reopened.
- **The regular size is the header bar's.** The palette glyph of the header bar's action and the same glyph in an
  `IconButton` below it measure the same in the screenshot: 64 by 64 pixels on iOS (3x), 61 by 62 on Android.
- **Touch squares** (shaded in the sample): 44, 34 and 40 points on iOS; 48, 34 and 40 dp on Android, round there.
- The Glass page's buttons are round glass buttons as before; the start page's hero buttons are unchanged.
- The Showcase builds for iOS, Android and Mac Catalyst.

Not seen: the Mac idiom's sizes (32, 28, 28) and Windows' (32, 32, 32) are arithmetic from `HeaderBarConstants`, not
looked at. The pressed state was not caught in a picture. No unit tests: the sizes are platform constants and the
style is MAUI objects, neither of which a plain .NET test project can load.

## Decisions

- **Names.** The role styles are `<Role>Button` and `<Step>Label`; these are `<Size>IconButton`, with the regular
  one plain `IconButton`, as `HeaderBarConstants` has `Height` and `CompactButtonHeight`.
- **The row size is 40 with a 22-point glyph.** Two apps had each made a 40-point button for rows, one with a
  24-point glyph and one with 22. 40 is Material's icon button without its margin and four points under UIKit's
  44; a 44 or 48-point button makes a row of three 12 to 24 points wider and the row taller. It is below what the
  platforms recommend for a touch target, which the wiki says, with `IconButton` named for a button that matters.
- **The main package.** The styles need the SVG attached properties and the theme service's merge.
  `Plugin.Maui.Spine.Core`, where the role styles are, has neither and stays free of SVG.
- **No new header bar constants.** Everything an app copies today (`Height`, `GlyphSize`, `GlyphLineWidthScale`,
  `CompactButtonHeight`, `CompactGlyphSize`) was public; the row size is new and lives with the styles.
- **The start page's hero buttons do not take the style.** Their place and size belong to the hero step (D5); they
  only needed what the removed style gave them.
