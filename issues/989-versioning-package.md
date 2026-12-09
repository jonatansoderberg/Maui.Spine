# Issue #989 — The version scheme ships with Spine

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/989
**Branch:** issue/989-versioning-package
**Status:** Completed

Step A6 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`), decided: a version package.

## Plan

`Version.props` at the root of this repository is the scheme (`major.yyMMdd.revision` and a build id,
`docs/wiki/versioning.md`); every app copies it and imports it from its `Directory.Build.props`, and pastes the two
lines that show the version and the day of the build. Make the file a package's build file, so a package reference
replaces the copy, and put the two lines in the package.

NuGet imports a package's `build/<id>.props` before the project file is read, which is where the apps import
`Version.props` today: a version property the project sets itself still wins.

## Changes

- New package `src/Plugin.Maui.Spine.Versioning` (the three MAUI frameworks, and Windows on Windows; depends on
  `Microsoft.Maui.Controls` only):
  - `build/Plugin.Maui.Spine.Versioning.props`: the root `Version.props`, moved (`git mv`), with its comment brought
    up to date and one property that remembers which major it composed the versions with.
  - `build/Plugin.Maui.Spine.Versioning.targets`: composes the versions again when the project file sets another
    `VersionMajor` than the props file saw. With the copied file the major had to be in `Directory.Build.props`.
  - `SpineAppInfo.Version` (`0.261031.412 (437245)`), `BuildDate` (local time, from the build id, or `null`) and
    `BuildDateText(culture)` (`31 Oct 2026`). `VersionText` holds the maths, without MAUI types.
  - In `build` only, not `buildTransitive`: the package versions the project that references it.
- The root `Version.props` is gone.
- `samples/Directory.Build.props` imports every `src/*/build/*.props`, the version scheme among them;
  `samples/Directory.Build.targets` keeps the main package's targets and adds the version package's. The props import
  was in the targets file before. A package's build files do not come through a `ProjectReference`, so the samples
  import them.
- Showcase: references the package's project; its Settings page uses `SpineAppInfo` in place of its own two lines.
- Wired into `Spine.slnx`, `Spine.Packages.slnf`, the README table, `packages.md` (tables, frameworks, build files),
  the `spine-setup` skill; a README for the package.
- Docs: `versioning.md` (set-up, showing it, gotchas), `settings-pages.md`, `widgets.md`, `page-pattern.md`,
  `CLAUDE.md`, `upgrading.md`; the plan's A6 row.
- Tests: `VersionTextTests` in `Core.Tests` (the file is compiled in, as the others there are).

## What an app does

Reference `Plugin.Maui.Spine.Versioning` from the app project; delete its `Version.props` and the `<Import>` of it
in `Directory.Build.props`; keep `VersionMajor`. On the settings page, `SpineAppInfo.Version` and
`SpineAppInfo.BuildDateText(culture)` replace the two properties. An app can do the first without the second.

## Decisions

- **The samples import all the packages' props before the project file,** not after. That is when NuGet imports
  them, and the version scheme has to be read then: after the project file the SDK has already set `Version` to
  `1.0.0`. The other props only declare items.
- **The props file keeps its targets** (it is the file the apps have, moved); the new `.targets` file has only what
  must run after the project file.
- **`BuildDate` is `null` for a number that cannot be a build id:** below 400 000 (5 October 2026, before the scheme
  existed) or 50 000 000 and above. A build number set by hand, a commit count and an MSIX package's revision are all
  small; a date written as a number is huge.
- **On Windows the build number is the version's fourth part.** When that part is a build id (an unpackaged app) it
  is shown once, in brackets; when it is not (MSIX, `0.26.1031.412`) the version is shown as it is and there is no
  build date. Written from MAUI's source and this repository's notes, not run.
- **`SpineAppInfo` reads `AppInfo`** rather than values compiled into the app: a generated file with the build id
  would recompile the app's code on every build.
- **The package depends on `Microsoft.Maui.Controls`,** as the other small packages do, for `AppInfo`.
- **Not in `buildTransitive`:** a class library that references the app's packages keeps its own version. A solution
  that wants one version everywhere references the package from every project.
- **No second copy is kept at the repository's root.** The wiki tells an app with a copy what to delete.

## Checked

- The package builds for `net10.0-ios`, `net10.0-android`, `net10.0-maccatalyst`. `Core.Tests`: 161 pass (14 new).
- **The real package:** packed to a scratch folder (`build/…props`, `build/….targets`, `lib/` for the three
  frameworks; dependency `Microsoft.Maui.Controls`). A new app from `dotnet new maui` in a scratch folder, three
  commits, `ApplicationDisplayVersion` and `ApplicationVersion` removed, `<VersionMajor>3</VersionMajor>` in its
  project file and a package reference: `ApplicationDisplayVersion`, `Version`, `InformationalVersion` and
  `PackageVersion` were `3.261209.3`, `ApplicationVersion` `493334`, `AssemblyVersion` `3.0.0.0`, `FileVersion`
  `3.26.1209.3`. It built for `net10.0-android` with a call to `SpineAppInfo`; the Android manifest had
  `versionName="3.261209.3"` and `versionCode="493334"`, and the generated assembly attributes the same versions.
  The probe package is removed from the NuGet cache again.
- Not built: that app for iOS (this machine's .NET 10 iOS SDK wants a newer Xcode for an app; libraries build).
- The Showcase builds for `net11.0-ios` with the explicit imports; its `Info.plist` has `0.261209.1820` and the
  build id, and the generated module and XAML namespace files are as before the import moved (20 modules, 96
  namespace lines). On the iPhone 17 Pro simulator the Settings page's Version row shows
  `0.261209.1820 (493335)` and `9 Dec 2026`.
- Three other samples evaluate with the scheme's version (`0.261209.0` before the git target runs).
- Not built: Windows. Read: the package's project file adds the Windows framework as every MAUI package's does and
  `SpineAppInfo` uses `AppInfo` only; the two Windows targets in the props file (the manifest refresh and the MSIX
  version) moved unchanged; the samples' wildcard import is the one that was in the targets file.
