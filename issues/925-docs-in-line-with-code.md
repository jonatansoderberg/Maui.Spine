# Issue #925 — Docs: bring README, getting-started and the wiki in line with the code

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/925
**Branch:** issue/925-docs-in-line-with-code
**Status:** In Progress

## Plan

Step G1 of `docs/plans/out-of-the-box.md`. README, getting-started, the wiki pages and the package READMEs were read
against `src/` and the Showcase. This issue takes the fixes that are certain: a statement the code contradicts, a
snippet that names something that does not exist or breaks the page-margin rule, a page nobody can reach, a table
that lacks packages. Each was checked against the source again before it was changed.

Left for other steps: one page template for every page (G2), the XAML namespace step and the project file step of
getting-started (they change with #920 and A3), renames that need a decision.

## Changes

First pass, README, getting-started and the pages a–l:

- `README.md`: no package count; the seven missing package rows (Purchases ×3, Speech, Avatar.Core and the two tools);
  nine documentation rows (avatars, biometrics, charts, guards, purchases, purchases-stores, speech, tv-apps,
  widget-layout-files); `PagePadding` instead of `Padding="16"`; sample paths; dependencies.
- `getting-started.md`: prerequisites, the Windows minimum, the missing `global using`, `PagePadding`.
- `packages.md`: 20 mismatches with the project files (dependencies, graph, registration, target frameworks, the
  API 23 list, `SpineModule` list, build assets, availability), and the `UseSpinePurchases` exception to "every
  `UseXxx()` is idempotent".
- `regions.md`: "The title's style", the `HeaderBarTitle` key that eight apps define and no page described;
  `theming.md` links to it.
- `rows.md`: every property of `SpineRowStyleOptions` and `SpineSectionStyleOptions` in a table; the note that a
  per-row `StyleOptions` inherits colours only.
- `hero-collection-view.md`: `SafeArea.PageMargin`, and the bottom bar paragraph rewritten to the default behaviour
  (it taught `ScrollInset="Bottom"`).
- `glass-buttons.md`, `data-grid.md`, `charts.md`, `calendar.md`, `biometrics.md`, `authentication.md`, `images.md`,
  `ai-server.md`, `markdown.md`, `avatars.md`, `background-tasks.md`, `guards.md`, `code-field.md`, `haptics.md`,
  `lightbox.md`, `animated-label.md`: wrong names, prefixes and platforms; missing options; install snippets; a
  `Sample` section naming the Showcase page.
- `page-pattern.md`: `PagePadding` in the snippet, the arrows in the file layout.
- `releasing.md`: which tests the release runs.
- `highlight.md`, `mesh-background.md`, `barcodes.md` and three READMEs: "an app without Spine" is "an app that does
  not call `UseSpine()`" where the package references the core.
- `Plugin.Maui.Spine.Common/README.md`: what the package holds today.

## Decisions

- **No count of packages in prose.** It was wrong in three places; the tables are the list.
- **Windows minimum is 1809 (17763)**, as `Directory.Build.props` says; 19041 is the target framework's version.

## Found on the way, not changed here

- `SpineRowStyleOptions.IconLineWidthScale` is 1.25 on Windows; its XML comment says 1.5.
- `HeaderBarTitle`: Spine sets the title's colour after the style, so `TextColor` in the style has no effect. The
  Showcase's style sets one anyway.
- The Hero sample still sets `ScrollInset = SafeAreaEdges.Bottom` (step H1 of the plan).
- The `Description` in the Common project file lists five of the eight areas the package holds.
