# Issue #1000 — Project templates: dotnet new spine-app and spine-page

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1000
**Branch:** issue/1000-project-templates
**Status:** Completed

Step A9 of `docs/plans/out-of-the-box.md` (#924).

## Plan

- `templates/spine-app` already holds the reference pages of #998. Add the rest of an app around them (project file, `App.xaml`, `MauiProgram.cs`, the platform folders, an icon) and a `.template.config`, so the folder is the `spine-app` template and still what the Showcase compiles.
- `templates/spine-page`: an item template with the three files of a page.
- `src/Plugin.Maui.Spine.Templates`: a project that packs both folders as a package of type `Template`, part of `Spine.slnx` and `Spine.Packages.slnf`, so the release publishes it with the rest at the same version.
- Prove it from the packed file: install, create, build for iOS and Android, run on the simulator, add a page, build again.

## Changes

- `templates/spine-app`: `MyApp.csproj`, `App.xaml` (+ `.cs`), `MauiProgram.cs`, `GlobalUsings.cs`, `Platforms/{iOS,MacCatalyst,Android,Windows}`, `Resources/AppIcon` and `Resources/Splash`, `.gitignore`, `.template.config/template.json` and `dotnetcli.host.json`. Options: `--tabs`, `--framework net10.0|net11.0`, `--applicationId`.
- `templates/spine-page`: `MyPage.cs`, `MyPage.View.xaml`, `MyPage.ViewModel.cs` and a `.template.config`. Options: `--kind region|sheet|tab`, `--namespace` (default: the project's root namespace and `.Pages`).
- `src/Plugin.Maui.Spine.Templates`: `netstandard2.0`, `PackageType` `Template`, no build output, no symbols package, content under `content/`. `SPINE_VERSION` and `MAUI_VERSION` in the app's project file become the version being packed and the `Microsoft.Maui.Controls` version of `Directory.Packages.props` in a copy under `obj`, and the copy is packed.
- `Spine.slnx`, `Spine.Packages.slnf`: the new project.
- Docs: `getting-started.md` starts with the template and keeps the manual steps below ("By hand, in an app that exists"); the README's quick start likewise; `packages.md` (table, graph, "which packages", target frameworks); `reference-app.md` (the template commands, a section with `App.xaml` and `MauiProgram.cs` checked by the same test); `releasing.md` ("Trying the templates"); `page-pattern.md`; the `spine-setup` and `spine-page` skills; the package's README.
- Plan: A9 done.

## Decisions

Decisions to review:

- **The template folder is the reference app.** `templates/spine-app` is one set of files with three uses: the template, the pages the Showcase compiles, the listings of `reference-app.md`. Nothing is copied or generated between them. The price: the skeleton files (`App.xaml`, `MauiProgram.cs`, the project file, `Platforms`) are not compiled by the Showcase, so they are only proven when the template is tried (`releasing.md` says how).
- **No `Styles.xaml`, `Colors.xaml`, fonts or images.** `App.xaml` has an empty resource dictionary and a comment saying where the accent goes. Everything the pages use comes from Spine. Seen on the simulator in light and dark.
- **Kept from the MAUI template, because an app needs it:** the scene delegate and scene manifest (iOS and the Mac; .NET 11 refuses to build without the manifest), `PrivacyInfo.xcprivacy` (the App Store asks for it; with the entry for preferences that Spine's theme and language need), `UIViewControllerBasedStatusBarAppearance` false (Spine styles the status bar per page), the Mac's sandbox entitlements, Android's `colors.xml` in light and dark (plain colour values for what the Android theme colours; system blue, as Spine's default accent).
- **Left out:** Material 3 (`UseMaterial3`, 3 of 8 apps set it, Spine does not need it), an Android accent overlay theme (2 of 8 apps), `ITSAppUsesNonExemptEncryption` and an app category (declarations the developer makes, not a template), `Resources/Raw`, `Resources/Fonts`, `Resources/Images`, `Properties/launchSettings.json`.
- **.NET 10 by default, `--framework net11.0` as an option.** Spine's packages target .NET 10. With `net11.0` the minimums are those .NET 11 asks for (Android 24, Mac Catalyst 17).
- **`<MauiVersion>` is pinned in the .NET 10 app** to the version Spine is built against (10.0.130 today, stamped at pack). Without it the installed workload decides, and an older one (10.0.20 on the machine this was tried on) fails the restore with NU1605. The .NET 11 app leaves it to the workload, which is newer than Spine's minimum by definition.
- **`CommunityToolkit.Mvvm` 8.4.2 is referenced by the app**, though Spine brings 8.4.0. With 8.4.0 `[ObservableProperty]` on a partial property only compiles with `<LangVersion>preview</LangVersion>`; with 8.4.2 it compiles in C# 14 as it is. Raising Spine's own dependency to 8.4.2 would remove the line from the template and from every app; left for a decision since it changes what every package depends on.
- **`<SpineAppXmlns Include="MyApp.Services" />` stays in the project file**: `Services` has no XAML file, so the build cannot find it by itself, and the list's `DataTemplate` names `Note`.
- **`spine-page` reads the root namespace from the project** (`msbuild:RootNamespace`). In a project that was never restored the engine cannot read it and the files say `MyApp.Pages`; the docs say so and `--namespace` overrides.
- **The `Templates` package is listed as a tool** in the README and `packages.md`, beside the two .NET tools.
- **No line in `upgrading.md`**: the templates make nothing in an existing app unnecessary.

## Checked

Packed every package of `Spine.Packages.slnf` as `0.261209.1-proof` into a scratch folder (restore, `build -c Release --no-restore`, `pack --no-build`, the release workflow's three steps; `list-packages.py` passes), installed the template from the `.nupkg`, and created two apps beside a `nuget.config` naming the folder:

| App | Built | Run |
|---|---|---|
| `dotnet new spine-app -n Fieldbook` (.NET 10) | `net10.0-ios` (simulator), `net10.0-android`, `net10.0-maccatalyst`, no warnings, with SDK 10.0.201 (the SDK whose iOS pack matches the installed Xcode 26.2) | iOS simulator (iPhone 17 Pro): list, note, edit sheet, new note sheet, settings, in light and dark |
| `dotnet new spine-app -n TabNotes --tabs --framework net11.0 --applicationId com.example.tabnotes` | `net11.0-ios` (simulator) with SDK 11.0.100 and Xcode 27.2 (MAUI 11.0.0 from the workload) | iOS simulator: both tabs, light and dark |

`dotnet new spine-page -n OrdersPage` and `-n FilterSheet --kind sheet --namespace Fieldbook.Pages.Filters` in the first app, `-n MapPage --kind tab` in the second: both apps built again, and the new tab showed in the tab bar with nothing else changed.

Afterwards: both apps uninstalled from the simulator, the template uninstalled, the scratch packages and apps deleted.

Not checked: Windows (never built: the template's Windows files and the package's pack on a Windows runner), Android and Mac Catalyst were built but not run, `net11.0-android` and `net11.0-maccatalyst` not built, the tabs app on .NET 10, an app with a name that is not a valid identifier, Visual Studio's and Rider's new-project dialogs.
