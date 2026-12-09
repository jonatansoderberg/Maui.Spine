# Issue #976 — AnimatedLabel: Reduce Motion from the base package

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/976
**Branch:** issue/976-animatedlabel-reduced-motion
**Status:** Completed
**Renamed:** "the base package" below is `Plugin.Maui.Spine.Core` since #979.

The rest of step E8 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`).

## Plan

#943 gave Spine one Reduce Motion implementation, `ReducedMotion`. `Plugin.Maui.Spine.Controls.AnimatedLabel` kept its own copy (`ReduceMotion.IsEnabled`) because it does not reference the core, where `ReducedMotion` lived. Since #967 it is in `Plugin.Maui.Spine.Base`.

- Reference `Plugin.Maui.Spine.Base` from AnimatedLabel, ask `ReducedMotion.IsOn`, delete the copy.
- AnimatedLabel still does not reference the core.

## Changes

- `ReduceMotion.cs` in AnimatedLabel is deleted. The two places that read it (a number that would roll, the metal sheen's sweep) ask `ReducedMotion.IsOn`.
- `Plugin.Maui.Spine.Controls.AnimatedLabel` references `Plugin.Maui.Spine.Base` (which brings `.Common`).
- `docs/wiki/packages.md` and the README list the new dependency; the plan marks E8 done.

## Decisions

- **`IsOn` is read at most once a second** (the base package caches it for scroll handlers), where the copy read the system on every change of a number. A setting switched while the app runs is seen within a second; on iOS, Mac Catalyst and Android a change also clears the cache when anything listens to `ReducedMotion.Changed`.
- **No subscription to `ReducedMotion.Changed`**: the label asks when a number changes and when a sweep is due, as before.
- **Nothing for `upgrading.md`**: an app changes nothing. The package gains two small dependencies (`.Base`, `.Common`), which every Spine app already has.

## Checked

- AnimatedLabel builds for `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst`; `Plugin.Maui.Spine.Controls.Rows`, which references it, builds for `net10.0-ios`; the Showcase builds for `net11.0-ios`.
- AnimatedLabel resolves to `.Base`, `.Common` and `.Svg` only (project assets, three targets): not the core.
- On the iPhone simulator the Showcase's AnimatedLabel page: the long labels scroll, the metal labels draw, and a number changed with the page's button goes to its new value (98 to 193), the path that asks `ReducedMotion.IsOn`.

## Not checked

- **Windows**: not buildable here and CI is off. Read: the deleted file's Windows branch was `!new Windows.UI.ViewManagement.UISettings().AnimationsEnabled`, and `ReducedMotion.Read()` in the base package has the same line under `#elif WINDOWS`; the base package targets Windows through `SpineMauiTargetFrameworks`, as AnimatedLabel does.
- Reduce Motion was not switched on while the page was open. No test project covers AnimatedLabel.
