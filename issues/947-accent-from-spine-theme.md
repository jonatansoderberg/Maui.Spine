# Issue #947 — CodeField and the scanner marking take the accent from SpineTheme

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/947
**Branch:** issue/947-accent-from-spine-theme
**Status:** Completed

## Plan

Step C8 of `docs/plans/out-of-the-box.md` (#924), first half. `CodeField` and `ScannerOverlay` looked up the literal
resource key `"Accent"`. They ask `SpineTheme.GetAccent` like the other controls that paint with the accent.

## Changes

- `CodeField`: `AccentColor ?? SpineTheme.GetAccent(theme) ?? system blue`; the private `Resource` lookup is gone.
- `ScannerOverlay`: `SpineTheme.GetAccent(theme) ?? FallbackAccent`.
- `code-field.md` and the XML comment on `AccentColor` say where the accent comes from.

## What changes for an app

- Under `UseSpine` with the default `SpineThemeOptions`: nothing. `Accent` is the key Spine keeps at the accent in
  effect, and `GetAccent` reads the keys that accent comes from. None of the apps defines an `Accent` resource of its
  own or renames the keys.
- An app that renamed or turned off `SpineThemeOptions.AccentKey`, or uses the control without `UseSpine`, now gets
  its `Primary` / `PrimaryDark` instead of system blue.

## Decisions

- **Only the lookup.** The second half of C8 changes what apps look like or adds API and waits for answers: the
  charts' `DodgerBlue` default, a text variant of the accent for light accents (yellow), Android's `colors.xml` from
  the accent.

## Verification

- The core and Scanner built for iOS and Android.
- **Not seen on a device.**
