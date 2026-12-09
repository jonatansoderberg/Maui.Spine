# Issue #934 — Setup without plumbing: XAML namespaces, the app's assembly and AppTitle come by themselves

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/934
**Branch:** issue/934-setup-without-plumbing (stacked on issue/920-page-files-nest)
**Status:** In Progress

## Plan

Steps A3, A4 and A5 of `docs/plans/out-of-the-box.md`. Every app starts with the same three pieces of plumbing; make
each unnecessary without breaking an app that still has them.

1. **XAML namespaces.** A package with types for XAML declares its namespace as a `SpineXmlns` item in its build
   props, next to `SpineModule`. The core's targets write one `XmlnsDefinition` per declaration whose assembly the
   project references into `obj/…/SpineXmlns.g.cs`.
2. **The app's assembly.** The generated module initializer already runs in the app's assembly before `UseSpine()`.
   It now says which assembly it is in, and `UseSpine()` scans that one.
3. **`AppTitle`.** Defaults to the app's name.

## Changes

- `Plugin.Maui.Spine.targets`: the `_SpineGenerateXmlns` target and the core's own four namespaces (`Core`,
  `Presentation`, `Extensions`, `Layouts`). Runs in every C# project with `MauiXaml` items, so a library with pages
  gets the namespaces too. `SpineGenerateXmlns=false` turns it off.
- `build/<PackageId>.props` in 23 packages: one `SpineXmlns` item each. Eleven had no props file (Svg, Rows,
  Markdown, Charts, Avatar.Core, Shimmer, HeroCollectionView, Chat, Calendar, Barcodes, Purchases); ten of those
  also got the pack line in the project file.
- `SpineModules.SetAppAssembly`, called from the generated `SpineModules.g.cs`, which is now written for every app
  that references the core, also one with no module.
- `UseSpine()`: the app's assembly is always scanned, first; `AddAssembly` adds to it. Without the generated file
  (an app built without Spine's targets) the entry assembly is used as before, and no longer Spine's own assembly
  when that is null.
- `SpineOptions.AppTitle`: `AppInfo.Current.Name` unless set. The tray tooltip already fell back to `AppTitle`.
- Showcase: `GlobalXmlns.cs` lost its 26 Spine lines (62 of its own left); `MauiProgram.cs` lost `AddAssembly` and
  `AppTitle`.
- Docs: getting-started step 2 and a `GlobalXmlns.cs` note in step 4, `page-pattern.md` "Global XAML namespaces",
  `packages.md` (build assets, adding a package), and the namespace notes of `rows.md`, `glass-buttons.md`,
  `materials.md`, `images.md`, `calendar.md`, `data-grid.md`, `svg.md`.

## Decisions

- **Items in props, generated in the app, instead of `XmlnsDefinition` attributes in Spine's own assemblies.** An
  attribute in the compiling project is what every app writes today, and it is what the build was tested with
  (the source generator on .NET 11). Whether an attribute inside a referenced library is read for the global
  namespace by every XAML inflator was not tested. Items also give the app a switch and the list in one place.
- **Only referenced assemblies get a line**: the target filters the declarations by `ReferencePath`.
- **A duplicate is harmless.** Built with the Showcase's old `GlobalXmlns.cs` (all 26 Spine lines) and the generated
  file together: no error, no new warning. Apps delete their lines when they like.
- **The app's own namespaces stay in the app.** Spine cannot know which of them hold types for XAML. Deriving them
  from the folders of the XAML files is possible; left as an open question in the plan.
- **`AddAssembly(typeof(MauiProgram).Assembly)` keeps working**: the list is checked before the app's assembly is
  inserted.

## Verification

- Core builds for `net10.0-ios`, `-android` and `-maccatalyst`; 112 core tests pass.
- Showcase builds for `net11.0-ios` and `net11.0-android` without its Spine namespace lines, from clean
  (`--no-incremental`). With `-p:SpineGenerateXmlns=false` the same build fails with 467 XAML errors, so the
  generated file is what resolves the types.
- Not run on a device: that pages are found on Android without `AddAssembly` (the module initializer is the same
  mechanism the package registrations already use there), and the title bar text on Windows.
- Not built: Windows, and an app on XamlC or the runtime inflator (the Showcase uses the source generator).
