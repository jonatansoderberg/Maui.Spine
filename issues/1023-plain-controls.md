# Issue #1023 — C5: plain controls look like the platform's

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1023
**Branch:** issue/1023-plain-controls
**Status:** Completed

## Plan

Step C5 of `docs/plans/out-of-the-box.md`, decided as "the platform's default": Spine adds no implicit styles.

1. Create an app from the `spine-app` template (the released 0.261209.1836, .NET 11), add a page of plain MAUI
   controls with nothing set, and run it unchanged on the iPhone simulator and the Pixel emulator, light and dark.
2. Go through what Spine and the template ship that changes a plain control without being asked.
3. Take out what restyles one; write the rest into the wiki, with how an app styles plain controls itself.

## Changes

- `docs/wiki/theming.md`: new section "Plain MAUI controls": what each looks like on iOS and Android, where
  Android's tint comes from, how an app styles them, the three things Spine does to a plain control unasked, and
  that plain text on Android does not follow a theme change while the app is open.
- `docs/wiki/getting-started.md`: the `App.xaml` in the manual set-up no longer merges the MAUI template's
  `Colors.xaml` and `Styles.xaml`.
- `docs/wiki/macos-options.md`: the white title bar comes from the MAUI template's page style; an app without
  that file does not have it.
- `docs/wiki/upgrading.md`: the MAUI template's `Styles.xaml` and start-up setter strips, with what to keep.
- `docs/plans/out-of-the-box.md`: C5 done, the decision and the open question.
- No code changed.

## What was found

Spine's source has no implicit style: `SpineStyles` (labels, buttons) and `SpineIconButtonStyles` are added by
key. The `spine-app` template has no `Styles.xaml` and an empty resource dictionary in `App.xaml`. What touches a
plain control:

| Found | Where | What it does | Kept |
|---|---|---|---|
| `SpineInstantSwitch` | `Extensions/SwitchHandlerExtensions.Apple.cs` | A gesture recogniser on every `UISwitch`: a tap settles when the touch lifts | Yes: behaviour, not look |
| `SpineCompactSwitch` | `Platforms/Windows/HandlerExtensions.Windows.cs` | Every `ToggleSwitch` loses its 154-point minimum width and the empty "On"/"Off" column | Yes: the space was for text MAUI never shows. The one place Spine changes a plain control's size. Not seen: Windows was not run |
| `colorPrimary` in `colors.xml` | `templates/spine-app/Platforms/Android/Resources/values` and `values-night` | Android's theme tint is the default accent, not MAUI's purple | Yes: it is the app's file, and where Android's tint is set |
| Scroll insets, font features, materials, menus, compact buttons | handler mappers in `Extensions/` and `Platforms/` | Act on an attached property or a keyed style, or on scroll insets | Yes: nothing happens to a control that has not asked |
| The MAUI template's `Styles.xaml` (28 implicit styles) and `UsePlatformThumb` in `App.xaml.cs` | `samples/MauiSpineSampleApp` | The Showcase restyles every plain control and strips `ThumbColor` at start-up | Left for H6 (template leftovers), which lists it |
| `App.xaml` with the template's dictionaries | `docs/wiki/getting-started.md` | Told a new app to merge `Styles.xaml` | Removed |

## Seen

`spine-app` template app, Spine 0.261209.1836, .NET 11, one added page of plain controls:

- **iPhone 17 Pro simulator (iOS 26.4), light and dark, switched while open:** all as the platform's. Text button
  in blue, bordered fields, a glass search bar, green switch, blue check box, slider and progress bar, grey
  spinner. Everything follows the theme.
- **Pixel 10 Pro emulator, started light and started dark:** Material controls in the template's blue. Right in
  both.
- **Pixel emulator, theme changed while open:** the window follows, the `Label`, the `Picker`'s and the
  `DatePicker`'s text do not (dark on dark after light to dark; light on light, with the underlines, after dark
  to light), and the radio buttons keep a box in the old theme's background. `Entry` and `Editor` text follows.
- **The same page in a MAUI app without Spine and without the template's styles, on the emulator:** the window
  stays light after the change to dark, and the `Entry`, `Editor` and `SearchBar` text turns white on it. So the
  cause is MAUI's: plain controls read the theme when they are created. Spine's repainted window changes which
  texts become unreadable.

Not seen: the Mac and Windows; a label with one of Spine's text styles after a theme change on Android (the
styles set no colour, so it is expected to behave as a plain label).

Pictures: `c5-plain-controls.png`, `c5-bare-maui-android.png`.

## Decisions

- **No code.** Nothing Spine or the template ships restyles a plain control, apart from the Windows switch width,
  which removes empty space and was left.
- **The Android theme change is documented, not fixed.** The cause is in MAUI, and following the theme for every
  plain text view is a feature with a cost of its own (every label would be tracked). It is written into the plan
  as an open question for the owner.
- **The Showcase keeps its `Styles.xaml` for now.** Its pages use keys from it; taking it out is H6.
