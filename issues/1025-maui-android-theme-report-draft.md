# Draft report for dotnet/maui: on Android, plain controls only partly follow a theme change while the app is open

**Status:** Draft. Not posted. The owner reads it first (issue #1025).
**Where it would go:** a new issue in `dotnet/maui`, type "Bug", platform Android.
**Searched first:** not yet. Before posting, search dotnet/maui for `RequestedThemeChanged` with `Label`,
`Picker`, `uiMode` and "theme change", and link anything found.

---

## Title

[Android] After a light/dark change while the app is open, Entry text follows the new theme but Label, Picker, DatePicker, the window background and control tints keep the old one

## Description

`MauiAppCompatActivity` handles `uiMode` itself (`ConfigChanges.UiMode`), so the activity is not recreated when the
device changes between light and dark. Native views keep what they read from the theme when they were created,
and MAUI updates only some of it. With no styles and no colours set, the result is a mix of two themes on one
page until the page is created again.

## Steps to reproduce

1. `dotnet new maui -n BareApp` (MAUI 11.0.10, .NET 11).
2. Delete `Resources/Styles/Styles.xaml` and `Colors.xaml` and their entries in `App.xaml`, so no implicit style
   sets a colour.
3. Put plain controls on `MainPage`, nothing set on any of them: `Label`, `Button`, `Entry` with a placeholder,
   `Entry` with text, `Editor` with text, `Picker`, `DatePicker`, `SearchBar`, `Switch` on and off, `CheckBox`,
   `RadioButton` checked and unchecked, `Slider`, `ProgressBar`.
4. Run on an Android emulator in light mode (Pixel 10 Pro image).
5. With the app open: `adb shell cmd uimode night yes`.

## Expected

Every control looks as it does when the app is started in dark mode.

## Actual

- The window background stays white.
- `Entry`, `Editor` text and placeholders and the `SearchBar` placeholder change to the dark theme's colours, so
  they are white on the white window and cannot be read.
- `Label`, `Picker` and `DatePicker` text keep the light theme's colour.
- Underlines, the switch, the check box and the radio button keep their light tints.

Starting the app again in dark mode shows everything right.

## What was seen and what was not

- Seen on the emulator, in the app from the steps above: the four points under "Actual" (picture:
  `c5-bare-maui-android.png`, kept with the evidence app).
- Seen in an app that repaints the window itself after the change, not in the bare app (there the stale window
  hides it): a `RadioButton` sits on an opaque box in the old window colour.
- Read in the source (decompiled 11.0.10), not stepped through:
  - `InputView` and `SearchBar` subscribe to `Application.RequestedThemeChanged` and raise `TextColor` and
    `PlaceholderColor` again; `EditTextExtensions.UpdateTextColor` with no colour reads
    `android:textColorPrimary` from the theme again. That is why entries follow.
  - `TextViewExtensions.UpdateTextColor(TextView, Color?)` keeps the colours the view had when first mapped and
    puts those back for "no colour", so a `Label` cannot follow even if it were mapped again. `Picker` and
    `DatePicker` are not `InputView`s and are not mapped again.
  - `RadioButtonExtensions` gives the button a `BorderDrawable` whose default fill is `android:windowBackground`,
    read once.
  - AppCompat keeps tint lists per context and does not drop them at a configuration change, so a view made
    again in the same activity would still get the old tints.
- Not tried: iOS and Windows (both follow in the apps seen), MAUI 10, a physical device, `UseMaterial3`.

## Notes for the owner

- The evidence app is `c5/BareApp` in the session's scratchpad: copy it somewhere durable, or make it again from
  the steps, before posting. A public repository with it would help the report.
- The report asks for one of two things: recreate nothing but map every theme-dependent default again (and stop
  remembering the first default in `TextViewExtensions`), or document that an app must set colours or recreate.
- Spine works around it since #1025 (`PlainControlTheme`); that can be named as a workaround once posted, without
  naming any app.
