# Issue #943 — Reduce Motion: Calendar and Chat honour it; Scanner uses the core's check

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/943
**Branch:** issue/943-reduce-motion
**Status:** Completed

## Plan

Step E8 of `docs/plans/out-of-the-box.md` (#924), without the part that needs a package decision. The core's
`ReducedMotion.IsOn` is the one check; Calendar and Chat start asking it, and Scanner drops its own copy.

## Changes

- **Calendar:** under Reduce Motion a month change (arrows, a released swipe) takes one frame instead of the slide.
  It goes through the same animation path with a length of 1 ms, so committing and cancelling work as before. A drag
  still follows the finger.
- **Chat:** the jump-to-latest button scrolls without animation under Reduce Motion.
- **Scanner:** `BarcodeScannerPage` asks `ReducedMotion.IsOn`; `Scanner/ReduceMotion.cs` is removed.
- `calendar.md` and `chat.md` say what happens under Reduce Motion.

## Decisions

- **`AnimatedLabel` keeps its copy.** The package references only `Plugin.Maui.Spine.Svg`, not the core; where a
  shared check lives below the core is the plan's question about a toolkit package (F2).
- **A 1 ms slide rather than a separate code path** in the calendar: one path to keep right. Android already ends
  the animation at once when animations are off.

## Verification

- Calendar, Chat and Scanner built for iOS and Android.
- **Not run with Reduce Motion on.** The simulator is shared with other sessions and the setting is the device's; to
  check: Settings → Accessibility → Motion → Reduce Motion, then the Calendar page's arrows and the Chat page's jump
  button.
