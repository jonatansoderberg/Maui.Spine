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

Second pass, the pages m–z and the package READMEs (55 files):

- `regions.md`, `sheets.md`, `tab-host.md`: the last snippets and sentences that taught `ScrollInset="Bottom"` or a
  literal side margin; the title placement, large-title sizes and defaults tables against the code.
- `page-actions.md`: icons are embedded SVGs, eight missing `PageAction` rows, `Haptic`, `options.Apple.MorphHeaderActions`.
- `svg.md`: "Icon files" rewritten to the real `ISvgIconService` / `SvgIcon` / `SvgIconOptions` API (it described
  one that no longer exists); `EnableSvg` is no longer needed; the Mac output is an 18-point PDF.
- `strings.md`: the real key list of the core, a package → key prefix table, the single-number plural pitfall.
- `theming.md`: a "Style options" section that says how the app-wide options and a control's own combine.
- `widgets.md`, `widget-layout-files.md`, `push-notifications.md`, `push-notifications-server.md`, `messaging.md`,
  `purchases.md`, `purchases-stores.md`, `voice.md`, `speech.md`, `shortcuts.md`, `windows-options.md`,
  `macos-options.md`, `versioning.md`, `navigation-results.md`, `navigation-parameters.md` and eight more: snippets
  that did not compile, option and member tables, platforms and minimum versions.
- 21 package READMEs: an install block and a `## Documentation` section where missing; `EnableSvg`; Mac Catalyst 17+
  for widgets.

## Decisions

- **No count of packages in prose.** It was wrong in three places; the tables are the list.
- **Windows minimum is 1809 (17763)**, as `Directory.Build.props` says; 19041 is the target framework's version.

- **The `SpineModule` row of `packages.md` is fixed in #934's branch**, not here: it sits next to the row #920
  changes, and two branches editing neighbouring lines conflict.
- **`CultureInfo.CurrentCulture` in the build-date snippets**, as the Showcase does, not `CurrentUICulture`.

## Found on the way, not changed here

- XML comments that no longer match the code: `IPushNotificationService.RegistrationChanged` ("the thread the
  registration ran on"; it is the main thread), `SvgImageSource.cs:10` (`EnableSvg="True"` is needed),
  `SpineVoiceExtensions.cs:25` and `ai-client.md` (`auth.GetHeaderAsync`, which does not exist).
- `SvgIcon` caches a render by the SVG's bytes only, so the same file with other `SvgIconOptions` is reused.
- `images/tray-menu-mac.png` shows "Exit"; the code says "Quit".
- `regions.md` and `sheets.md` still call `DisplayAlert` from a view model; they move to `ShowAlertAsync` when #929
  is merged.

- `SpineRowStyleOptions.IconLineWidthScale` is 1.25 on Windows; its XML comment says 1.5.
- `HeaderBarTitle`: Spine sets the title's colour after the style, so `TextColor` in the style has no effect. The
  Showcase's style sets one anyway.
- The Hero sample still sets `ScrollInset = SafeAreaEdges.Bottom` (step H1 of the plan).
- The `Description` in the Common project file lists five of the eight areas the package holds.
