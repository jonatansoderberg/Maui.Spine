# Issue #1051 — Registration: one shape, order-independent, Spine in every name (E4)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1051
**Branch:** issue/1051-registration
**Status:** In Progress

## Plan

Step E4 of `docs/plans/out-of-the-box.md`, in seven commits:

1. A failing test for `UseSpineScanner()` before `UseSpine()`, then the fix.
2. `UseSpine()` twice is guarded.
3. `UseSpinePurchases` works before or after `UseSpine()`; a second call still throws, and says why.
4. The seven calls without `Spine` in the name get `UseSpine…` names; the old names forward, marked obsolete.
5. The three extension classes in `.Extensions` namespaces move to the package's root namespace, if a consumer
   with the old `using`, one with none and one with `ImplicitUsings` off all compile without an ambiguous call.
6. The server's `SpineAIOptions` and `SpinePushNotificationsOptions` become `…ServerOptions`.
7. `packages.md`, the wiki, READMEs, samples, the template and the skill files follow.

## Changes

## Decisions
