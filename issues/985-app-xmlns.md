# Issue #985 — The app's own XAML namespaces come from its folders

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/985
**Branch:** issue/985-app-xmlns
**Status:** Completed

Step A3 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`), second half, decided: "the app's own XAML
namespaces are derived from the folders that hold XAML files (`RootNamespace` and the folder). More are added with a
project item and a property turns it off."

## Plan

`Plugin.Maui.Spine.targets` already writes `obj/…/SpineXmlns.g.cs` with one `XmlnsDefinition` per XAML namespace of
the referenced Spine packages (#934). Add the project's own to the same file, in the same target:

- `RootNamespace`;
- `RootNamespace` plus the folder, for every folder that holds a `MauiXaml` item (a linked file counts by its link);
- the `SpineAppXmlns` items of the project.

## Changes

- `src/Plugin.Maui.Spine/build/Plugin.Maui.Spine.targets`, target `_SpineGenerateXmlns`: the three sources above,
  de-duplicated, written after Spine's lines without an `AssemblyName` (the attribute then means the assembly it is
  in). Folders under `Platforms`, `Resources`, `bin` and `obj`, and files from outside the project without a link,
  are left out. Spaces and hyphens in a folder name become `_`, as the SDK does for a namespace.
  `SpineGenerateAppXmlns=false` turns the project's lines off; `SpineGenerateXmlns=false` still turns off everything.
- The Showcase's `GlobalXmlns.cs` is deleted (62 lines for its own namespaces). Three namespaces no folder with XAML
  gives are `SpineAppXmlns` items in its project file: `MauiSpineSampleApp.Controls` and `.Widgets.Hockey` (C# only)
  and `.Pages.Codes` (the Code field page's namespace is not its folder's name).
- Docs: `page-pattern.md` ("Global XAML namespaces"), `getting-started.md` (the `GlobalXmlns.cs` step is gone),
  `packages.md` (what the main package's build files do), `upgrading.md`, the `spine-setup` and `spine-page` skills,
  the Svg package's Copilot notes; the plan's A3 row and its "what the apps can delete" row.

## What an app sees on upgrade

Nothing until it deletes its `GlobalXmlns.cs`: a line in both places does no harm. After deleting it, a type used
from XAML whose namespace is not `RootNamespace` or a folder with XAML is "not found" at build time, and the fix is
one `SpineAppXmlns` item.

## Decisions

- **The same file and target as Spine's lines,** so there is one generated file to look at and one place that
  decides when it runs (C# projects with XAML).
- **A folder is declared whether or not a type is in that namespace.** The Showcase's `Pages/CodeField` folder
  declares `MauiSpineSampleApp.Pages.CodeField`, which holds nothing; the build and the app are unaffected. Reading
  the C# files for their namespaces would be exact but slow and wrong for partial evaluation in the IDE.
- **`Platforms` and `Resources` are left out:** `Resources/Styles` holds dictionaries, and a platform folder's XAML
  (Windows' `App.xaml`) is the platform's own.
- **Libraries get it too.** A class library with XAML that references the main package gets lines for its own
  assembly. That is what such a library writes by hand today.
- **Every folder goes into the one global namespace,** as the apps' files did. Two of the app's types with the same
  name in two folders are then ambiguous in XAML; the answer is `SpineGenerateAppXmlns=false` and a file of one's
  own, and the wiki says so.

## Checked

- The Showcase builds for `net11.0-ios` without `GlobalXmlns.cs`; `SpineXmlns.g.cs` holds Spine's 30 lines and 66
  of the app's (the root, 62 folders, three items). The set covers every namespace the deleted file listed.
- `SpineGenerateAppXmlns=false`: the target's list of the project's namespaces is empty.
- iPhone 17 Pro simulator: the app starts, the start page and the Settings page (a page and view model in
  `Pages/Settings`) show.
- Not built: Windows, and the Showcase for Android or the Mac (the target has no platform condition). Read for
  Windows: item identities there have `\`, which the target turns into `/` before it compares and joins; the
  Windows head's `Platforms\Windows\App.xaml` is under `Platforms` and left out either way.
