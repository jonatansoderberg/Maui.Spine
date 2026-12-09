# Issue #945 — CodeField and the charts follow theme and accent through SpineTheme.Track

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/945
**Branch:** issue/945-theme-tracking
**Status:** Completed

## Plan

Step E9 of `docs/plans/out-of-the-box.md` (#924). `CodeField`, `ChartView` (the base of the charts) and
`ChartScroller` subscribed to `Application.RequestedThemeChanged` themselves, between `Loaded` and `Unloaded`. They
use `SpineTheme.Track` like every other control that paints in code.

## Changes

- `CodeField`: `SpineTheme.Track(this, Update)` in the constructor; the subscription in `OnLoaded` / `OnUnloaded`
  and the handler are gone.
- `ChartView`: `SpineTheme.Track(this, Invalidate)`.
- `ChartScroller`: `SpineTheme.Track(this, OnThemeChanged)`; the handler takes no arguments.

## What changes for an app

- A theme change while the control is unloaded (a page further down the stack) is caught up when it comes back.
  Before, the control kept the old theme's colours until something else redrew it.
- They repaint after an accent change (`IThemeService.Accent`) and a culture change too. The chart scroller's "Now"
  pill takes the new language at once.
- No static event holds the control: the tracker holds its subscriptions weakly.

## Decisions

- **`CodeField` still reads its accent from the app's `Accent` resource**, not `SpineTheme.Accent` (which reads
  `Primary` / `PrimaryDark` or the configured keys). Changing which colour an app's code field gets is a visible
  change and a question of its own; noted in the plan's open questions.
- **`SvgImageSourceBehavior` keeps its own subscription**: the Svg package does not reference the core.

## Verification

- The core and Charts built for iOS and Android.
- **Not seen on a device**: no theme switch was made on the simulator, which is shared with other sessions.
