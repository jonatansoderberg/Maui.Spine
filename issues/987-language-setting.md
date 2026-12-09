# Issue #987 — The string store remembers the chosen language

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/987
**Branch:** issue/987-language-setting
**Status:** Completed

Step D8 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`), the decided part: "the string store
remembers the chosen language, as the theme service remembers the theme; 'follow the system' clears it. The Showcase
and the settings convention get a Language row."

## Plan

A culture set on `ISpineStrings.Culture` was already stored and applied at the next start. What was missing is the
way back and the difference between "chosen" and "the system's": a settings page could not tell which it was showing,
and nothing removed the stored culture. So the store gets the choice as a value of its own.

## Changes

- `ISpineStrings.Language` (`CultureInfo?`): the chosen language, `null` to follow the system. Setting it sets
  `Culture` to it, or to the culture the store started in, and raises `Changed`.
- `SpineStrings`: keeps the culture it started in; setting `Culture` to another culture sets `Language` (what it meant
  before: that culture was stored).
- `StringsSetup` (main package): stores `Language` under the same `Preferences` key as before and removes the key for
  `null`. A culture stored by an earlier release is read as the choice.
- Showcase: a Language row on the Settings page (Display section): "Same as the system", English, Svenska;
  `Settings.Language` and `Settings.Language.System` in both strings documents.
- Docs: `strings.md` ("Language" replaces "Culture"), `settings-pages.md` (a "Language" section and the sample
  paragraph), `upgrading.md`, the plan's D8 row.
- Tests: `SpineStringsLanguageTests` (five).

## Decisions

- **`Language` beside `Culture`, not a nullable `Culture`.** `Culture` is read all over (formatting, plural forms) and
  must always have a value. `Language` is what a settings row shows and sets.
- **Setting `Culture` still chooses a language.** Apps set it today and expect it stored. An app that sets it at
  every start to a culture it worked out itself pins that culture as before; `options.Strings.Persist = false` is the
  way out, as before.
- **`Changed` is raised when the choice changes although the culture stays the same** (choosing the system's own
  language, or giving that choice up). The choice is what gets stored, and a settings page shows it.
- **The interface got a member.** An app with its own `ISpineStrings` implementation has to add it; none of the apps
  has one.
- **"The system's language" is the culture the store started in.** iOS and Android restart an app when the system
  language changes, so it is not followed while the app runs.
- **The language's own name comes from `CultureInfo.NativeName`,** with a capital first letter, in the Showcase and
  in the convention.
- **Not done, not decided:** syncing `CultureInfo.CurrentUICulture`, and picking the first of the system's languages
  that the app has a document for. The plan's row says so.

## Checked

- `Core.Tests` 147 pass (five new).
- Main package (with Common) builds for `net10.0-ios`, `net10.0-android`, `net10.0-maccatalyst`; the Showcase for
  `net11.0-ios`.
- iPhone 17 Pro simulator (system language English): the row said "Same as the system"; the menu listed the three
  choices with the first checked; Svenska turned the page Swedish at once (title, sections, rows, the build date);
  after a restart the app started in Swedish with Svenska checked; "Samma som systemet" turned it English; after
  another restart it was English with "Same as the system". Left that way.
- Not run: Android, the Mac, Windows. No platform-conditioned code was touched (`Preferences` is MAUI's).
