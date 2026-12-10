# Plan: out of the box, what nine apps taught Spine

**Started:** 2026-12-09
**Last updated:** 2026-12-10, after every feature page of the wiki moved to the page template (G2, #1066: `docs/wiki/page-template.md`, `ci/wiki-check.py`; 68 pages follow it, 13 keep a shape of their own), which followed the Showcase's template leftovers (H6, #1061: the styles and colours nothing used, and the `ThumbColor` strip as XAML), which followed the package tables from the project files (G4, #1059: `ci/package-tables.py` and its `--check`), which followed every test project before a release (F9, #1057: `ci/test-all.sh`, in the release workflow), which followed the layout generator only where there are layout files (F5, #1055), which followed visible platform support (E7, #1053: `IsSupported` on four attached properties and one console line where one cannot act), which followed registration in one shape (E4, #1051: order-independent calls, `UseSpine…` names, no usings for the three calls that had their own namespaces, server options renamed), which followed the style options' cascade (E1, #1049: every property merges own, app-wide, default), which followed the service extras (D13, #1047: the push switch, the offer as text, the server endpoints as Azure Functions), which followed focus for a remote and a keyboard (D10, #1045: `KeyFocus` and `SpinePage.OnKey`, Android), which followed the navigation gaps (D12, #1043: search behind a button, a tab switch with a parameter and a way back, the view's own appearing hook), which followed the sheet fixes and `CloseSheetAsync` (D11, #1041), which followed the small helpers (D9, #1039), which followed links (D7, #1037), which followed the empty state and the refresh error line of `StateView` (D6, #1035), which followed hero pages on the real header bar (D5, #1033), which followed the settings package (D2, #1031) and the desktop options in one place (C10, #1029), which followed an open sheet's surface following a theme change on iOS and the Mac (#1027, found in a check of all of it on the Mac, where every test project also passed), the Android theme refresh and the row height of icon buttons (#1025), which followed C5 (#1023) and the review fix-ups (#1021). Every step that was decided is merged; the issue or issues are in each row. **Done (63):** A1 to A9, A11, B1 to B6, C1 to C7, C9, C10, D1 to D3, D5 to D13, E1 to E9, F1, F2, F5, F6, F8, F9, G1, G3 to G6, H1 to H6. **Partly done (3):** A10 (the release tooling is shipped, no app has released with it), B7 (the Showcase's grids are right; the report to dotnet/maui is drafted in `issues/937-maui-report-draft.md` and not posted), C8 (first half). **Parked (2):** D4, F10. **Proposal (4), each needing a decision on its shape before it can be built:** F3, F4, F7, G2. Nothing here was run on Windows beyond the release workflow's build and tests, and little on Android or the Mac: see "Verification backlog". **Released** as 0.261210.1909 on 2026-12-10, with the steps merged since 0.261209.1836 (2026-12-09, which all eleven app repositories were moved to that day). Before the release every test project passed on a Mac (2 065 tests) and the Showcase was looked at on an iPhone simulator, an Android emulator and the Mac: the start page, the settings with the About sheet, a sheet, the Rows page, the list that loads and the hero page. It was the first release whose workflow ran the tests, and all 2 065 passed on Windows at the first run; the two new package ids (`Plugin.Maui.Spine.Settings`, `Plugin.Maui.Spine.Server.AzureFunctions`) were published with the other 50. The apps are moved to it next, following [Upgrading](../wiki/upgrading.md).
**Roadmap issue:** #924

Nine apps are built on Spine: AI:Dash, HOME:Dash, Glukos, Orientera, Hockeymatch, Almanacka, Home, TV:Dash and
Spine.FileManager. Each was read for what it overrides, works around or copies, and the main package API, the control packages,
the service packages, the wiki and the Showcase were read for uniformity. The same things turn up in most apps. This
plan moves them into Spine, so that a new app looks and behaves right on each platform without hand adjustment, and
the existing apps can delete what they carry today.

The rule for a step: it is in the plan when at least two apps do the same thing by hand, or when Spine's own docs tell
every app to paste it. What one app does for its own design stays in that app.

Status values: **Proposal**, **Ready**, **In progress**, **In review**, **Done**, **Parked**.
**Proposal** means the shape still needs a decision (see Open questions); **Ready** means it can be built as written.

Apps in the evidence columns: AD = AI:Dash, HD = HOME:Dash, GL = Glukos, OR = Orientera, HM = Hockeymatch,
AL = Almanacka, HO = Home, TV = TV:Dash, FM = Spine.FileManager, SC = the Showcase.

## Steps

### A. Setup: nothing to write that Spine can know

| # | Step | Evidence | Change in Spine | Status |
|---|---|---|---|---|
| A1 | Attribute titles are string keys | A localized title set by the view model is overwritten by the attribute's: AD 5 guards, HD 7 handlers for 14 pages, GL 14 re-sets, HO 13 pages, HM 2, FM 4, OR; the workaround is printed in `macos-options.md` | `[Navigable*(Title)]`, `TabTitle` and `[PageAction]` text resolve through the string store and follow a language change; an empty attribute title no longer clears the view model's | Done (#918) |
| A2 | Page files and strings need no project entries | Two csproj items per page: HO 140 lines, GL 119, HM 77, AD 58, AL 56, SC 176; `WithCulture="false"` for strings in every app | The main package's targets nest `X.View.xaml` and `X.ViewModel.cs` under `X.cs` and embed `Resources/Strings/*.xml` | Done (#920) |
| A3 | Spine's XAML namespaces come with the packages | `GlobalXmlns.cs` with 5 to 9 Spine lines in 9 of 9 apps (SC: 26); getting-started uses unprefixed `<SpinePage>` and never says how; six wordings across the wiki | Each package declares `SpineXmlns` items in its build props; the main package's targets generate the `XmlnsDefinition` lines into the app (opt-out property) | Done (#934 for Spine's namespaces; #985 for the app's own, from `RootNamespace` and the folders that hold its XAML files, so `GlobalXmlns.cs` goes) |
| A4 | The app's assembly is found | `options.AddAssembly(typeof(MauiProgram).Assembly)` in 9 of 9 apps, with a comment about Android; the fallback resolves to Spine's own assembly | The generated module initializer hands the app assembly to the main package; `AddAssembly` stays for extra assemblies | Done (#934) |
| A5 | `AppTitle` and tray tooltip default to the app's name | `AppTitle` repeats `<ApplicationTitle>` in every app; the tooltip repeats `AppTitle` | Default from `AppInfo.Name`; tooltip defaults to `AppTitle` | Done (#934) |
| A6 | The version scheme ships with Spine | `Version.props` copied into each repo and drifting: HO and HM 37 lines behind, HD 16, GL lacks the targets, FM still on `0.1`; the build-date maths with a hard-coded epoch is pasted from the wiki | The props and targets as build assets of a small package; `SpineAppInfo.Version` / `BuildDate` at run time | Done (#989: `Plugin.Maui.Spine.Versioning`, whose build files are `Version.props` and which has `SpineAppInfo.Version`, `BuildDate` and `BuildDateText`; the repository's root `Version.props` is gone) |
| A7 | SVG files and `EnableSvg` | An embed glob per app; `SvgImageSource.EnableSvg="True"` beside `Svg` (OR 26 uses, HO 10, AL 5) although the code attaches by itself; `svg.md` says it is required | Embed `Resources/**/*.svg` by default (opt-out); fix the doc | Done (#941: `Resources\Svg` only; the `EnableSvg` docs are in #925) |
| A8 | Push installs itself | `SpinePushNotifications.Install()` in each app's `Program.cs`; Release builds signed for development fail every push until `SpinePushNotificationsEnvironment` is set (GL) | Install from the module initializer; default the environment from the signing entitlement | Done (#1006: the build reads the provisioning profile the SDK picked, the app its embedded profile; the property still wins) |
| A9 | A project template | Each app started from the MAUI template and then undid parts of it: `Styles.xaml` 436 to 516 lines with one real change (AD, HD, TV, SC), scene delegate, `PrivacyInfo`, Info.plist keys, Android accent overlay, Material 3 | `dotnet new spine-app` and `spine-page`, built from the Showcase's skeleton | Done (#1000): `Plugin.Maui.Spine.Templates` with `spine-app` (`--tabs`, `--framework`, `--applicationId`; `templates/spine-app`, the reference app of H4 with a project around it) and `spine-page` (`--kind region\|sheet\|tab`, `--namespace`). Proven from the packed file: .NET 10 app built for iOS, Android and Mac Catalyst and run on the iOS simulator, tabs app on .NET 11 built and run on iOS. Windows never built; Android and the Mac not run |
| A10 | Release tooling | `ci/release.sh` identical in 4 repos, `release.yml` templated | A reusable workflow or a tool package; apps keep `release.conf` | In progress (#1002), shipped but not proven: `ci/app-release.sh` and the reusable workflow `.github/workflows/app-release.yml`, with `docs/wiki/app-release.md`; the ids one developer's copy had as defaults are settings (`~/.config/spine/release.conf` on the Mac), and `--dry-run` checks without building. Syntax and dry runs checked. No app has switched and nothing was uploaded through it: the first real TestFlight and Play upload is the proof still owed, and the step is done when one app has released that way |
| A11 | Dark launch screen | Own storyboard, colour set and `values-night` (OR, GL) | `DarkColor` on the `MauiSplashScreen` item the app already has | Done (#1009), with nothing built in Spine: MAUI 11 reads `DarkColor` itself, on iOS (an asset-catalog colour and image in place of the launch storyboard) and on Android (`values-night`, `drawable-night`). Seen in the Showcase, light and dark, on the iPhone simulator and the Android emulator. Documented in `theming.md` with what an app deletes and two traps of MAUI 11.0.10: build output from before the `DarkColor` has to be deleted once, and iOS draws the launch screen from a cached asset catalog |

### B. Page frame: margins and clearances

| # | Step | Evidence | Change in Spine | Status |
|---|---|---|---|---|
| B1 | A page padding that takes top and bottom | `PagePadding` is sides only, so pages fall back to numbers: OR 93 literal 16s against 4 uses of the constant, AL 11 × 20, GL 9 pages, HM 7 stacks, SC 2 pages and 3 doc snippets | `{PagePadding Top=12, Bottom=24}` markup extension (sides from `PageMargin`), constants for the standard top and bottom content inset and the readable width; `SafeArea.PageMargin` documented in the wiki, not only in CLAUDE.md | Done (#939) |
| B2 | The grouped page as one element | Background binding, `PagePadding`, `Margin="0,12,0,24"`, `Spacing="28"`, `MaximumWidthRequest="640"` pasted from `settings-pages.md`: HD 10 pages, HO 9, GL, OR 4, AD (4 margin variants), AL, HM, SC 13 backgrounds | A `SpineForm` scroll container: grouped background, page padding, section spacing, readable width | Done (#930) |
| B3 | Bottom clearance without settings | Tabbed apps and apps that set `SafeAreaEdges` lose scroll-under-bottom-bar and add spacers: OR 13 sites and 4 view-model properties, AL, HM bottom paddings 8 to 40; SC itself sets `RegionDefaults.SafeAreaEdges` app-wide | Keep the default on when only the bottom edge is removed; a public bottom-bar inset; a standard space under the last row | Done (#1013): `HeaderBarConstants.PageBottomSpace` (24) after the last row wherever Spine gives the bottom inset, as `SafeArea.BottomSpace` on the scroll view; the default stays on when only the bottom edge is removed; `ViewModelBase.SafeAreaInsets.Bottom` documented as the bar's inset |
| B4 | Sheet content | 13 different content paddings and the default overlay repeated on 17 of 20 sheets (OR); `"75%"` and `"45%"` literals; `SheetPage` style on 5 to 8 sheets (AD, HD) | `SheetDefaults`: detents, grabber, corner radius; a sheet content padding constant; named detents; transparent sheet pages by default | Done (#1015): `SheetDetent.FitContent`; `SheetDefaults.AllowedDetents` and `InitialDetent`; no padding constant (the sides are `PagePadding`, the bottom is B3's). Grabber and corner radius are not part of it. `SheetDefaults.BackgroundColor` / `DarkBackgroundColor` were built and withdrawn before release (#1021): a sheet has no background of its own |
| B5 | Spine's own controls use the page margin | `TopTabs.BarMargin` and Chat's padding are a literal 16 | Default to `HeaderBarConstants.PageMargin` | Done (#939) |
| B6 | Text aligned with a section | `Margin="16,0"` for notes under a section: HD 15, SC 6, HO 10 (`4,0`) and 13 warning labels with three negative margins | `SpineSection.TextInset="True"` on the view, and the inset as a public value | Done (#1011): the attached property sets a view's left and right margin to the section's text inset (16, Mac 12, Windows 1, or the app-wide `DefaultSpineSectionStyleOptions`), keeps its top and bottom margin and touches nothing else; `SpineSection.DefaultTextInset` is the number. The Showcase's six notes use it, and a page with two of them is pixel for pixel what it was on the iPhone simulator. No note or error line and no colour: D4 is parked |
| B7 | A grid inside the page margin on iOS 26 | `SafeArea.PageMargin` does nothing on a `GridItemsLayout`: MAUI 10.0.110 and later give every section `ContentInsetsReference = None` on iOS 26, which overrides the layout margins Spine sets (known since #842 and noted in `regions.md`). Five Showcase grids reach the screen's edges; no app uses the combination yet | Open (#937): Spine's own grid layout through a handler, a request to MAUI, or a margin and a translation per cell | Showcase done (#937: `GridPageMargin` gives the four grids without reorder, their headers and a footer the margin on iOS 26 and macOS 26; the Reorder grid is left). The report to MAUI is drafted in `issues/937-maui-report-draft.md` and not posted: the owner reads it first |

### C. Default look

| # | Step | Evidence | Change in Spine | Status |
|---|---|---|---|---|
| C1 | The header title has a platform default | The title label is unstyled unless the app defines `HeaderBarTitle`; 8 apps define the same style; the key is mentioned once in the wiki | Platform typography by default; the key stays as the override and is documented | Done (#961: the platform's typography when the app has no `HeaderBarTitle` style) |
| C2 | Platform defaults that every app flips | Android title `Left` (SC, OR), Windows header bar in the caption row (4 apps), Mac `UnifiedTitleBar` (3 apps), Windows `IsMaximizable` and `PersistWindowPosition`, transient glass on desktops (AD and HD verbatim) | Change the defaults; the old behaviour stays one option away | Done (#961: Mac one row with a leading title, Android leading title, Windows maximizable and remembered; the Windows title bar stays, see "Decisions"). `regions.md` and the Showcase's `MauiProgram.cs` followed in #981. Transient glass on the Mac done (#965: it follows the pointer, is the default for pages, and a pressed glass button grows 12 % instead of UIKit's fixed swell) |
| C3 | The recommended row style | `DefaultSpineRowStyleOptions` with seven values pasted in HD, GL, OR, HM, AL (OR's copy has drifted); SC shows the other look | The default on Apple platforms, or a named preset | Done (#959: grey glyph by default, a badge for a row that names a colour, `IconBadgeColor` for a whole app). The Showcase Settings page, three places in `rows.md` and the line in `CLAUDE.md` followed in #981 |
| C4 | Row conveniences | `DetailMarquee="True"` on nearly every row (AD 48, HD 18 of 20); a `Switch` in `Accessory` (AD 26, GL 3, SC); prediction and spell check off on every entry row (HD) | `DetailMarquee` as a style option; a switch row in one attribute; entry rows for passwords, URLs and mail switch prediction off | Done (#1017: a detail that does not fit rolls by default, `DetailMarquee="False"` on a row or in `DefaultSpineRowStyleOptions` cuts it; `SpineRow.IsToggled`; email, URL and password entry rows turn spell check and prediction off unless the app set them). Seen on iOS and Android; the cost of many rolling details on Windows is not measured |
| C5 | Styles Spine merges under the app's | Template purple shows through (Android `colorPrimary`, `Switch`, `RefreshView`, `ActivityIndicator`); implicit `Label` ink in all apps; `ContentPage` background fights the Mac title bar; the Showcase strips `ThumbColor` setters at run time | A small default dictionary: page background, label ink, controls on `Accent`; no MAUI template styles needed | Done (#1023): no dictionary. Spine puts no implicit style on a MAUI control, and the wiki says what a plain control looks like and how an app styles it ([Theming](../wiki/theming.md#plain-maui-controls)). Found and left: the Windows `Switch` width, the iOS switch tap, the template's Android `colorPrimary`. The Showcase's `Styles.xaml` and its `ThumbColor` strip are H6. Open: plain text on Android does not follow a theme change while the app is open (MAUI's; see the decision) |
| C6 | Semantic colours and text styles | GL 62 × `#86868B` and 54 × `FontSize="15"`; AL 28 per-platform font sizes and 18 opacities for secondary text; OR 30 label styles; SC 323 font-size and 141 colour literals and a `SecondaryText` resource that does not exist | Tokens (`SecondaryText`, `Separator`, `Destructive`, grouped background, raised surface) and a small type scale that knows the Mac idiom | Done (#991: `SpineColors`, the `…Label` styles and `SpineTextStyle` in `Plugin.Maui.Spine.Core`, published as resources by the theme service; a key the app defines stays the app's) |
| C7 | Shared metrics | Body font on Mac is 13 in Rows, 14 in Markdown, 17 in Chat; a DataGrid row is 56 everywhere while a row is 52/44/38/56 by platform; six secondary greys, five destructive reds, three accent fallbacks, no card radius | One public metrics type used by every options class | Done (#991: `SpineMetrics`; Rows, Section, Markdown, Chat, DataGrid, Calendar and Charts take their shared sizes and colours from it. Visible changes listed in `upgrading.md`. Left: the section header grey, the fill greys and Windows' DataGrid row, see the changelog) |
| C8 | One accent | `CodeField` and `ScannerOverlay` read the `"Accent"` key, charts default to `DodgerBlue` and treat an unspecified theme as dark; HM bypasses the accent because yellow needs a darker text colour; Android `colors.xml` by hand | `SpineTheme.GetAccent` everywhere; a text variant of the accent; Android colours from the accent | First half done (#947: `CodeField` and the scanner marking); the rest waits for answers |
| C9 | Icon buttons | `SvgImageButtonStyle` is used in wiki samples and exists only in the Showcase; header-bar sizes copied onto `ImageButton`s (OR 6, HO, SC start page) | Ship the style; an icon button with the header bar's metrics | Done (#1019: `IconButton`, `CompactIconButton` and `RowIconButton`, `ImageButton` styles merged like the role styles, with the sizes in `SpineIconButtonStyles`). Seen on iOS and Android in both themes; the Mac's and Windows' sizes are not looked at |
| C10 | Desktop options in one place | Tray icon, tooltip and close-to-background set once per desktop (AD, HD, FM, TV); window sizes exist only under `Windows` | `options.Desktop` carries the shared ones; the Mac gets initial and minimum size | Done (#1029): `options.Desktop.ShowTrayIcon`, `TrayIconSvg`, `TrayIconTooltip`, `CloseToBackground`, `InitialWidth` / `InitialHeight`, `MinWidth` / `MinHeight`; a platform option that is set wins; `options.MacOS` has the four sizes too. macOS reopens a window at its last size, so the Mac's initial size is applied at the first start and after its value changes. Seen on the Mac; the Windows code is changed by reading, not run |

### D. Building blocks every app made

| # | Step | Evidence | Change in Spine | Status |
|---|---|---|---|---|
| D1 | Alert, confirm and prompt | `Application.Current.Windows[0].Page.DisplayAlert…`: HD 9, GL 8 (two copies of a helper), HO 12, OR 6, AD 4, and 3 inside Spine; the wrong presenter when a sheet is up (HD) | `IDialogService` (alert, confirm with a destructive role, prompt) with Spine's strings | Done (#929) |
| D2 | Settings and About kit | The About sheet (markdown from `about[.culture].md`) is near-identical in 7 apps; About rows, version text, build date, feedback mail, theme and language rows are pasted from the wiki | `AboutSheet`, `AboutSection`, theme and language rows (with "same as the system"), a notifications row in the push package, an account section in the sign-in package | Done for About, theme and language (#1031): the package `Plugin.Maui.Spine.Settings` with `AboutSheet`, `AboutSection` (the app's own rows between the About row and the Version row), `ThemeRow` and `LanguageRow`, registered by `UseSpine()`; the Showcase and the `spine-app` template use it, pixel for pixel as before on the iPhone simulator and the Android emulator. The colour discs done (#963: `ColorSwatches` in the Rows package). The notifications row and the account section stay the app's (decided) |
| D3 | Buttons and tap targets | Primary and secondary buttons styled per app (HM 6, HD 12, OR 4 styles); OR 58 `TapGestureRecognizer` and no `Tap.Command`; pill buttons at 36 pt | Button styles by role on `Accent`; `Tap.Command` as the documented way, with a pressed state | Done (#993: five `Button` styles by role in `SpineStyles`, keys `PrimaryButton` … `PlainButton`; `Tap.Command` documented in `buttons.md`) |
| D4 | Card, chip, badge, notice | Cards: GL 15, OR, SC 10 with eight radii; chips: OR 4 controls, SC 3 files; status badges: AD 6, OR 6 styles; warning lines: HO 13; toast: TV, FM | A card, a chip row / group, a badge, a section note and a notice | Parked (decided 2026-12-09: cards, chips, badges and notices stay the app's for now) |
| D5 | Hero header | Header buttons drawn by hand with per-platform numbers on the hero page (SC 150 lines, HO, OR 181, HM 45 per page) | `HeroCollectionView` shows the page's actions on the header-bar line; collapse helpers | Done (#1033), as decided: the page's real header bar, no buttons drawn by the control. On an `Overlay` page `HeroCollectionView` takes its compact height from the bar, the bar's title and background come in as the hero closes (they follow the hero, which comes back on a scroll up, not the scroll offset), nothing of the bar's is drawn over the photo before that, and the bar's buttons are tinted for the hero's photo. `CollapseProgress` (0 to 1) is public and bindable; `HeaderBackgroundColor` for a hero without a photo; `IHeaderBarHero` in Core for a list with a collapsing header of its own. An `Overlay` page with a large title and a `HeaderBar.Backdrop` gets the background with the title. The Showcase's HeroCollectionView page is on the real bar, seen on the iPhone simulator and the Android emulator; not run on the Mac or Windows |
| D6 | Loading states for fetched lists | Own view-state views and skeleton rows (OR 800 lines, HM 5 view models with the same catch and label) | `TaskState` keeps the last value while refreshing; a refresh error line; an empty state with icon and action; list skeletons | Done (#1035), as decided: `StateView`'s empty state takes `EmptyIcon`, `EmptyTitle`, `EmptyText` and one button (`EmptyActionText`, `EmptyActionCommand`), stacked as the platform does it, and is the one line it was with a text only. A refresh that fails over a result (`TaskState.HasRefreshError`) draws a line above the content, a warning symbol and "Couldn't refresh" in the secondary colour, with no button, until a load succeeds (`RefreshErrorText`, `ShowRefreshError`); on a page whose list scrolls under the header bar the line takes the list's top inset. No skeleton row presets: the wiki has the `CollectionView` sample, a row template that is its own skeleton over placeholder items. The Showcase's **A list that loads** page forces each state; seen on the iPhone simulator and the Android emulator in light and dark, not run on the Mac or Windows. The error state's retry button now has a role style too. Not done: a header inside the list still goes with the list when a state takes its place |
| D7 | App links | HM 240 lines in 5 files, HD, FM; Spine has three private copies of the wiring | A route table shared by links, push routes and widget links | Done (#1037), as decided (reception and a route table): `SpineLinkScheme` and `SpineLinkHost` write the Info.plist scheme, the `applinks:` entitlement and an Android activity with the intent filters; one link service receives custom-scheme and app links on iOS, Mac, Android and Windows and holds a link from a cold start until the first page; `options.Links.Map` and `OpenWith<TPage, TParameter>` with typed parameters (`/game/{id:int}`) are the table for links, an opened notification's route and a widget link without a handler; `ISpineLinks.OpenAsync` for the app's own code, `ISpineLinkHandler` for a package's own links (the widgets and the Microsoft broker's answer moved onto it). No link is ever logged. Not Spine's: the association files on the web server and the Windows manifest entry ([Links](../wiki/links.md)) |
| D8 | Language handling | "Same as the system", pinning a language, syncing `CultureInfo`, picking the first system language with a document (HD, TV, OR, HO) | On `ISpineStrings` and `options.Strings` | Done for the decided part (#987: `ISpineStrings.Language`, the chosen language or `null` for the system's, stored and applied at start; a Language row in the Showcase and in the settings convention). Not decided: syncing `CultureInfo`, picking the first system language with a document |
| D9 | Small helpers | `HasText` / `Not` converters (HO 18 uses, OR), `IsDesktop` (AD 25 uses, HD), minute clock (AL, HO), typed settings or JSON stores (TV 7 classes, OR 13 stores, FM) | Converters in the global namespace; public platform facts; a ticker; a settings type | Done (#1039), as decided. No converters: [Small helpers](../wiki/small-helpers.md) recommends MAUI 11's XAML expressions (`{= !IsBusy}`, `{= !string.IsNullOrEmpty(Note)}`), with what they need (`x:DataType`, an app on .NET 11, `?.` for a null mid-path) and when a converter is still right. `PlatformValue.IsDesktop` is Mac Catalyst or Windows; the internal Windows-only check of the same name became `IsWindowsDesktop`, and `ForDesktop` (the idiom chain) says in its documentation that a Mac app scaled to match iPad is a tablet to it. `Poll(ClockBoundary.Minute, work)` in `ViewModelBase` runs on each second, minute, hour or local midnight with the lifetime of `Poll`, through a `TimeProvider`. `Setting<T>` is a key, a default and a typed, bindable `Value` over `Preferences` (text, `bool`, numbers, `DateTime`, enums by name, their nullable forms); no generator, no migration, no file store |
| D10 | TV and D-pad | Focus tiles, key routing and focus restore written twice (TV, HO: 140 `#if ANDROID` lines, 17 focus rings) | As `tv-apps.md` proposes | Done (#1045): a general core, as decided. `KeyFocus.IsFocusable` on any view (ring in the accent, `RingColor`, `RingThickness`, `ShowRing`, `Scale`; OK runs `Tap.Command`; the view's own `Focused` / `Unfocused` for another look), first focus (`IsInitial`) and restore per page with nothing to write, `SpinePage.OnKey(KeyPress)` in front of the window's key handling (sheets included, Back not offered), `KeyFocus.IsSection` keeps a section in view. Android only, `KeyFocus.IsSupported`; iOS, Mac and Windows not built. Seen on the Google TV emulator. A tile's glow and pulse, the long press, a glass pill and television rows stay the app's |
| D11 | Sheets | Sheets that do not follow a theme change (FM), `OnDisappearingAsync` not called when a sheet closes on X (OR), closing a whole flow (GL) | Fixes and `CloseAllSheetsAsync` | Done (#1041). Each fault was reproduced first. A sheet's page never got `OnDisappearingAsync` when its sheet closed, by the X or any other way, so its `Poll`, `WhileVisible` and `PageLifetime` went on until the next sheet opened: the sheet's region now tells its showing page when the sheet has gone, on every platform, and a page under it that waits for a result gets the cancelled one. The control behind a sheet: MAUI gives a new `UserAppTheme` to the topmost view controller only, which with a sheet open is the sheet, so the page under it kept the old `UIUserInterfaceStyle` for everything UIKit draws (a segmented control, a switch), also after the sheet closed; Spine now sets the style on every window's root at a theme change (iOS and the Mac). An open sheet on the Mac follows a theme change since #1027, seen again here. `INavigationService.CloseSheetAsync()` closes the sheet from any page of a flow in it and returns when it has gone; it is named for what it closes, since Spine has one sheet with pages in it, not sheets over sheets. An open sheet's content and surface follow a theme change on every platform since #1025 and #1027 |
| D12 | Navigation gaps | Search behind a button (AL 30 lines, OR), opening another tab with a parameter and a way back (OR), a view-side appearing hook (TV 5 pages) | Additive API | Done (#1043). Search behind a button is a placement: `[PageSearch(Placement = SearchPlacement.Button)]` hides the field at rest and adds a magnifier to the header bar after the page's own actions (a glyph of Spine's own, named *Search* for screen readers); pressing it starts the search, the field takes the bar's place (or opens from the button on iPad and the Mac) and the button is back when the search ends. On Windows it is `Automatic`. `SwitchToTabAsync<TPage, TParam>(param)` hands the tab's root page the parameter; every switch made in code remembers the tab it left, and `CanReturnToTab` / `ReturnToTabAsync()` go back to it, once, while the tab switched to is shown. The view's hook is `OnAppearing` and `OnDisappearing` on `SpinePage`, run right before the view model's own. Seen on the iPhone simulator and the Android emulator for the search button; the tab part has unit tests for the remembering only, as the Showcase has no tab host |
| D13 | Service extras | Notifications switch (HO 126 lines), purchases promo row and trial text (GL), signed-in / signed-out root (HO), Azure Functions route shims for the server packages (GL, HM, OR) | In the package each belongs to | Done (#1047), three of the four as decided. Push: `IPushNotificationService.IsOn`, `SetIsOnAsync` and `Changed`; off unregisters and is remembered (`RefreshAsync` answers `TurnedOff`), a failed delete is retried, the permission is read again on return to the foreground. Purchases: `StoreProductInfo.PriceText` and `FreeTrialText`, `StorePeriod.Text`, the paywall's own words. Server: the spike showed that a Functions isolated worker finds `[Function]` methods in a referenced assembly and runs them (local host, .NET 11, `Azure.Functions.Sdk` 1.1.0), so `Plugin.Maui.Spine.Server.AzureFunctions` has the push, sign-in, purchases and AI endpoints as 28 functions on the default routes; unregistered packages answer 404; limits in `server-azure-functions.md` (fixed routes, all four server packages referenced, no realtime relay). Not run in Azure. The signed-in / signed-out root is not built |

### E. One way to use the API

| # | Step | Evidence | Change in Spine | Status |
|---|---|---|---|---|
| E1 | Style options cascade whole | `SpineStyleOptions.Resolve` merges colours only: a per-row `StyleOptions` drops the app-wide sizes and flags, so the example in `rows.md` brings badges back | Every property merges instance, then resource, then code | Done (#1049): `Resolve` takes every public property the instance leaves at the type's default from the app-wide resource, for all eight option types at once (one base class). A value equal to the default counts as not set, so an instance cannot put a property back to the default the resource changed; written down in `theming.md`. Eleven unit tests for numbers, nullable numbers, switches, fonts, enums, structs, arrays and colours |
| E2 | The conventions written down | A label is `Title`, `Text` or `Header`; an icon is `Svg`, `Icon`, `IconSvg`, `Glyph` or `SystemImage`; loading is `IsLoading` or `IsActive`; four ways to give a dark colour; options types end in `Options`, `Config` or `Style` | A "Control conventions" wiki page and a CLAUDE.md section; new API follows it | Done (#953) |
| E3 | Renames with obsolete aliases | `SafeAreaEdges` clashes with MAUI's type (written fully qualified in every app); `PageActionPlacement.Primary` means leading; `SafeArea.PageMargin` (bool) and `HeaderBarConstants.PageMargin` (double); `AnimatedLabel` `Enable*`, `*Ms`, `*Dp`; `Skeleton.IsActive`; `AvatarPresenter.Avatar`; `Svg` on `[PageAction]`, `PageAction`, `MenuAction`, `Segment` and `TopTab`, and `IconSvg` on `DataGridSwipeAction`, where the convention says `Icon` | Old names stay one release with `[Obsolete]` | Done for the two decided renames (#983: the type `SafeAreaEdges` is `PageEdges`, the old name compiles for one release; #957: `Icon` for `Svg`). The row's other renames are not decided |
| E4 | Registration | Three shapes: inside `UseSpine`, an order-independent `UseSpineX`, and `UseSpinePurchases`, which must come after and throws on a second call; `UseSpineScanner()` before `UseSpine()` leaves the scan sheet unregistered; six calls without `Spine`; extension classes in `.Extensions` sub-namespaces; client and server options with the same name | `UseSpineX(o => …)` for every package, idempotent and order-independent; forwards for the old names | Done (#1051): every `UseSpine…` call works before or after `UseSpine()` (scanner, purchases and settings did not; packages with pages share `AddSpinePages`); `UseSpine()` twice is ignored with a console line, because the first call has read its options; a second `UseSpinePurchases` still throws and says why. Six calls renamed `UseSpine…` with obsolete forwards (`UseHeroCollectionView`, which does nothing, is only marked obsolete). `UseSpine`, `UseSpineWidgets` and `UseSpinePushNotifications` moved out of the `.Extensions` namespaces and are in the consuming project's global usings (`global using static` from the packages' build props, `SpineGlobalUsings=false` to turn off); a using of an old namespace still compiles. Server options are `SpineAIServerOptions` and `SpinePushNotificationsServerOptions`, the old names obsolete derived types |
| E5 | Command and event | `SegmentedControl` and `TopTabs` have an event only, `Calendar` neither | A command for every selection | Done (#949: commands run on the user's pick only unless `SelectionCommandTrigger` is `AnyChange`; the events carry `IsUserInitiated`; `Calendar.DayTapped` and `DayTappedCommand` for every tap on a day) |
| E6 | Dead and leaked API | Four public `PlatformClass1` in AnimatedLabel, `Android.UseSafeArea` (never read), unused `HeaderBarConstants` members, host types that are public but unusable, `MauiBottomSheetPoc` as the Showcase's root namespace, an empty `src/Plugin.Maui.Spine.Push` folder | Remove or make internal | Done (#951: the host types and `SpineTabPage` are internal) |
| E7 | Platform support is visible | `Glass`, `Transition.Tag`, `Semantic.Merge`, `Reorder` on layouts and `ButtonExtensions.Compact` do nothing on some platforms without saying so | `IsSupported`, and a `[Spine]` console line when an attached property cannot act | Done (#1053): `Glass.IsSupported`, `Transition.IsSupported`, `Semantic.IsSupported` and `Reorder.IsSupportedOnLayouts`; the first time one of the four is set where it cannot act, one `[Spine]` console line says what it needs (`Unsupported.Say`, once per feature for the app, three unit tests). The wiki pages say what happens per platform. `ButtonExtensions.Compact` turned out to act on every platform (MAUI's own padding and minimum size, plus the Material button's insets on Android) and got a sentence saying so, no `IsSupported`. `Semantic.Merge` on Windows is half there: the joined description and the hidden children, no traits, untried with Narrator |
| E8 | Reduce Motion | Three implementations; Calendar's month slide and Chat's jump scroll ignore the setting | One implementation, honoured everywhere | Done (#943: Calendar, Chat and Scanner; #976: `AnimatedLabel` uses `ReducedMotion` from `Plugin.Maui.Spine.Core`, its own copy is gone) |
| E9 | Theme tracking | Charts and `CodeField` subscribe to theme changes by hand and miss accent changes | `SpineTheme.Track` | Done (#945) |

### F. Packages

| # | Step | Evidence | Change in Spine | Status |
|---|---|---|---|---|
| F1 | Scanner without the main package | Only the scan sheet, one overlay line and the registration use the main package (about 430 of 2,725 lines); 5 apps repeat the same scan call at 7 sites | `Scanner.Core` (view, handlers, readers; Barcodes and Common only) and `Scanner` (the sheet), as Biometrics is split; an `IBarcodeScanner` service | Done (#970: `Scanner.Core` holds the view, the handlers and the readers; `Scanner` the sheet and `IBarcodeScanner`) |
| F2 | A toolkit under the main package | Calendar, Charts, Markdown, Shimmer and MeshBackground need only theme, style options, Reduce Motion and platform values, and get navigation and WinUIEx with them; several READMEs say "an app without Spine" for packages that reference the main package | A package under it with type forwards from the main package | Done (#967: `Plugin.Maui.Spine.Core`; Calendar, Charts, Markdown, Shimmer and MeshBackground reference it instead of the main package) |
| F3 | BackgroundTasks and Widgets without the main package | They use `SpineOptions.Assemblies` and one `SetRootAsync` call | An assemblies contract in Common | Proposal |
| F4 | Sign-in without the main package | Authentication already compiles the half that needs no main package separately; the three provider packages use no symbol of the main package | `Authentication.Core` | Proposal |
| F5 | Common is a grab bag | 57 % widget tree, with a Roslyn generator and a file glob that reach every consumer, servers included | Widget tree and generator to `Widgets.Core`, with type forwards | Done (#1055), without a new package (decided): the generator and the file glob apply only in a project that has a layout file, in its folder or among its own `AdditionalFiles` (16 lines in `Plugin.Maui.Spine.Common.targets`). Measured first on an ASP.NET project of 80 files that references the packed package: 1.27 to 1.42 s as it was, 1.30 to 1.37 s with `SpineLayouts=false`, 1.36 to 1.48 s with the condition, no warning and no generated file in any of them, and under a millisecond in the generator. So this is tidiness, not speed: a server's compiler is no longer handed an analyzer and files it has no use for. The widget tree stays in Common |
| F6 | Avatar without Voice | `Controls.Avatar` references Voice; HD strips the microphone entitlement by hand to show a drawn avatar | The voice driver in a package of its own (reverses #630) | Done (#972: `VoiceAvatarDriver` in `Plugin.Maui.Spine.Controls.Avatar.Voice`; an app that uses the driver adds that reference) |
| F7 | Controls that live in the main package | `CodeField`, `ColorPicker` / `ColorWell`, `WheelTimePicker` and `Reorder` use no internal of the main package | Move to `Controls.*` packages | Proposal |
| F8 | What does not belong | `Server.Messaging` has no tie to any other package; the light-grid reader has no user among the nine apps; `docs/plans/glucose-app*.md` describe an app; twelve packages have no consumer among the nine apps | Move out, or mark experimental | Done (#974: `Server.Messaging`, its two transports, `Server.AI.Assets` on top of it and the light-grid reader are marked in the text and with `[Experimental]`, `SPINEMESSAGING001` and `SPINELIGHTGRID001`; nothing moves out or leaves the release. #979: AI, Chat and Voice (`.AI`, `.AI.Functions`, `.Server.AI`, `.Controls.Chat`, `.Voice`, `.Controls.Avatar.Voice`) say Experimental in their READMEs, package descriptions and `packages.md`. No `[Experimental]` on those six: the owner decided the text is enough) |
| F9 | Release weight | 62 releases of all 45 packages in five weeks; the 26 MB `Symbols.Tool` left one release half-published; CI runs 6 of 20 test projects and the release workflow 1 | Tools on their own train; run every test project | Done (#1057), tests only (decided): `ci/test-all.sh` finds every test project under `tests/` (22; the live voice tests excepted), runs each and prints one line per project; the release workflow runs it before it packs and publishes, and `ci.yml` (off) runs the same. 2,065 tests pass, 48 skipped (storage and Service Bus emulators not running). Six tests that failed on a busy machine were made robust and none is skipped in a release; one of them was a real fault in the image cache. Tools stay on the same train. Windows was not run: see the changelog for what was checked instead (CRLF checkout, UTC, `en-US`) and what was not |
| F10 | Asked for by apps, not for the main package | Location (AL), self-update feed (TV, AD), secret store and synced preferences (AD, HD), log and crash capture (HD) | Packages of their own if at all | Parked |

### G. Documentation

| # | Step | Evidence | Change | Status |
|---|---|---|---|---|
| G1 | The certain fixes | Snippets with `Padding="16"` in README and getting-started, stale counts and tool versions, wrong prefixes and command names, a doc that teaches the old bottom-bar recipe, nine pages not linked from the README | Fix against the code | Done (#925: the wiki pages a to l, then m to z and the package READMEs). Examples use `MyApp` and `com.example.myapp`, and evidence says "one of the apps": done (#995) |
| G2 | One page shape | Two shapes coexist; section names drift (Setup / Registration, Limits in five wordings, See also / Related) | One template: Platforms, Setup, task sections, Reference, Limits, Sample, See also | Done (#1066). The template is `docs/wiki/page-template.md`, with Background added between the tasks and Reference for "how it works"; `ci/wiki-check.py` checks links, anchors, the section order and lost text, and runs in `ci/test-all.sh`; all 68 feature pages follow it, 13 pages keep a shape of their own (`ci/wiki-pages.json`). Platforms sections say what the pages and the packages' target frameworks say; where nothing shows a feature was run on Windows the page says it is built for it, which is not the same as verified |
| G3 | Getting started that works as written | No xmlns step, a csproj step that is wrong | Rewritten on top of A2 to A5, when most steps disappear | Done (#934 rewrote the setup steps and #920 took the project-file step away; since #1000 the page starts with `dotnet new spine-app` and keeps the manual steps below) |
| G4 | Package tables from the project files | `packages.md` and README disagree with the csproj files in 22 places | Generate the table and the graph in CI | Done (#1059): `ci/package-tables.py` writes the package tables, the list of what each package references and the frameworks table of `packages.md` and the README from the project files, between markers, and `--check` fails when one is out of date (the release workflow before its build, and `ci/test-all.sh`). The hand-written texts are in `ci/packages.json`, moved there unchanged. It corrected 26 places, listed in the changelog |
| G5 | Missing pages | `MasonryLayout`, `WrapLayout`, the `HeaderBarTitle` key, control conventions; `tv-apps.md` linked from nowhere | Add | Done (#953: Layouts page and control conventions; the `HeaderBarTitle` section and the TV link came with #925) |
| G6 | "What you can delete" | Apps keep workarounds two months after Spine replaced them (AL 4 shims, HD 3, GL 6) | A section per release in the release notes; prune `macos-options.md` as recipes become defaults | Done (#953: `docs/wiki/upgrading.md`; nothing to prune in `macos-options.md` yet) |

### H. The Showcase

| # | Step | Evidence | Change | Status |
|---|---|---|---|---|
| H1 | The default bottom-bar path | `RegionDefaults.SafeAreaEdges` / `ScrollInset` app-wide, from before #657; four pages compensate | Remove the override and the compensations | Done (#936) |
| H2 | Mechanical fixes | About 45: literal 20s, an undefined `SecondaryText` resource, `UseHighlights()`, two `async void`, loads started in a constructor, `Task.Delay` in a sheet's `OnAppearingAsync` | Fix | Done (#936, in two parts). Left on purpose: the sample scaffold's own tap recognizer and `async void` click handler, the card paddings of 20 that are not page margins, the notes under a section with `Margin="16,0"` (B6), `TextColor="Gray"` on 24 labels (a colour change, C5) |
| H3 | The Settings page follows the convention | `FlexLayout` swatches, literals, two sections | As `settings-pages.md` | Done (#955) |
| H4 | Pages an app can copy | 71 of 89 pages sit inside the sample-only `SampleLayout`; no tab host and no custom transition sample | A few reference pages written as an app would (list, form, detail, settings, tabs) | Done (#998): `templates/spine-app` holds a list, a detail page, a form in a sheet and a settings page, compiled into the Showcase under "Reference app"; `FadeTransitions` behind a switch; tabs as a variant of the same files (`#if (Tabs)`), shown in `docs/wiki/reference-app.md` and built by A9's template, since a tab page puts the whole Showcase in the tab host. Mac not looked at |
| H5 | The start page | Hand-built header buttons | After D5 | Settled by D5 (#1033): the start page keeps its hand-built header, as the demonstration of a button that rides the header's edge; the HeroCollectionView sample page is the one on the real header bar |
| H6 | Template leftovers | `Styles.xaml` from the MAUI template, unused fonts, root namespace | After C5 and A9 | Done (#1061): the Showcase's `Styles.xaml` lost the styles for six controls no page has and the commented-out template styles (434 lines to 290), `Colors.xaml` lost 22 keys nothing reads, and the `ThumbColor` setters are `{OnPlatform Android=…, WinUI=…}` instead of code that strips them at start-up. Five pages, light and dark, on iOS and Android are pixel for pixel the same apart from what moves. Left: the sixteen implicit styles the pages use (taking them out changes the look: for the design review), the fonts (all three are used) and the root namespace (not a mechanical rename: 350 source files, 77 docs pages and the Android component names; the changelog has the list) |

## Decisions

- **String keys in the existing `Title`, no `TitleKey`.** A title that is a key in the string store is looked up, any
  other text is shown as written. Shortcuts already work this way, and no attribute gets a second property.
- **Build conveniences live in the main package's targets, each with an opt-out property** (`SpinePageNesting`,
  `SpineEmbedStrings`). An explicit entry in the app's project file still wins.
- **Nesting only when the page file exists.** MAUI names a XAML resource after the file it depends on, so a view
  without a code-behind file of the same name keeps its explicit entry.
- **No default that changes how an existing app looks is released without being seen on a device.** C1 to C3 are
  decided (below), and so is C4, whose default was looked at on iOS and Android before it was merged; C5 changes no
  look.
- **The apps were read, not changed.** Each clean-up follows the Spine release that makes it possible.
- **XAML namespaces are declared per package, in its build props** (`SpineXmlns` items), and written into one
  generated file in the app. The app's own namespaces stay in its `GlobalXmlns.cs`.
- **Dialogs go through `INavigationService`** (`ShowAlertAsync`, `ShowConfirmAsync`, `ShowPromptAsync`), next to
  `ShowActionSheetAsync`, so the presenter is always the top-most page or sheet.
- **A page of the Showcase is not converted to a property that does not work yet.** The Icon set page kept its grid
  as it was until the Showcase had `GridPageMargin` for #937 (B7); it takes the page margin since the rest of H2.
- **An icon given as an SVG file name is `Icon`** on new API (decided 2026-12-09), as on `SpineRow`, `AnimatedLabel`
  and `[NavigableRegion]`. `Svg` on `[PageAction]`, `Segment` and `TopTab`, and `IconSvg` on `DataGridSwipeAction`,
  are the exceptions; renaming them belongs to E3.

Decided by the owner on 2026-12-09, one question at a time:

- **C3: a row's icon is a grey glyph without a badge by default.** A row that names a colour shows the coloured badge
  as before, so the choice stays per row. The colours that rows carry today come out.
- **C2: three platform defaults change.** The Mac uses the unified title bar; the Android title sits at the leading
  edge; a Windows window can be maximized and remembers its place and size. The old behaviour of each stays one
  option away. **The Windows title bar stays Spine's `TitleBar` control:** it was first asked with a wrong picture of
  today (Windows already has one row) and, asked again, the owner kept it. The four apps that move the header bar
  into the caption row keep doing so with three options.
- **C1: the default title is the platform's own typography.** The uppercase brand title that eight apps share is an
  app style (`HeaderBarTitle`), not a Spine preset.
- **F1, F2: both splits are made now,** not after the release has trains: `Scanner.Core` under `Scanner`, and a
  package under the main package with type forwards. It is named `Plugin.Maui.Spine.Core` (the owner's choice,
  #979; it was merged as `.Base` in #967 and renamed before any release).
- **F6: the voice driver gets a package of its own;** `Controls.Avatar` only draws (reverses #630).
- **F8: nothing moves out of the repository.** `Server.Messaging` (with its two transports) and the light-grid reader
  are marked experimental and leave the ordinary release once it has trains. `Server.AI.Assets` is marked the same way.
  AI, Chat and Voice are marked experimental in their READMEs and package descriptions only: the owner decided on
  2026-12-09 that the text is enough and that they get no `[Experimental]` attribute, which would stop every app
  that uses them from building until it adds a `NoWarn` (#979).
- **E3: Spine's `SafeAreaEdges` type becomes `PageEdges`.** The properties that take it keep their names.
- **A6, A9, A10: all three ship from Spine:** a version package, `dotnet new spine-app` / `spine-page`, and release
  tooling. No sync script.
- **C6, C7, D3: tokens, a type scale, shared metrics and button styles by role.** They live in `Plugin.Maui.Spine.Core`, the package of F2
  (the package was not asked about; it follows from F2). D4 (card, chip, badge, notice) is not built now.
- **H4: reference pages in the Showcase** (list, form, detail, settings, tabs, a custom transition), written as an
  app would write them. The catalogue pages keep `SampleLayout`. The reference pages are the template's skeleton.
- **B7 (#937): MAUI is asked.** The report is drafted here and read by the owner before anything is posted. Until
  there is an answer the limitation stays in the wiki, and the Showcase grids that do not reorder get a margin per
  cell. Spine does not replace MAUI's grid layout.
- **A3: the app's own XAML namespaces are derived from the folders that hold XAML files** (`RootNamespace` and the
  folder). More are added with a project item and a property turns it off.
- **G1: examples in the wiki and the READMEs use `MyApp`.** `docs/plans` and `issues/` are history and keep the
  names.
- **E5: a selection command runs on a tap only, by default.** A property on the control makes it run on every
  change, and the event (raised on every change) says whether a tap caused it. **The calendar gets `DayTapped` and
  `DayTappedCommand`,** run for every tap on a day, selected or not.
- **C2, the Mac's title bar buttons (asked 2026-12-09):** transient glass shows under the pointer, not only on the
  click, and a pressed button grows relative to its own size. The owner confirmed 12 % on the Mac. Making `Transient` the Mac's
  default for pages and keeping glass at rest on sheets are the implementer's calls (#965).
- **D2: the colour discs of HD are the standard way to pick a colour** (said by the owner on seeing the Showcase's
  accent row): a row with the colour well, then discs that start where the rows' titles do, with a neutral ring
  round the one in use. Spine gets a control for it and the settings convention uses it.
- **E6: `NavigationRegion`, `SpineHostPage` and `SpineTabbedHostPage` become internal now,** without an obsolete
  step.
- **H3, D8: the string store remembers the chosen language,** as the theme service remembers the theme; "follow
  the system" clears it. The Showcase and the settings convention get a Language row.
- **A8: both halves are automatic** (2026-12-09). The generated module initializer installs the remote-notification
  delegate methods, and the APNs environment follows what the app is signed with, at build time and in what the
  app reports. `SpinePushNotificationsEnvironment` still wins when an app sets it. Built in #1006: the SDK's
  `_DistributionType` says `Any` for a profile it found by itself, so the build reads `aps-environment` from the
  profile the SDK names instead.
- **A11: `DarkColor` on the splash item** (2026-12-09), the same mark in both modes, no dark image variant. When
  it was built (#1009) MAUI 11 turned out to read that metadata itself, so Spine's build got nothing: a first
  attempt that generated a launch storyboard with a named colour was thrown away once the missing mark it was
  meant to cure proved to be the simulator's cached launch image. An app on .NET 10 keeps one colour.
- **B6: only the alignment** (2026-12-09): a ready way for loose text to take the section's text inset, and the
  inset as a public value; no note or error line on the section and no colour, which stay with the parked D4.
  Built in #1011 as an attached property on `SpineSection` named after what it gives, as `SafeArea.PageMargin`
  is: `SpineSection.TextInset="True"`. A named label style was not made, since it would compete with the app's
  own label styles for the one `Style` a label has.
- **B3: Spine keeps 24 points after the last row** (2026-12-09), on every page that scrolls under the bottom bar,
  so no page carries a bottom padding or spacer and all end the same distance above the bar. Built in #1013 as
  scrollable space on the scroll view (`SafeArea.BottomSpace`, set by Spine to `HeaderBarConstants.PageBottomSpace`
  unless the view has its own), not as drawn padding. The scroll-under default now also covers a page or defaults
  that remove only the bottom edge; any other set of edges still keeps what it says. No second inset value was
  added: `ViewModelBase.SafeAreaInsets.Bottom` is the bar's inset and is documented for floating buttons.
- **B4: the whole package** (2026-12-09): a sheet shows its own surface unless the page sets a background, the
  app's usual detents once, a detent that fits the content, and no new padding constant. Built in #1015. The new
  detent is `SheetDetent.FitContent` (`"FitContent"`), beside `Compact`, `Medium`, `Expanded` and `FullScreen`. What
  the step was to stop, an app's implicit `Page` style painting sheets, no longer happens: a red implicit `Page`
  style in the Showcase left its sheets on their own surface, so nothing has to tell a style's background from the
  page's own; a `BackgroundColor` on the sheet page is the page's, whatever set it. Windows opens a `FitContent`
  sheet at `Medium`: the popup's resizing could not be built or run here. Grabber and corner radius were left out.
  **Corrected the same day (#1021):** sheets have no background of their own. The app-wide surface colour
  (`SheetDefaults.BackgroundColor` / `DarkBackgroundColor`) was withdrawn before any release and the wiki advises
  against a `BackgroundColor` on a sheet page; a sheet keeps the platform's surface.

- **C4: a rolling detail is the default** (2026-12-09). The proposal was a style option an app turns on; the owner
  asked whether anything spoke against having it on, and chose on. Built in #1017 with three levels: the row's own
  `DetailMarquee` (`bool?`, `null` when the row says nothing), `DetailMarquee` in `SpineRowStyleOptions` (on by
  default, one line turns it off for an app), and Reduce Motion, which cuts every detail whatever the two say. The
  switch row is `SpineRow.IsToggled`, MAUI's name from `Switch` as the conventions ask, two-way and `null` for a
  row that is no switch row; it got no event or command of its own, since the binding carries the change and the
  conventions have a changed event only for selections. An entry row's `IsSpellCheckEnabled` and
  `IsTextPredictionEnabled` keep their names and are off for an email or URL keyboard and a password until the app
  sets them. Windows, where every rolling detail is a Skia canvas, was not measured.
- **C5: the platform's default** (2026-12-09). The proposal was a small default dictionary (page background,
  label ink, controls on the accent). The owner chose the opposite: Spine adds no implicit styles, and a control
  with nothing set looks as the platform draws it. Done in #1023 as a check and documentation: a `spine-app`
  template app with a page of plain controls was run on the iPhone simulator and the Pixel emulator, light and
  dark, and nothing in Spine or the template restyles them. One thing came out of the run that the decision did
  not weigh: on Android a `Label`, `Picker` or `DatePicker` with no `TextColor` keeps the ink of the theme the
  app started in when the theme changes while the app is open. That is MAUI's (a MAUI app without Spine and
  without styles does it too, and keeps its window background as well), but Spine repaints the window, so the
  text ended up dark on dark. Settled in #1025 (2026-12-10): after a theme change on Android, Spine gives every
  plain control whose colour the app has not set what a new control reads from the theme now, on the pages in the
  window and in an open sheet (`PlainControlTheme`), so "plain black and white ink can go" holds on Android too.
  Recreating the activity was tried and rejected: it starts a Spine app's navigation over. The same issue made an
  open sheet follow a theme change on Android (its surface is painted again and its region is a child of the host
  page), which is part of D11. The MAUI side is a draft report, `issues/1025-maui-android-theme-report-draft.md`.
- **C9: one ready style in a few standard sizes** (2026-12-09). Built in #1019 as three keyed `ImageButton`
  styles named like the role styles: `IconButton` (the header bar's button), `CompactIconButton` (its compact
  button) and `RowIconButton` (the platform's touch target, 44 points on iOS and 48 dp on Android, with a 22-point
  glyph; 28 and 18 with the Mac idiom, 32 and 20 on Windows). It was first built at 40, the size two apps had
  drawn for themselves, and corrected in #1021: Spine's default follows the platform, not the apps. In #1025 the buttons reach into a row's vertical padding, so a row with them is as tall as without (54 points on iOS, 60 before). A fill on any
  of the three takes the header bar's shape on every platform (#1021). The styles are in the main package, the one place with both the SVG attached properties and the theme
  service; `Plugin.Maui.Spine.Core` does not reference SVG. The header bar's metrics were public already, so
  nothing was added there and the styles read them. The glyph's colour is the `PrimaryText` resource read
  dynamically; an app's own colour goes on the button, since a style in `App.xaml` cannot be based on these.
- **F9: tests only** (2026-12-09). Every test project runs in the release workflow and, since the CI workflow
  stays off, by hand before a merge: one script, `ci/test-all.sh`, for both (#1057). The tools stay in the same
  release as the libraries; their own train was the other half of the proposal and was not taken.

## Open questions

None on 2026-12-09: the seventeen that stood here are under "Decisions".

## Verification backlog

Seen on the iPhone 17 Pro simulator (iOS 26.4, dark mode), in one Showcase build with #918, #920, #925, #929, #930,
#934 and #936 merged together:

- A3, A4: the app builds and runs without the Spine lines in `GlobalXmlns.cs` and without `AddAssembly`; the start
  page lists every page.
- D1: a prompt with a prefilled text and a destructive confirmation, from the Action sheets and alerts page.
- B2: the Settings page built on `SpineForm` (grouped background, sections, margins).
- B1 (in its own build): the options sheet's content, padded with `{PagePadding Top=4, Bottom=20}`, starts on the
  line of its close button.
- H1: Hero and Header bar scroll their last row clear of the home indicator without explicit edges and inset; Top
  tabs' rows line up with the header bar's buttons.

Still to verify:

- Everything above on Android, Mac Catalyst and Windows, and in light mode. Typing into the prompt (the simulator
  tool could not type).
- A1 and A2 are built for iOS and Android and covered by unit tests where the logic is plain .NET; A1's localized
  titles have not been seen changing language on a device.
- A3 with the XamlC and runtime inflators (the Showcase uses the source generator), and from a NuGet package instead
  of a project reference.
- Whether a `Compile Update` / `MauiXaml Update` glob from a package reaches an app that restores from NuGet (the
  Showcase uses project references, which import the same targets by hand).
- #937 on iOS 18, Mac Catalyst and Android.
- E5 (#949): the commands run from a page; no Showcase page binds them yet.
- E9 (#945): a theme switch with a code field or a chart on a page further down the stack.
- E8 (#943) with Reduce Motion on: the calendar's arrows and the chat's jump button. A7 (#941) from a NuGet package.
- B1, B5 (#939) on a device where the page margin is 20 (Pro Max, iPad).
- E6 (#951) built for Windows: one constant went from the Windows branch of `HeaderBarConstants`.
- C3 (#959): seen on the iOS simulator (the Rows page in dark, the Settings page in dark and light). Left: Android,
  where the glyph went from 24 to 32, the Mac (25), Windows, the purchases section and paywall without their
  colours, and `IconBadgeColor`.
- E5 (#949): the three controls were followed on the simulator with temporary logging; there are no unit tests,
  because no test project references MAUI. Left: the keyboard and D-pad paths on a device.
- E3 (#957): Windows and the Mac were not built. GL builds with warnings as errors on CI and has four `Svg =` in
  three files to change when it upgrades.
- C2 (#965): the press seen on the Mac from window captures. Left: the glass under a real pointer after the still
  glass was built, a prominent action and a sheet's button, light mode, an iPad with a pointer, iOS.
- D2 (#963): seen on the iOS simulator in dark and light. Left: Android, Windows, the Mac idiom's sizes, VoiceOver.
- C1, C2 (#961): seen with the Showcase's own title style switched off, on the iOS simulator, a Pixel emulator and the
  Mac. Left: Windows (not built here), a tab host, a large title beside the new default, TV.
- H3 (#955): seen on the iOS simulator in English and in Swedish, with the system's colour picker. Left: the name row
  over the swatches on Android and Windows, the Mac, light mode, VoiceOver on the swatches, a language change while
  the app runs.

Across the whole plan, as it stood on 2026-12-09 after the last decided step:

- **Windows was never built**, for any step: the plan was built on a Mac. The packages' Windows targets are compiled
  only by the release workflow's Windows runner, so the first release after these steps is the first build of every
  Windows line they touched (E6's constant, E3's rename, C1 and C2's Windows defaults among them) and the first
  pack of `Plugin.Maui.Spine.Templates` there. The `spine-app` template's Windows files have not been built
  anywhere. Nothing was run on Windows.
- **Android**: as far as the items above record, run on an emulator for C1 and C2 only. A9's template app was built
  for `net10.0-android` and not run; H4's reference app was not seen on Android.
- **The Mac**: as far as the items above record, looked at for C1, C2 and the hover glass (#965). H4's reference app
  was not looked at there (the screen could not be read when it was built); A9's template app was built for
  `net10.0-maccatalyst` and not run.
- **A9** (#1000): the tabs app was built and run on .NET 11 for iOS only; `net11.0-android` and
  `net11.0-maccatalyst` were not built; the new-project dialogs of Visual Studio and Rider were not tried.
- **A11** (#1009): the launch screen was seen in light and dark on the iPhone 17 Pro simulator (iOS 26.4) and the
  Android emulator (Android 17), in the Showcase. Not seen on a phone, where the cached launch image of an app that
  is already installed may hide the change; not looked at on Windows; the two apps with a storyboard of their own
  have not switched.
- **B4** (#1015): seen on the iPhone 17 Pro simulator and the Pixel 10 Pro emulator (what and the numbers are in
  `issues/1015-sheet-content.md`). Owed: the Mac (built, not run: whether the card follows the preferred content
  size), Windows (not built; `FitContent` is `Medium` there), iOS 15, a `FitContent` sheet
  with a footer, with the keyboard up and beside a second detent, and the two apps' `SheetPage` style deleted on a Mac.
- **B3** (#1013): measured on the iPhone 17 Pro simulator and the Pixel 10 Pro emulator on pushed pages (a
  `ScrollView`, a list and a grid; the numbers are in `issues/1013-space-after-last-row.md`). Owed: a tab page (the
  Showcase has none), the Mac (built, not run) and Windows (not built); the apps still carry their spacers, which
  now add to Spine's 24 until they are deleted.
- **B6** (#1011): seen on the iPhone 17 Pro simulator only, where the inset is the 16 the notes had. The Mac's 12 and
  Windows' 1 were built (Mac Catalyst) or not built (Windows) and not looked at; Android was built and not looked at.
- **A10** (#1002): nothing was uploaded. Checked: the script's syntax and dry runs against a placeholder app. Owed:
  one app switched, then a real TestFlight upload and a real Google Play upload through the reusable workflow,
  which also shows whether the runner gives `job.workflow_sha`.
- **From NuGet packages**: A9's template app restores packed packages, has three-file pages with no project
  entry and no `GlobalXmlns.cs`, and shows the version from `Plugin.Maui.Spine.Versioning`. It built for iOS,
  Android and Mac Catalyst and ran on iOS, which answers the two questions above about A2's globs and A3's
  namespaces from a package, in Debug with MAUI's default XAML inflator (the template sets none; a Release
  build was not made). A7's `Resources\Svg` from a package is
  still open: the template has no SVG of its own.

All seventeen branches merged together build the Showcase for iOS with no errors and start on the simulator
(2026-12-09, local branch `integration/out-of-the-box`); every pair of them merges without a conflict.

## What the apps can delete afterwards

| After | Delete in the apps |
|---|---|
| A1 | Title guards and re-sets (`MainThread.BeginInvokeOnMainThread(() => Title = …)`, `PropertyChanged` handlers), empty `Title = ""` in attributes |
| A2 | The per-page `MauiXaml` / `Compile` items, `Compile Remove="**\*.ViewModel.cs"`, the strings `EmbeddedResource` item |
| A3 | `GlobalXmlns.cs` (a namespace no folder with XAML gives becomes a `SpineAppXmlns` item) |
| A4, A5 | `AddAssembly(typeof(MauiProgram).Assembly)`, `AppTitle` |
| A7 | `<EmbeddedResource Include="Resources\Svg\*.svg" />` |
| B2, C3 | The four-attribute page wrapper and `DefaultSpineRowStyleOptions` in `Styles.xaml` |
| D1 | `AlertAsync` / `ConfirmAsync` helpers and the `Windows[0].Page` lookups |
| D2, A6 | `AboutPage.*`, the version and build-date code, `Version.props` |
| A8 | `SpinePushNotifications.Install()` in `Program.cs`; `SpinePushNotificationsEnvironment` in the project file and in build scripts |
| A9 | Nothing in an existing app; a new app starts without the MAUI template's `Styles.xaml`, `Colors.xaml` and fonts |
| A11 | The app's own launch storyboard with its colour set and image set, `UILaunchStoryboardName`, the `values-night` splash colour (OR, GL; on .NET 11) |
| B6 | `Margin="16,0"` on notes, intros and warning labels between sections (`SpineSection.TextInset="True"` in its place) |
| B3 | Bottom paddings, margins and spacer views under a scrolling page's last row, the view-model properties that feed them, and `SafeAreaEdges` / `ScrollInset` set only to get a list under the bar |
| B4 | The `SheetPage` style, `BackgroundPageOverlay.Dimmed` on sheets, repeated detent lists, percentage detents tuned for short sheets, top paddings and scrolling sheets' bottom paddings |
| A10 | `ci/release.sh` and the two jobs of `release.yml`, once one app has released through the shared ones |

As each step merges, its row moves to `docs/wiki/upgrading.md` (#953), under "Next release".

Already possible today, and still carried by apps: `StateView` / `TaskState` instead of own loading views,
`IThemeService`, `SpineEntryRow`, `Haptics`, `ShowActionsAsync`, `Tap.Command`, `CodeField`.
