# Issue #922 — SpineSection: separators differ in thickness within one section

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/922
**Branch:** issue/922-section-separators
**Status:** Completed

## Plan
- Measure Spine's separators and iOS 26's own (Settings, an inset grouped `UITableView`) in the iPhone 17 Pro simulator: native frames from a scratch harness, pixel rows from full-resolution screenshots.
- Lay a section's rows and separators out on whole physical pixels, so each separator covers the same pixel rows whatever the heights of the rows above it.
- Match iOS's separator thickness, colour and trailing inset.

## Changes
- `SpineSection` stacks its rows and separators in a private `PixelStack`: each child gets a whole number of physical pixels (its height rounded up), so no row height moves the separators after it off the pixel grid.
- `SpineSectionStyleOptions.SeparatorThickness` (new, points, rounded up to whole pixels; `null` = `DefaultSeparatorThickness`): 1 point on iOS 26 and later, one physical pixel elsewhere.
- The light separator colour on iOS 26 is `#E8E8E8` (measured in Settings); `#C6C6C8` stays before iOS 26 and on the Mac and Android.
- `SeparatorTrailingInset` keeps 16 points (12 on the Mac); its doc comment says it is iOS's own.
- `docs/wiki/rows.md` and the Rows README describe the thickness, the pixel grid and the inset.

## Decisions
- **What iOS 26 draws (simulator, iOS 26.4, 3x).** Settings and an inset grouped `UITableView` both end their separators 16 points before the group's edge (Settings: card 48–1157 px, separator 216–1109 px) and start them at the text. UIKit's `_UITableViewCellSeparatorView` is 1 point high, not a hairline: three pixel rows, `#E8E8E8` on a white card and `#38383B` on `#1C1C1E`. Spine drew one pixel row, so its separators looked thinner and darker than the system's.
- **The colour was the real cause** (found after this PR, #926): the owner's screenshot shows sharp single-pixel separators, four of them `#141414` from the app's implicit `BoxView` style. See issues/926-separator-app-style.md.
- **Reproducing the uneven lines.** In the simulator every Spine separator landed on one pixel row, before the change too: Core Animation put each layer on the pixel grid even with rows of 40.4 or 47.25 points, a section starting half a pixel down, a fractional scroll offset or a carousel round it. So the owner's iPhone picture (iOS 27) could not be reproduced here. The cause the layout can remove is the one that does not depend on the compositor: separators at different sub-pixel offsets within one section. With `PixelStack` every separator in a section sits at the same offset from the group's top, so all are drawn alike, whatever the device does with a fractional position.
- **Mac Catalyst with the iPad idiom (the Showcase).** The window is drawn at 2x and shrunk to 77 %, which blurs every line over two or three pixel rows in a pattern that repeats every other separator (measured before and after the change). No layout fixes that; the Mac idiom draws 1:1. The pixel grid stays the drawing scale.
- **Android** draws no separators by default; with `ShowSeparators` on, every one is a single pixel row on the Pixel 10 Pro emulator (density 2.625), also between rows of fractional height.
- Rows grow by at most one pixel (heights are rounded up, never down, so nothing is cut).

## Screenshots
Before and after, iPhone 17 Pro simulator, iOS 26.4, with a 4x close-up of the first separator's end:

![before](images/922-section-separators-before.png)
![after](images/922-section-separators-after.png)
