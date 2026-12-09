# Issue #967 — A base package under the core for the controls that need only theme, style options and Reduce Motion

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/967
**Branch:** issue/967-base-package
**Status:** Completed
**Renamed:** the package is `Plugin.Maui.Spine.Core` since #979 (`issues/979-core-package.md`), before any release. The text below keeps the name it was written with.

Step F2 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`), decided "split now".

## Plan

Calendar, Charts, Markdown, Shimmer and MeshBackground reference the whole core for a handful of types. Move those
types into a new package under the core, `Plugin.Maui.Spine.Base`, with namespaces unchanged; the core references it
and forwards the types; the five packages reference it instead of the core.

- Find what the five really use by switching the reference and reading the compiler's errors, not by grep alone.
- Move with `git mv` and change as little as possible inside a moved file, so open branches still merge.
- Where a moved type reaches into the core, split at the seam: a hook in the base, the implementation in the core.
- Prove the forwards against assemblies that were compiled against the old core.

## Changes

- **New project `src/Plugin.Maui.Spine.Base`** (`Plugin.Maui.Spine.Base`, the MAUI frameworks, `UseMaui`). References
  `Plugin.Maui.Spine.Common` (the tracker follows `SpineStrings`) and `Microsoft.Maui.Controls`, nothing else.
- **Moved from the core, namespaces unchanged:**

  | File | Types | Was in |
  |---|---|---|
  | `Core/SpineTheme.cs` | `SpineTheme` | `Plugin.Maui.Spine/Core` |
  | `Core/SpineAccent.cs` | `SpineAccent` | `Plugin.Maui.Spine/Core` |
  | `Core/SpineStyleOptions.cs` | `SpineStyleOptions<TSelf>` | `Plugin.Maui.Spine/Core` |
  | `Core/ReducedMotion.cs` | `ReducedMotion` | `Plugin.Maui.Spine/Core` |
  | `Core/PlatformValue.cs` | `PlatformValue`, `OsPlatformBuilder<T>`, `IdiomPlatformBuilder<T>` | `Plugin.Maui.Spine/Core` |
  | `Core/NativeViews.Apple.cs` | `NativeViews` (internal) | `Plugin.Maui.Spine/Core` |
  | `Services/ThemeTracker.cs` | `ThemeTracker` (internal) | `Plugin.Maui.Spine/Services` |

- **The core** references the base and forwards the seven public types in `Core/TypeForwards.cs`, and on iOS and
  Mac Catalyst the internal `NativeViews` too (see Decisions). Its `InternalsVisibleTo` for Charts and DataGrid
  moved to the base with `NativeViews`.
- **Calendar, Charts, Markdown, Shimmer and MeshBackground** reference `Plugin.Maui.Spine.Base` instead of
  `Plugin.Maui.Spine`. No source change beyond one doc comment in `CalendarStyleOptions` (a `cref` to
  `IThemeService`, which stays in the core, became `<c>`).
- **Wiring:** `Spine.slnx` and `Spine.Packages.slnf`. The CI and release workflows restore, build, pack and push
  `Spine.Packages.slnf` and every `.nupkg` it produces, so nothing in `.github/` names a package and nothing there
  changed. The package takes the default icon (`spine.png`) and the shared metadata from `src/Directory.Build.props`.
- **XAML namespace:** the core's `build/Plugin.Maui.Spine.targets` declares the base assembly beside the core for
  `Plugin.Maui.Spine.Core` (`SpineXmlns`), so `SpineAccent`, `PlatformValue` and the rest stay reachable in XAML
  without a prefix.
- **Docs:** `src/Plugin.Maui.Spine.Base/README.md`; the READMEs of Calendar, Charts, Markdown, Shimmer and
  MeshBackground say what the package brings; `docs/wiki/packages.md` (table, graph, "what to install", the hooks
  paragraph, frameworks), the root `README.md` (package table, dependencies) and the `spine-setup` skill's package
  table.

## Decisions

- **The name `Plugin.Maui.Spine.Base` is the implementer's choice**, not the owner's. A package id is hard to change
  after a release; review it before one.
- **Seam 1, the accent keys.** `SpineTheme.GetAccent` read `ThemeService.Instance.Options` for the resource keys.
  The base now has `internal static Func<(string? Light, string? Dark)>? SpineTheme.AccentKeys`; the core's
  `ThemeService.Initialize` sets it from `SpineThemeOptions`. Unset (no `UseSpine`) the keys are `Primary` and
  `PrimaryDark`, as before. `ThemeService.Instance` and `ThemeService.Options` had no other reader and are gone.
- **Seam 2, reading a colour resource.** `ThemeService.ReadColor` moved to `SpineTheme.ReadColor` (internal); the
  theme service calls it there.
- **Seam 3, the repaint registry.** `ThemeTracker` moved whole. It was already written to work without `UseSpine`
  (it follows `Application.RequestedThemeChanged` and `SpineStrings` until `TakeOver`), so the core's theme service
  and strings setup drive it through `InternalsVisibleTo` exactly as before.
- **`IThemeService` and `SpineThemeOptions` stay in the core.** The five mention `IThemeService` only in comments.
  Moving it would drag `SpineThemeOptions` and with it `SpineOptions`. The price is that `SpineTheme`'s members
  carry their own summaries instead of `inheritdoc` from the interface, and four `cref`s became `<c>`.
- **`SpineAccent` moved** although only `SpineAccent.TextOn` is used by a control (Calendar): the alternative, a copy
  of the contrast rule in the base, would be a second source of truth. Its internal `Serialize` / `Deserialize` are
  reached by the core's theme service through `InternalsVisibleTo`.
- **`NativeViews` moved** because Charts walks the native view tree with it. It is internal and Apple-only. The
  core forwards it although it is internal: the Charts and DataGrid assemblies already published reach it in the
  core through `InternalsVisibleTo`, and would fail to load beside a newer core without the forward. The check
  below found this; the first version forwarded only public types.
- **The base's root namespace is `Plugin.Maui.Spine.Base`**, though every type in it declares
  `Plugin.Maui.Spine.Core` or `.Services`. With the core's root namespace Android generated a second
  `Plugin.Maui.Spine.Resource` class beside the core's.
- **MeshBackground is freed too.** Its `Material` is only named in comments and the README sample; no code uses it.
  `UseSpine()` still registers it for an app with the core (the `SpineModule` item in its `build` props is read by
  the core's targets); an app without the core calls `UseMeshBackground()`, as its README already said.
- **Windows App SDK.** The five no longer get WinUIEx, which only the core references. `Microsoft.WindowsAppSDK`
  still arrives on Windows, because `Microsoft.Maui.Core` depends on it itself; no MAUI package can avoid it.
- **XAML.** The source generator follows the forward: `{x:Static PlatformValue.IsMacIdiom}` in a Showcase page
  compiled with the type in the base (a misspelt name failed with MAUIG1001, so the lookup is real). The core's
  targets also declare the base assembly for `Plugin.Maui.Spine.Core` in the global XAML namespace (`SpineXmlns`,
  from #935), so the lookup does not rest on the forward alone.

### While this was in work

The branch was cut from `master` before the 22 open out-of-the-box PRs were merged (#919–#966) and was rebased on
them afterwards. The only conflicts were `README.md` and `docs/wiki/packages.md`, which #933 had rewritten; both were
taken from `master` and edited again. Two things from those PRs meet this one:

- #933 had written "(the package references `Plugin.Maui.Spine` either way)" into MeshBackground's README. That is
  no longer true and the sentence now says what the package brings.
- #935 gave Calendar, Charts, Markdown, Shimmer and MeshBackground `build/*.props` that declare their XAML namespace
  (`SpineXmlns`). The core's targets read them. In an app without the core they are inert: the app writes the
  `xmlns` itself, as before #935.

### Not done here

- The plan (`docs/plans/out-of-the-box.md`) is not edited in this PR: the F2 row and "Last updated" are left to
  the plan's next update, so two branches do not edit the same rows.
- `docs/wiki/upgrading.md` gets no line: nothing in an app becomes unnecessary.

### Unblocked

- C6, C7 and D3 (tokens, type scale, metrics) have a home under the core.
- E8's remainder: `AnimatedLabel` can reference the base and drop its own copy of the Reduce Motion reading.
- DataGrid, Rows, Highlight and Chat still need the core (`Material`, `Tap`, `Haptics`, `HeaderBarConstants`,
  `SvgImageSource`); each can be looked at once those have a home.

## Checked

On the branch rebased on `master` 6fedd7a9.

- **Builds, 0 errors:** `Plugin.Maui.Spine.Base`, the core, Calendar, Charts, Markdown, Shimmer and MeshBackground
  for `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst`. Every other project that references the core for
  `net10.0-ios` (Authentication, BackgroundTasks, Biometrics, Controls.Avatar, Controls.Chat, Controls.DataGrid,
  Controls.Highlight, Controls.Rows, Purchases, Scanner, Widgets); DataGrid for Mac Catalyst and Rows for Android as
  well. The Showcase for `net11.0-ios`.
- **Tests:** all 21 test projects: 1 829 passed, 0 failed, 52 skipped.
- **Forwards:** a small metadata reader (`System.Reflection.Metadata`) took the new core, the new base and the 13
  Spine assemblies of the last release from the NuGet cache for each target, and resolved every type and member
  reference those assemblies make into `Plugin.Maui.Spine`: each is either still defined in the core or forwarded
  to a definition in the base. All resolved for iOS and Mac Catalyst (8 forwards) and Android (7). The first run
  failed on `NativeViews`, which is why the internal forward exists.
- **Dependencies:** `obj/project.assets.json` of each of the five, for the three targets, lists
  `Plugin.Maui.Spine.Base` and `Plugin.Maui.Spine.Common` and not `Plugin.Maui.Spine`, `Plugin.Maui.Spine.Svg`,
  `CommunityToolkit.Mvvm` or `AsyncAwaitBestPractices`. A local pack: the base depends on `.Common` and
  `Microsoft.Maui.Controls`; Shimmer and Charts on `.Base` and `Microsoft.Maui.Controls`; the core on `.Base`,
  `.Common`, `.Svg`, `AsyncAwaitBestPractices`, `CommunityToolkit.Mvvm` and `Microsoft.Maui.Controls`.
- **Showcase on the iPhone 17 Pro simulator:** Calendar, Chart Scroller, Markdown, Shimmer and Mesh Backgrounds
  open and draw. Switching Light and Dark from the page's palette menu repainted the calendar and the chart in
  place; with the accent set to Yellow the calendar's selected day, buttons and arrows turned yellow with black text
  on them (the accent seam and `SpineAccent.TextOn` under `UseSpine()`). The appearance was put back to Dark with
  the blue accent.
- **Merge test:** `git merge-tree` against the one open branch, `fix/header-backdrop-tint-scaled` (#968): clean.

Not checked:

- **Windows** cannot be built on this machine. The only Windows-only code that moved is the `#elif WINDOWS` branch
  of `ReducedMotion` (`Windows.UI.ViewManagement.UISettings`), which needs nothing from the core; it was read, not
  compiled. That WinUIEx no longer reaches the five follows from the package graph, not from a Windows restore.
- **Android** was built, not run. **Mac Catalyst** was built, not run.
- **An app without the core** (the five with `Plugin.Maui.Spine.Base` only) was not built as an app; the evidence
  is the package graph and that the five compile without the core.
