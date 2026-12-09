# Issue #1009 — Dark launch screen from the splash item's DarkColor (A11)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1009
**Branch:** issue/1009-dark-launch-screen
**Status:** Completed

Step A11 of `docs/plans/out-of-the-box.md`.

## Plan

Decided 2026-12-09: the app writes `DarkColor` on the `MauiSplashScreen` item it already has, and the launch
screen is dark in dark mode on iOS and Android, with the same mark in both modes.

1. Read what MAUI's Resizetizer generates for the splash, on iOS and Android, in MAUI 10 and 11.
2. Build whatever is left for Spine's build to do, in the main package's targets.
3. Give the Showcase a `DarkColor` and look at its launch screen in light and dark on the iOS simulator and the
   Android emulator.
4. Document it: a wiki section, `upgrading.md`, the plan.

## Changes

- **Nothing in Spine's build.** MAUI 11.0 reads `DarkColor` itself. On iOS it replaces its launch storyboard with a
  `UILaunchScreen` entry that names a colour and an image in a generated asset catalog, each with a dark variant
  (the mark drawn on each colour). On Android it writes `maui_splash_color` into `values-night` and the mark into
  `drawable-night`, for the splash screen of Android 12 and the older one. MAUI 10.0.130 does not know the
  metadata.
- **Showcase:** `DarkColor="#1F1F1F"` (the dark theme's page background) on its splash item, and a splash mark
  with a transparent background in place of the one on white.
- **Docs:** `docs/wiki/theming.md` has "The launch screen"; `docs/wiki/upgrading.md` lists what an app with a
  launch storyboard of its own deletes; the plan has A11 as done, the decision and the verification left.

## Seen

The Showcase's launch screen, a frame from a screen recording of each launch:

| | Light | Dark |
|---|---|---|
| iPhone 17 Pro simulator, iOS 26.4 | white, the mark | `#1F1F1F`, the mark, then the dark first page with no flash |
| Android emulator, Android 17 | white, the mark | `#1F1F1F`, the mark |

The Showcase builds for iOS, Android and Mac Catalyst with the `DarkColor`. Not seen on a phone or on Windows.

## Decisions

- **No Spine target.** The first reading of the simulator said MAUI 11's launch screen had the right colour and no
  mark, and a target was written that took `DarkColor` off the item on iOS and handed the build a launch
  storyboard with a named colour, as the two apps do by hand. Its dark colour did not show either, which led to
  the real cause: the simulator's launch-screen daemon (`splashboardd`) keeps the asset catalog of the build of an
  app it saw first, across uninstall and install, so every lookup of a new colour or image fails and the launch
  screen falls back (a plain white or black page for MAUI's entry, the fallback colour for a storyboard). After a
  restart of the daemon MAUI's own launch screen is right in both modes, and the target was removed unshipped.
- **The mark needs transparency.** MAUI draws the mark on `Color` and on `DarkColor` and stores both, so a mark
  on a white square stays a white square in dark mode. The Showcase's mark was cut free of its white background.
- **Two traps in MAUI 11.0.10, written into the wiki, not worked around in Spine.** Both come from build output
  that predates the `DarkColor`, and deleting `bin` and `obj` once cures both:
  - iOS: the first build after adding `DarkColor` succeeds, and every build after it fails with `Error loading
    partial Info.plist template file …/resizetizer/sp/MauiInfo.plist: Could not find file`. The storyboard build
    listed that file among its outputs and the themed build does not, so the incremental clean deletes it, and the
    splash target, up to date, never writes it again. Three builds in a row from clean output succeed.
  - Android: the package of the first build after adding `DarkColor` has `maui_splash_color` without its night
    value and no `drawable-night` mark, although both are generated; a build from clean output has them.
  Neither is reported to dotnet/maui; a draft of the two reports is in `issues/1009-maui-splash-report-draft.md`,
  not posted. A Spine target could register MAUI's splash folder with the incremental
  clean, but it would lean on MAUI's private property names for a fault an app meets once.
- **.NET 10 apps are left as they are.** All the apps that asked for this are on .NET 11; a fallback for MAUI 10
  would be the removed storyboard target plus a `values-night` file, for no app.
