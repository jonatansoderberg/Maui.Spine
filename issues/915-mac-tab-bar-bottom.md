# Issue #915 — Mac Catalyst: tab pages stop at the tab bar's top edge

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/915
**Branch:** issue/915-mac-tab-bar-bottom
**Status:** Completed

## Plan
Do on the Mac what iOS already does: measure the tab page's bottom safe area (which includes the tab bar) into the
tab's `TabInsetsProvider`, and counteract MAUI's offset with a negative bottom margin on the region's container, so
`ApplySafeAreaPadding` gives the bottom back only to a page that keeps clear of it.

## Changes
- `SpineTabbedHostPage.Apple.cs`: `HookTabPageInsets` runs on Mac Catalyst too; only the minimize-on-scroll setting stays iOS-only.
- `NavigationRegion.UpdateContainerMargin`: on Mac Catalyst the container's bottom margin is minus the bottom inset, as on iOS; the top margin logic is unchanged.
- `docs/wiki/macos-options.md`: the symptom, cause and fix under *Pitfalls in a Mac app*.

## Decisions
- Same contract as iOS rather than a Mac-only special case: pages that include `SafeAreaEdges.Bottom` still end above the bar (through the region's padding), and `ScrollUnderBottomBar` pages now get the bar's height as their scroll inset instead of 0.
- Checked in Orientera on the Mac against locally packed 0.261207.1-local packages: Hem, Tävlingar, the competition page (excludes Bottom, scrolls under and its last card clears the bar) and Mina resultat.
