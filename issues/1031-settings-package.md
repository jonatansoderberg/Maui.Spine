# Issue #1031 — A settings package: About sheet, About section, theme row and language row (D2)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1031
**Branch:** issue/1031-settings-package
**Status:** Completed

## Plan

Step D2 of `docs/plans/out-of-the-box.md`, decided as "About, theme, language": an own small package, the look unchanged.

- `Plugin.Maui.Spine.Settings` with `AboutSheet`, `AboutSection`, `ThemeRow` and `LanguageRow`, modelled on the Showcase's settings page and About sheet and on `PurchasesSection`.
- The Showcase and the `spine-app` template move to it. Before and after pictures on the iPhone simulator and the Android emulator, compared pixel by pixel.
- Strings in English and Swedish, a wiki page, `packages.md`, `upgrading.md`, the settings convention.
- Check that a sheet whose view model sets a localized title keeps it.

## Changes

- New package `src/Plugin.Maui.Spine.Settings` (references the main package, Common, Rows, Markdown and Versioning):
  - `AboutSheet` and `AboutSheetViewModel`: `about.<language>.md`, falling back to `about.md`, in a `MarkdownView`; the title "About <app>"; both follow a language change.
  - `AboutSection`: the About row, the app's rows (`Rows`, the content property), the Version row; texts follow the language.
  - `ThemeRow` and `LanguageRow`: `SpineRow`s with icon, title and menu filled in. `LanguageRow.Languages` is the list of language codes.
  - `SpineSettingsOptions` (`AppName`, `AboutFile`) and `UseSpineSettings`, which `UseSpine()` runs through a `SpineModule` item.
  - Strings `Spine.Settings.*` in English and Swedish; seven icons copied from the icon set under a `spinesettings` prefix.
- Showcase: the settings page uses the package; `AboutPage` and nine strings per language are gone; the accent names follow a language change through the string store's `Changed`. Script step `about`.
- Template `spine-app`: the settings page uses the package, its view model is empty, an `about.md` and `about.sv.md` to start from, eight strings per language gone.
- Docs: `docs/wiki/settings-package.md`; `settings-pages.md`, `packages.md`, `README.md`, `upgrading.md`, `reference-app.md`, `macos-options.md`, the plan. `Spine.slnx` and `Spine.Packages.slnf` list the project.

## Decisions

- **Name `Plugin.Maui.Spine.Settings`**, with `ThemeRow`, `LanguageRow`, `AboutSection` and `AboutSheet` in the namespace of the same name.
- **No builder call.** The package declares a `SpineModule`, so `UseSpine()` registers the sheet. `UseSpineSettings(o => …)` after it only sets options.
- **The rows are `SpineRow`s**, so every row property works and an `Icon` or `Title` the app sets wins.
- **`AboutSection` takes the app's rows between the About row and the Version row.** The convention's third row, Send feedback, differs per app (a mail, an issue page), so it stays the app's; the notifications row and the account section stay the app's too, as decided.
- **`LanguageRow.Languages` is a string of codes** (`"en,sv"`): the string store does not know which documents an app has.
- **The icons are copies** of the icon set's, so the package does not bring the whole icon package.
- **A menu is given to a row after its selection is set.** A row reads its menu's selection when it gets the menu and follows changes only while it is on screen; with the menu set first the rows showed no value. Found in the first comparison.
- **The title bug needed no code.** Since #918 an attribute without `Title` leaves the view model's title alone, for sheets as for regions. `AboutSheet` relies on it; its title stays, in English and after a change to Swedish. `macos-options.md` now says so for sheets.
- **The version scheme is not forced on an app.** The package reads `SpineAppInfo`; `Plugin.Maui.Spine.Versioning`'s build files are not transitive, so an app still references that package itself for its build to set the version.

## Checked

- iPhone 17 Pro simulator and Pixel 10 Pro emulator, light: the settings page and the About sheet before and after. The only pixels that differ are the clock and the build id in the Version row.
- Emulator: the theme menu (System, Light, Dark with icons) sets Dark; the language menu ("Same as the system", English, Svenska) sets Swedish, and every text of the package follows, also the sheet's title and text.
- Core tests 208 and Controls tests 171 pass; the Showcase builds for iOS, Android and Mac Catalyst; the package packs.
- Not checked: Windows; the Mac beyond a build; VoiceOver and TalkBack; the template as an app of its own (its pages are compiled into the Showcase).
