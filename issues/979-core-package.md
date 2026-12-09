# Issue #979 — The base package is named Plugin.Maui.Spine.Core

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/979
**Branch:** issue/979-core-package
**Status:** Completed

Follow-up to step F2 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`), and the text part of F8.

## Plan

#967 added the package under the main package as `Plugin.Maui.Spine.Base`. The owner chose `Plugin.Maui.Spine.Core`:
the repository's pattern for "the part under the full package" (`Biometrics.Core`, `Controls.Avatar.Core`,
`Scanner.Core`), and the namespace its types already have. Nothing was released under the old name.

1. Rename the project folder, the project file, the assembly and the package id, and everything that names them.
2. "The core" meant the main package, `Plugin.Maui.Spine`, all over the wiki. With a package called Core that reads
   two ways, so the main package is "the main package" or named.
3. F8: AI, Chat and Voice say Experimental in their text. No `[Experimental]` attribute on them.

## Changes

- `src/Plugin.Maui.Spine.Base` → `src/Plugin.Maui.Spine.Core` (`git mv`; the files are unchanged but for comments),
  `Plugin.Maui.Spine.Core.csproj`, `AssemblyName` and `RootNamespace` `Plugin.Maui.Spine.Core`.
- `AndroidGenerateResourceDesigner` is off in the package. It has no Android resources, and with the root namespace
  `Plugin.Maui.Spine.Core` the generated class would be a public `Plugin.Maui.Spine.Core.Resource`, in the namespace
  every Spine app imports.
- The project references of the main package, Calendar, Charts, Markdown, Shimmer, MeshBackground and AnimatedLabel;
  `Spine.slnx`, `Spine.Packages.slnf`; the `SpineXmlns` entry in `build/Plugin.Maui.Spine.targets`
  (`Plugin.Maui.Spine.Core` → namespace `Plugin.Maui.Spine.Core`). The `InternalsVisibleTo` entries name the
  consumers, so they did not change.
- Docs: the package's README, the README table, `docs/wiki/packages.md` (`.Base` → `.Core`), the `spine-setup`
  skill, the plan (F2 row, the F1/F2 decision, C6's "base package").
- "The core" / "the core package" / "the core's" / "Spine's core" → "the main package" in the wiki, the READMEs, the
  package descriptions, the skills, the plan and code comments: 30 files. The heading "Without Spine's core" in
  `biometrics.md` is "Without the main package", and the links to it follow.
- `docs/wiki/upgrading.md`: a line for the new package under "Packages that changed shape" (#967 left the page alone).
- F8: "Experimental" at the start of the package descriptions of `.AI`, `.AI.Functions`, `.Server.AI`,
  `.Controls.Chat`, `.Voice` and `.Controls.Avatar.Voice`, a note at the top of their READMEs, in their rows of the
  two package tables, and a paragraph under "Experimental" in `packages.md` that says why the compiler does not mark
  them.
- `issues/967-base-package.md` and `issues/976-animatedlabel-reduced-motion.md` got one line each that names the
  rename; their text is history.

## Decisions

- **The Android resource designer is turned off rather than the root namespace kept different.** #967 kept
  `RootNamespace` `Plugin.Maui.Spine.Base` only to keep the generated `Resource` class apart from the main package's.
  A leftover "Base" namespace in a package called Core would be the old name living on in the binary.
- **`tests/Plugin.Maui.Spine.Core.Tests` keeps its name.** It compiles files of the main package's `Core` folder
  (task state, search, guards, menus) and none of the new package's. The name was about the namespace and still is;
  renaming a test project is noise. It is the one place where "Core" does not mean the package.
- **The table group "Core"** in the README and `packages.md` (the main package, Core, Svg, Svg.Icons) keeps its name.
- **"Speech" is not marked.** The decision names AI, Chat and Voice; `Plugin.Maui.Spine.Speech` (text to speech) is
  none of them.
- **No `[Experimental]` on AI, Chat and Voice: the owner's decision** (2026-12-09, "the text is enough, no
  attribute"), taken while this PR was open. #974 had held the attribute back because every app that uses them would
  stop building until it adds a `NoWarn`. The plan's F8 decision and row say so, and F8 is done.
- History is not rewritten: `issues/`, `docs/proposals/` and the finished plans keep "the core".

## Checked

- The main package, Core and the six controls that reference it (Calendar, Charts, Markdown, Shimmer, MeshBackground,
  AnimatedLabel) build for `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst`.
- Every project under `src/` with MAUI target frameworks (34) builds for `net10.0-ios`; the Showcase builds for
  `net11.0-ios`.
- All 20 test projects pass (the live voice tests are not run): 1,836 passed, 0 failed, 48 skipped.
- The Android build of `Plugin.Maui.Spine.Core.dll` holds no `Resource` type (`strings` on the assembly, before and
  after the designer was turned off).
- Not built: Windows. The package has no Windows-only file; `ReducedMotion` has one Windows branch, unchanged by the
  rename. The project file has no Windows-conditioned item.
- Not run: no app was started for this PR (a rename; the Showcase runs for the next steps).
