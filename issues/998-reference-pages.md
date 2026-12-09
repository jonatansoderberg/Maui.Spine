# Issue #998 — Showcase: reference pages an app can copy

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/998
**Branch:** issue/998-reference-pages
**Status:** Completed

Step H4 of `docs/plans/out-of-the-box.md` (#924).

## Plan

- A small notes app in four pages, written the way an app writes them: a fetched list, a detail page, a form in a sheet, a settings page. No `SampleLayout`, no helper of the Showcase's.
- The files live in `templates/spine-app`, where step A9 builds the project template from them. The Showcase links them into its build as they are and opens them from a "Reference app" entry at the top of its start page.
- A custom transition in two methods, and tabs as a variant of the same files.
- One wiki page with every file in full, checked against the files by a test.

## Changes

- `templates/spine-app/Pages`: `NotesPage` (list: `Load` / `TaskState`, `StateView`, `CollectionView` with `SafeArea.PageMargin`, `Tap.Command` with `{PageCommand}`, two page actions), `NotePage` (parameter, text styles, `PrimaryButton` / `DestructiveButton`, `ShowConfirmAsync`), `EditNoteSheet` (parameter and result, `SpineForm` / `SpineSection` / `SpineEntryRow` / `SpineRow`, `Confirm` and `Cancel` page actions, `OnCloseRequestedAsync`), `SettingsPage` (appearance and language as menu rows, the version from `Plugin.Maui.Spine.Versioning`). Three files each, namespace `MyApp.Pages`.
- `templates/spine-app/Services`: `Note` and an in-memory `NoteStore`. `templates/spine-app/Resources/Strings`: `strings.xml` and `strings.sv.xml`; every title, attribute titles included, is a key.
- Showcase: the files are linked in `MauiSpineSampleApp.csproj` (`Compile`, `MauiXaml`, the two strings documents under the logical name they have in an app, two `SpineAppXmlns` items). `Pages/Reference/ReferencePage` opens the list, holds the transition switch and says where the tabs are. `FadeTransitions` is the transition an app would write; `SwitchableTransitions` is the Showcase's own wrapper that picks it or the default.
- The Showcase's own settings page is now `ShowcaseSettingsPage`, since two `SettingsPage` types cannot share the global XAML namespace.
- `XmlStringProvider.Add` adds a document to a culture that already has one (it replaced it), so an assembly can hold several strings documents of one culture. Tests in `XmlStringProviderTests`.
- `docs/wiki/reference-app.md`, linked from the README, `getting-started`, `page-pattern`, `settings-pages`, `tab-host`, `custom-transitions` and the `spine-page` skill. `docs/wiki/strings.md` and `upgrading.md` say that several documents of one culture are read as one.
- `ReferenceAppDocsTests` (Core tests): each listing on the wiki page equals its file; every file under `templates/spine-app/Pages` is listed; `SPINE_UPDATE_DOCS=1` rewrites the listings.

## Decisions

Decisions to review:

- **A notes app, not five unrelated pages.** List, detail, form and settings open from each other, so parameters, results and the reload after a change are shown where an app has them.
- **The reference pages are the template's files, in `templates/spine-app`, not a folder inside the Showcase.** One copy: the Showcase compiles what `dotnet new spine-app` will hand out. The Showcase folder `Pages/Reference` holds only the entry page and the transition.
- **Tabs are a variant, not a page of the Showcase.** A page with `[NavigableTab]` puts the whole app in the tab host and Spine refuses to start when the root page is not a tab. The two root pages carry both attributes between `#if (Tabs)` and `#else`: the template engine's condition, which is also valid C# with the symbol undefined, so the Showcase builds the form without tabs. The wiki shows both forms. The form with tabs has not run anywhere yet; A9 builds and runs it.
- **A new, smaller settings page** in place of reusing the Showcase's: that one has the accent catalogue, an About sheet and a link to this repository's issues. The Showcase's page was renamed, not the reference one, so the page an app copies has the name an app uses.
- **The custom transition is a fade behind a switch.** `ISpineTransitions` is one service for the app, so the Showcase registers a wrapper that delegates to the default or to `FadeTransitions`; the switch is off at start and the catalogue keeps the slide.
- **Dialogs through `INavigationService`.** The step's text names `IDialogs`; there is no such type. `ShowConfirmAsync` on the navigation service is the API.
- **Drift is caught by a test, not prevented by generation at build time.** The wiki page is a normal file that reads well on GitHub; the test fails when a listing and its file differ and rewrites the page on request. It runs with the Core tests, which is what is run before a release while CI is off.
- **`XmlStringProvider.Add` now adds.** A second document of the same culture used to replace the first without a word, which is what the linked strings ran into (`NOTES.TITLE` in the header). A key in two documents takes the text of the one added last.
- **Strings in English and Swedish** for the reference app, the Showcase's two languages, so the language row has something to choose.

## Checked

- Showcase built for `net11.0-ios` and `net11.0-maccatalyst`: 0 errors.
- iPhone 17 Pro simulator, light and dark: the Reference app page; the list (loaded after the spinner's wait); a note; Edit (the sheet with the note's values, Save returns and the page shows the saved note); the discard question after a change and Cancel; New note (Save dimmed until there is a title, the list reloads with the new note); Delete's confirm dialog; Settings from the gear; the appearance menu (Light to Dark) and the language menu (Swedish: titles, buttons, the date and the menu itself follow; then back to the system's). With the fade on, pages open and close.
- Core tests: 169 pass, the five new ones included.
- Not checked: the Mac (the build starts and stays running, but nobody was at the computer to allow looking at its window); Android and Windows (not built); the tabs form (A9); VoiceOver; the error state of the list (the store never fails).
