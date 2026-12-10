# Issue #1049 — Style options cascade whole (E1)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1049
**Branch:** issue/1049-style-options-cascade
**Status:** Completed

## Plan

Step E1 of `docs/plans/out-of-the-box.md`. `SpineStyleOptions<TSelf>.Resolve` copies the control's own options and fills only its unset colours from the app-wide resource, so a row whose options set one colour loses the app's font, sizes and switches. Make every property merge: own, then app-wide, then the type's defaults. All eight option types share the base class, so the fix is in one place.

A colour says "not set" with `null`. A `double` or a `bool` cannot, and making 190 properties nullable would break every app that reads them. So "not set" is "equal to the value a new options object has".

## Changes

- `Plugin.Maui.Spine.Core/Core/StyleOptionsMerge.cs` (new, internal): `Inherit(target, inherited, pristine)` gives the target the inherited value of every public read-write property the target leaves at the pristine value. Arrays are compared by their elements. The properties of a type are read once.
- `SpineStyleOptions<TSelf>.Resolve` calls it when a control has options of its own and the app has a resource. `TSelf` is marked for the trimmer (`DynamicallyAccessedMembers(PublicProperties)`).
- `tests/Plugin.Maui.Spine.Core.Tests/StyleOptionsMergeTests.cs`: eleven tests.
- Docs: `rows.md` (the example now does what it shows), `theming.md` (the chain, and the one thing it cannot say), `upgrading.md`, the plan.

## Decisions

- **The default stands for "not set".** The cost: a control's own options cannot put a property back to the default where the app-wide options changed it. Written down in `theming.md` with an example. The alternative (tracking which setters ran) needs a backing field and a flag for each of 190 properties.
- **Reflection, once per type, at resolve time only.** The effective object is cached per options object and theme version as before, so the merge runs when a control first draws with its own options and after a theme change.
- **`InheritColorsFrom` stays** (abstract, called after the merge). It now finds nothing to fill in the eight types, but a type outside Spine may keep state there.
- **Behaviour change.** Options that relied on being complete change: a property they leave at its default now follows the app-wide options. Listed in `upgrading.md` as something to check.

## Verified

- Core tests 293 pass.
- The Showcase on the iPhone 17 Pro simulator with a temporary probe (not committed): app-wide `DefaultSpineRowStyleOptions` with a 24-point bold title, a 76-point row and a 16-point icon; one row with `StyleOptions` that set only a red title drew the red title in the app's 24-point bold with the small icon, like its neighbours.

Not checked: Android and the Mac at runtime (the code is shared), the other seven option types on screen (same base class, covered by the unit tests for each kind of property), a trimmed Release build.
