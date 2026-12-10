# Issue #1055 — The layout generator and its file glob only where there are layout files (F5)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1055
**Branch:** issue/1055-layout-generator-where-needed
**Status:** Completed

## Plan

Step F5 of `docs/plans/out-of-the-box.md`, decided without a new package. Measure what the generator and the glob
cost a project with no layout files; then make both apply only where there is a layout file, with a project that
has one behaving exactly as before.

## Measurement

An ASP.NET project (`Microsoft.NET.Sdk.Web`, `net10.0`, 80 source files, 500 files under `wwwroot`) with a
`PackageReference` to the packed `Plugin.Maui.Spine.Common`. `dotnet build --no-restore --no-incremental` after one
warm-up, three runs each, on an M-series Mac:

| Package | Run 1 | Run 2 | Run 3 | Warnings | Generated files |
|---|---|---|---|---|---|
| As it was | 1.32 s | 1.35 s | 1.27 s | 0 | ASP.NET's own one |
| As it was, `SpineLayouts=false` | 1.30 s | 1.37 s | 1.30 s | 0 | the same |
| As it was, a second series | 1.32 s | 1.42 s | 1.34 s | 0 | the same |
| With the condition | 1.37 s | 1.48 s | 1.36 s | 0 | the same |

`-p:ReportAnalyzer=true` gives the layout generator under a millisecond of 7 ms for all generators. The series
differ by less than they vary within themselves: the cost was not measurable before and is not after. What differs
is what the compiler is handed: before, a project with no layout file still got the generator as an analyzer and its
`*.resources.xml` and strings files as additional files; now it gets neither.

## Changes

- `Plugin.Maui.Spine.Common.targets`: the glob is under a condition on a layout file found, in the project folder
  (when `SpineLayouts` is not `false`) or among the `AdditionalFiles` the project added itself. A target before
  `CoreCompile` takes the generator out of `Analyzer` when no additional file ends in `.layout.xml`; it asks at build
  time, so a layout file another target adds keeps the generator. 16 lines.
- `widget-layout-files.md`, `packages.md`, `upgrading.md`, the plan.

## Decisions

- **Done although the cost is not measurable**: the condition is small, and an analyzer in a server's compiler
  that can never produce anything is a thing to explain in every build log.
- **The strings and resources files go with the layout files.** Nothing else in Spine reads `AdditionalFiles` (the
  layout generator is the only generator; the app's strings are embedded by `Plugin.Maui.Spine.targets`, which is
  untouched). An analyzer of the app's own that read Spine's glob of strings files in a project without layouts
  would lose them; none is known.
- **No test project for the targets file.** The comparison below is the proof; a test would have to pack the
  package and run a build.

## Verification

- A probe project with one layout file, a resources file and a strings file, against the old and the new packed
  package: the generated `PaperLayout.layout.g.cs` is identical (`diff -r`), with the file in the folder and with
  the file outside it added to `AdditionalFiles` by hand; the additional files are the same three in both. With
  `SpineLayouts=false` and the file added by hand, the layout is still compiled, as before.
- The same probe with no layout file: old package, the generator is on the compiler's command line and the
  resources and strings files are additional files; new package, neither.
- The Showcase (project references, the targets file imported): its additional files are the same three with
  the old and the new targets file, `ReadingLayout.layout.g.cs` is generated, the iOS build has no error and the app
  starts on the simulator.
- The Showcase also builds and starts on the Android emulator and on the Mac.
- Every package builds for every target with no error. Of the 22 test projects (the live ones left out) 21 pass
  at once, the layout tests' 69 among them. The voice tests, which this change does not reach, failed one or two
  timing tests in three runs while an emulator held the machine at a load of 35, and passed five runs of five
  (126 tests) once it had settled.
- Not checked: Windows, Visual Studio's design-time build, and a real backend against a released package.
