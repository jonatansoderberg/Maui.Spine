# Issue #955 — Showcase: the settings page follows the settings convention

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/955
**Branch:** issue/955-showcase-settings-page (on `issue/930-spine-form`, #932)
**Status:** Completed

Step H3 of `docs/plans/out-of-the-box.md` (roadmap #924).

## Plan

Go through `docs/wiki/settings-pages.md` row by row against the Showcase's settings page and change what differs: the swatches, the literals and the About sheet.

## Changes

- `SettingsPage.View.xaml`: the accent has a section of its own. The swatches are in a `WrapLayout` with 44-point tap targets, lined up with the rows' titles (the padding comes from `SpineRowStyleOptions`, as on the Rows page). Under them an Any colour row with a `ColorWell`, shown where `ColorPicker.IsSupported`; where it is not, a row with the accent's name stands over the swatches. Every header and title is a `{String Settings.…}`.
- `SettingsPage.ViewModel.cs`: `PickAnyColor` opens the system's picker, the app's accent follows it while it is open, and closing without a pick puts the accent back. The theme menu's titles, the accents' names and the build date come from `ISpineStrings` and are set again each time the page shows, so they follow a language change made on the Strings page.
- `SettingsPage.cs`, `AboutPage.cs`: the titles are keys (`Settings.Title`, `Settings.AboutApp`).
- `AboutPage.ViewModel.cs`: reads `about.<language>.md` when the app has one, otherwise `about.md`, and again when the language has changed.
- `Resources/Strings/strings.xml`, `strings.sv.xml`: 23 `Settings.*` keys each. `Resources/Raw/about.sv.md`: the About text in Swedish.
- `docs/wiki/settings-pages.md`: the Sample paragraph says what the page has now.

## Decisions

- No Language row. `ISpineStrings.Culture` is not saved between launches, so a row for it would need its own storage and a line at startup; the Strings page keeps the language switch as its sample. The page follows the language the app runs in.
- The row icons keep their badges: the grey style without badges is `DefaultSpineRowStyleOptions` in the app's resources, which would change every row of the Showcase, the Rows page's examples included. Whether that style becomes the default is step C3 of the plan.
- The ring round the swatch in use stays in the swatch's own colour, as before.
- The accents' names stay English in `SampleAccent` (every sample page's header menu uses them); the settings page looks its own names up by `Settings.Accent.<Name>`.
- Based on #932: the page is a `SpineForm` there, and the title key needs #919, which #932 builds on.

## Checked

iPhone 17 Pro simulator, iOS 26.4, dark mode:

- English: the page, a swatch picked (ring and well follow), Any colour opens the system's picker titled "Accent", a colour picked there becomes the app's accent on every page and no swatch is ringed, the About sheet.
- Swedish (launched with `-AppleLanguages "(sv)"`): the title "Inställningar", the sections and rows, the theme menu's value "Mörkt", the build date "9 dec 2026", the About sheet's title and text.
- Builds for iOS and Android, 0 errors.

Not checked: Android and Windows on a device (the name row over the swatches), the Mac, light mode, VoiceOver's reading of the swatches, a language change while the app runs.
