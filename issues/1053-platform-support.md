# Issue #1053 — Platform support is visible: IsSupported and one console line (E7)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1053
**Branch:** issue/1053-platform-support
**Status:** Completed

## Plan

Step E7 of `docs/plans/out-of-the-box.md`. Read what each of the five members does on each platform, give each
one that is missing somewhere a static `IsSupported` (per `docs/wiki/control-conventions.md`), write one `[Spine]`
console line the first time it is set where it cannot act, and make the wiki pages say the truth.

## Changes

- `Unsupported.Say(feature, why)` in the main package: one console line per feature for the app, however many
  elements carry the property. Three unit tests (a hundred elements, two features, two hundred threads).
- `Glass.IsSupported` (iOS 26 and Mac Catalyst 26, and later); the line when a style other than `None` is set
  elsewhere.
- `Transition.IsSupported` (iOS, Mac Catalyst, Android); the line when a tag is set on Windows.
- `Semantic.IsSupported` (iOS, Mac Catalyst, Android); the line when a layout is merged on Windows.
- `Reorder.IsSupportedOnLayouts` (iOS, Mac Catalyst, Windows); the line when a mode is set on a bindable layout on
  Android.
- `ButtonExtensions.Compact`: a sentence in its documentation; no code change.
- `glass-buttons.md`, `transitions.md`, `reorder.md`, `buttons.md` and `control-conventions.md`.

## Decisions

- **What each member does where**, read from the code:
  | Member | iOS / Mac Catalyst | Android | Windows |
  |---|---|---|---|
  | `Glass.Style` | Glass from version 26; nothing before | Nothing | Nothing |
  | `Transition.Tag` | Shared element and zoom | Shared element and zoom | Nothing (`SharedElementFlight.Create` returns null) |
  | `Semantic.Merge` | One element with traits | One element with traits | The description is joined and the children hidden through MAUI's properties; no traits (`ApplyPlatform` has no Windows part) |
  | `Reorder.Mode` on a layout | Reorders | Nothing (no platform part) | Reorders |
  | `ButtonExtensions.Compact` | Padding and minimum size | Those, and the Material button's insets | Padding and minimum size |
- **No `IsSupported` for `Compact`.** It acts on every platform, so the member would always be true. The plan's
  row was wrong about it.
- **`Reorder.IsSupportedOnLayouts`, not `Reorder.IsSupported`.** A `CollectionView` reorders on all four platforms;
  only the bindable layout is missing on one. The convention page now says how such a member is named.
- **`Semantic.IsSupported` is false on Windows although part of it works.** What Spine adds on the other platforms
  (one element with the button or toggle trait) is not there, and the part that comes from MAUI has not been
  tried with Narrator. The page says exactly that.
- **The line is written when the property is set, not when the feature would have run.** A page that sets
  `Glass.Style` for every platform on purpose gets the line once per app run on Android and Windows; that is the
  price of telling the app that did not know.

## Verification

- `Plugin.Maui.Spine.Core.Tests`: 296 pass (3 new).
- On the Android emulator the Showcase, whose first page has two buttons with `Glass.Style`, wrote the line once:
  `[Spine] Glass.Style does nothing on this platform: glass buttons need iOS 26 or Mac Catalyst 26, …`.
- The Showcase builds and starts on the iOS 26 simulator and on the Mac, with no such line (glass shows there).
- Not checked: the three other lines on a device (`Transition.Tag` and `Semantic.Merge` need Windows; a bindable
  layout with `Reorder.Mode` was not opened on Android), and Narrator.
