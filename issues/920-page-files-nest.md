# Issue #920 — Page files nest and strings embed by themselves

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/920
**Branch:** issue/920-page-files-nest
**Status:** Completed

## Plan

Found in the out-of-the-box review of 2026-12-09. Every app writes six project-file lines per page for the
three-file page pattern, and a `<Compile Remove="**\*.ViewModel.cs" />` that exists only so the view models can be
included again with `DependentUpon`: 140 of 230 lines in Home's project file, 119 lines in Glukos, 77 in
Hockeymatch, 58 in AI:Dash Connect, 56 in Almanacka, about 800 in the Showcase. The docs said view models are
"excluded by a wildcard by default", which nothing does. Every app also embeds its string documents by hand, with a
`WithCulture="false"` that is easy to forget.

Both go into `Plugin.Maui.Spine.targets`, which every app already imports through the package.

## Changes

- `src/Plugin.Maui.Spine/build/Plugin.Maui.Spine.targets`:
  - `*.View.xaml` and `*.ViewModel.cs` get `DependentUpon` their code-behind (`MyPage.cs`), when the project has
    not set one and that file is beside them; the view keeps the `MSBuild:Compile` generator it had.
    `SpinePageNesting=false` turns it off.
  - `Resources\Strings\*.xml` is embedded with `WithCulture="false"` unless the project embeds it already.
    `SpineEmbedStrings=false` turns it off.
- Showcase: the 89 view entries, the 87 view model entries, the `Compile Remove` and the strings entry are gone
  from `MauiSpineSampleApp.csproj` (1 064 lines to 273). Two sheets declared in another page's file keep an entry.
- Docs: `page-pattern.md` ("Project file entries"), `getting-started.md` (step 6), `strings.md`,
  `macos-options.md`, `packages.md` (build assets); the `spine-page` and `spine-setup` skills.

## Decisions

- **Nesting is done in the build, not only in the IDE.** `DependentUpon` is not cosmetic for XAML: MAUI names the
  embedded XAML after the class in the file it depends on, and fails with MSB3041 when the file does not exist. The
  first version nested by name alone and stopped the Showcase's build on `KeyboardSheetPage.View.xaml`, whose class
  is declared in `KeyboardPage.cs`. So the file must exist, and the project's own `DependentUpon` always wins.
- **Existing apps are untouched.** Their entries set `DependentUpon` themselves, and a `Compile Remove` followed by
  `Compile Include` gives the same items as before. They can delete the entries when they move to this version.
- **The strings folder is a convention, not an option.** `Resources/Strings/` is where every app has them; another
  folder is embedded by hand as before.

## Checked

- The Showcase's evaluated `Compile`, `MauiXaml` and `EmbeddedResource` items for `net11.0-ios` before and after:
  the same 230, 97 and 7 items, the same `DependentUpon` and `WithCulture` on every one (one view that had no
  generator hint now has it).
- The Showcase builds for `net11.0-ios` (simulator).
- Not run on a device, and not built for Android or Windows: the change is in evaluation only and has no
  platform condition.
