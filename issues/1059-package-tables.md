# Issue #1059 — Package tables from the project files (G4)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1059
**Branch:** issue/1059-package-tables
**Status:** Completed

## Plan

Step G4 of `docs/plans/out-of-the-box.md`. `docs/wiki/packages.md` and the README list the 52 packages, what each
depends on and a dependency graph, all kept by hand, and a review found them disagreeing with the project files
in 22 places. A script writes what a project file knows; what it cannot know stays hand-written in one data file.

## Changes

- **`ci/package-tables.py`** (Python, standard library only; `.github/workflows/list-packages.py` beside it in spirit:
  that one lists what the packed packages contain, this one what the project files reference). It reads every
  packable project under `src/` (target frameworks, tool, template, project, package and framework references with
  their conditions; references with `PrivateAssets="all"` are not dependencies) and rewrites five parts in place,
  each between `<!-- generated:name -->` and `<!-- /generated:name -->`:
  - `docs/wiki/packages.md`: the package table (the "Depends on" column is generated), the list of what each package
    references (in place of the hand-drawn graph) and the target frameworks table.
  - `README.md`: the package table and the main package's dependencies.
  Conditions are written in words: "on Android", "except on Windows", "in the MAUI builds", "in the `net10.0` build".
- **`--check`** changes nothing, prints a diff of what is out of date and exits 1. A project without an entry in the
  data file, or an entry without a project, fails both modes, so a new package gets its texts before it is listed.
- **`ci/packages.json`**: the hand-written part. Per package its group, what it is (and the README's shorter text
  where the two differed), a note on its dependencies, a note on its line in the graph, and what each of its target
  frameworks holds; and what the main package's own dependencies are for. Every "What it is" text of both tables was
  moved there unchanged (checked: all 104 are in the regenerated files, and nothing outside the markers changed).
- **Where it runs**: `release.yml` and `ci.yml` run the check before the build; `ci/test-all.sh` runs it first (one
  row, `Package tables (docs)`), unless only some projects were asked for.
- The rows of both tables are in one order now, by group (Core, Controls, Outside the window, Security, AI, Server,
  Tool); the wiki's rows were in the order the packages were added, the README's in another.
- `docs/wiki/packages.md` and `docs/wiki/releasing.md` say how the tables are made; the plan's G4 row.

### What the tables had wrong

Twenty-six places, all in `docs/wiki/packages.md` (the README's table has no dependency column and agreed):

1. `PushNotifications`: AsyncAwaitBestPractices, five AndroidX packages beside Firebase, and Microsoft.WindowsAppSDK
   on Windows were not listed.
2. `Authentication`: the main package is referenced in the MAUI builds only; Microsoft.Extensions.Logging.Abstractions
   was not listed.
3. `Biometrics.Core`: Xamarin.AndroidX.Biometric was in the description, not among the dependencies.
4. to 7. `Biometrics`, `Purchases`, `BackgroundTasks`, `Controls.Highlight`: AsyncAwaitBestPractices.
8. `Purchases.RevenueCat`: AsyncAwaitBestPractices, and Plugin.RevenueCat (every platform but Windows).
9. `Controls.HeroCollectionView`: `.Core`.
10. `Controls.Rows`: `.AnimatedLabel`, a package that does not exist (`.Controls.AnimatedLabel`).
11. `Controls.Avatar`: the main package and SkiaSharp.Views.Maui.Controls are in the MAUI builds only.
12. `Avatar.Tool`: SkiaSharp.NativeAssets.Linux.NoDependencies.
13. `Images`: Microsoft.Extensions.Logging.Abstractions in the `net10.0` build.
14. and 15. `Voice`, `AI`: Microsoft.Extensions.AI.Abstractions.
16. `AI.Functions`: Microsoft.Extensions.Logging.Abstractions.
17. `Scanner.Core`: "CameraX and ML Kit's barcode scanning" for six packages, two of them not CameraX or ML Kit.
18. and 19. `Settings`, `Server.AzureFunctions`: rows of three cells, no dependencies at all.
20. to 25. `Server`, `Server.Authentication`, `Server.Purchases`, `Server.AI`, `Server.AI.Assets`, `Server.Messaging`
   (which said "none"): the ASP.NET Core framework reference.
26. The graph: `Spine ──► Base ──► Common`, a package that has been `Core` for a long time, and no line from
   `HeroCollectionView` to `Core`.

## Decisions

- **One JSON file, not front matter.** The Mac's Python is 3.9 (no TOML reader) and the runner's has no YAML, so
  JSON is what both read without installing anything. The markdown between the markers is output only.
- **The hand-drawn graph became a list**, one line per package with the Spine packages it references. A drawing
  cannot be regenerated, and the list says the same; the notes the drawing carried are in the data file. What it
  said about packages outside Spine is in the table's column.
- **Every reference is listed by its name**, the long Android lists too: an abbreviation is where the old column
  went wrong. Microsoft.Maui.Controls, which every MAUI package has, is left out (`implied` in the data file) and
  said once above the table.
- **The frameworks table is generated too**: the packages with only the MAUI frameworks, or only `net10.0`, share a
  row each, and a package whose data entry says what each framework holds has its own.

## Verification

`python3 ci/package-tables.py --check`: `package tables: 52 packages, up to date`. With one cell changed by hand it
printed the diff of that line and exited 1; the script restored it. `ci/test-all.sh` with the check in it:

```
Project                      Result   Passed  Failed  Skipped   Time
Package tables (docs)        passed
AI.Tests                     passed       53       0        0     5s
Authentication.Tests         passed       77       0        0     6s
BackgroundTasks.Tests        passed       20       0        0     1s
Barcodes.Tests               passed       35       0        0     2s
Biometrics.Tests             passed       19       0        0     1s
Controls.Avatar.Core.Tests   passed      328       0        0    26s
Controls.Tests               passed      187       0        0     1s
Core.Tests                   passed      296       0        0     2s
Images.Tests                 passed       33       0        0     2s
Layouts.Tests                passed       69       0        0     4s
Purchases.Tests              passed       32       0        0     2s
PushNotifications.Tests      passed       21       0        0     1s
Registration.Tests           passed        3       0        0     1s
Server.AI.Assets.Tests       passed       29       0        3     3s
Server.AI.Tests              passed      175       0        5     8s
Server.Authentication.Tests  passed      137       0       13    10s
Server.Messaging.Tests       passed       45       0       15     2s
Server.Purchases.Tests       passed       14       0        0     3s
Server.Tests                 passed      318       0       12     2s
Speech.Tests                 passed       10       0        0     1s
Svg.Tests                    passed       38       0        0     1s
Voice.Tests                  passed      126       0        0     4s
22 projects                             2065       0       48
```

The workflows were not run (`ci.yml` is disabled, the release workflow publishes); the runner's `python` runs the
other script there already.
