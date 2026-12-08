# Issue #926 — SpineSection: an app's implicit BoxView style paints separators black

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/926
**Branch:** issue/926-separator-app-style
**Status:** Completed

## Plan
Read the separators' pixels in the owner's iPhone screenshots (HOME:Dash Connect's Home page, iPhone 16 Pro, 1206 × 2622), find where their colour comes from, and make the section's own colour win.

## Changes
- `SpineSection.UpdateSeparators` sets each separator's `BackgroundColor` to the separator colour as well as its `Color`.

## Decisions
- **The real cause of #922.** In the owner's screenshot every separator is one sharp pixel row; four are `#141414` and the one before Hemmet (a row shown later through `IsVisible`) is `#C6C6C7`. `#141414` is Gray950, the light-mode `BackgroundColor` of the implicit `BoxView` style in the app's `Styles.xaml`, which comes from the MAUI template, so most apps have it. The section set only `Color`; on the phone the style's background showed instead. The simulator (iOS 26.4) drew `Color` over the background even with the same style and a theme flip, so it could not show the fault; the harness confirmed that the style reaches every plain `BoxView` (`BackgroundColor` `#141414`) and that the separators now carry `#E8E8E8` as their background.
- A local value beats any style setter, so setting the background is enough; no explicit empty style or subclass is needed.
- #922's pixel-grid layout and iOS 26 thickness stay: they match UIKit and keep every separator on the same pixel rows.
