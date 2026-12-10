# Maui.Spine — Claude Instructions

## Repository
- **GitHub:** https://github.com/jonatansoderberg/Maui.Spine
- **Solution file:** `Spine.slnx`
- **Main source:** `src/`

## Code Standards
- All code must be modern C# / .NET (latest language features, nullable reference types enabled).
- Match the style and conventions of the existing codebase before introducing new patterns.
- No unnecessary abstractions — solve the problem at hand, not hypothetical future ones.
- Write no comments unless the *why* is non-obvious (hidden constraint, subtle invariant, specific bug workaround).
- **New controls and new members on old ones follow `docs/wiki/control-conventions.md`**: the names for text, icons, colours, state, selection and commands, and what every control does unasked (`SpineTheme.Track`, `ReducedMotion.IsOn`, `IsSupported`, the platform's look with no property set). The exceptions listed there under "Today" are not precedents. Update that page when a convention changes.
- **A wiki page about a feature follows `docs/wiki/page-template.md`**: Platforms, Setup, task sections, Background, Reference, Limits, Sample, See also, in that order and under those names. `python3 ci/wiki-check.py` checks it and every link and anchor; run it after changing a page or a heading.
- **A change that makes app code unnecessary adds a line to `docs/wiki/upgrading.md`** under "Next release": what an app can delete, and what does the work now.

## Page and Sample Guidelines
- **Every page has the same side margin: `HeaderBarConstants.PageMargin`** (16, or 20 on wide iPhones and iPad), the line the header bar's outermost buttons sit on. Give it with `HeaderBarConstants.PagePadding` / `PageMargin`, never a hard-coded number, so every page lines up with the header bar and with every other page.
- **Scrolling pages scroll under the bottom bar by default, and end 24 points above it.** A page whose `ScrollView`/`CollectionView` reaches its bottom edge runs under the home indicator, gesture bar or tab bar, and Spine keeps `HeaderBarConstants.PageBottomSpace` after its last row (`NavigableMeta.ScrollUnderBottomBar`, #657, #1013). Don't give such a page a bottom `Padding`, `Margin` or spacer of its own (it would add to Spine's; `SafeArea.BottomSpace` on the scroll view is the one place to change the distance), don't set `SafeAreaEdges`/`ScrollInset` on a page just for that, and don't put a footer between the page and its list unless the page really has a fixed footer: a footer or other edges turn the default off for that page and its content is cut off above the bar again.
- **The margin goes inside the scroll source, never on it.** The `ScrollView` / `CollectionView` under the header bar reaches the page's sides: no side `Margin` on it and no side `Padding` on a parent between it and the page. UIKit draws the header's scroll edge effect inside the scroll view and no wider, so a narrower list leaves the bar's sides without it. This slipped into the Showcase twice (Icon set in #445; Transitions, Reorder and the push sample's Log in #304). Spine prints `[Spine] <Page>: the header bar's scroll source … leaves … of the page's sides uncovered` when it happens; check the app's console output after adding a page.
  - **`CollectionView`** (list or grid): `SafeArea.PageMargin="True"` lays its rows, header and footer out inside the page margin while the list reaches the sides. Items then have no side margin of their own; the gap between a grid's columns is `GridItemsLayout.HorizontalItemSpacing`.
  - **A grid on iOS 26 and macOS 26 is the exception** (#937): MAUI's grid layout ignores the margin there, for the cells, the header and the footer. Keep `SafeArea.PageMargin="True"` for the other platforms and add the Showcase's `GridPageMargin.Cell="True"` on the item template's root and `GridPageMargin.Edge="True"` on the header and footer (`docs/wiki/regions.md` has the arithmetic). Not for a grid with reorder.
  - **`ScrollView`:** `Padding="{x:Static HeaderBarConstants.PagePadding}"` on its content, or `Padding="{PagePadding Top=12}"` with a top of its own. No `Bottom` on a scrolling page: Spine keeps the 24 points after the last row.
- **Settings pages follow `docs/wiki/settings-pages.md`**: the order of sections, `Menu` / `Status` / `IsDestructive` rows instead of hand-made menu buttons and marks, grey icons without a colour of their own, the About section (an About sheet in markdown, the version as `major.yyMMdd.revision (build id)` from `Plugin.Maui.Spine.Versioning`, see `docs/wiki/versioning.md`), and a page that opens at once (nothing slow in the constructor or before the first `await` of `OnAppearingAsync`; sheets wait for it). Update that page when a settings convention changes.

## Mac Catalyst
- Read `docs/wiki/macos-options.md` before building or changing a Mac app or Spine's Mac code. It lists what went wrong in a real app: a white title bar from the template's page style, the doubled window title, glass header buttons over a translucent window, double-framed entries in rows, pages that scroll although they fit, and attribute titles overwriting localized ones. Add new findings there.
- Window-level AppKit work (title bar, backdrop, appearance) goes through the adopted `NSWindow` in `Platforms/MacCatalyst`. UIKit resets title bar state after focus and resize changes, so anything set there must be idempotent and re-applied.

## Active Plans
Multi-issue efforts have a living plan under `docs/plans/`. When an issue belongs to one, read the plan first and update its step status, decisions and "Last updated" line in the same PR.
- `docs/plans/ai-and-security.md` — AI, voice, sign-in, biometrics and highlight (roadmap #505, issues #506–#522).
- `docs/plans/desktop-dashboard.md` — moving a Mac dashboard app's window, layout, chart and widget code into Spine (backdrop, margins, window sizes, masonry, charts, widget rings).
- `docs/plans/spine-avatar.md` — avatars: the lab (#524, #542), then the Core, Avatar, Speech and Avatar.Voice packages, drivers, the Showcase pages and the spikes (phases B0–C; issues created per step).
- `docs/plans/widgets-everywhere.md` — widgets and Live Activities described once for iOS and Android: padding, alignment, SVG icons, overrides, parts, buttons, accessibility, colours, MAUI-style names, then layout files bound to a view model (decisions D1–D12, steps W0–W15, issues #743–#757; examples in `widgets-everywhere-examples.md`).
- `docs/plans/out-of-the-box.md` — what nine apps built on Spine repeat, override or work around, and the steps that move it into Spine: setup without plumbing, page frame, default look, building blocks, API uniformity, package boundaries, docs and the Showcase (roadmap #924; tracks A–H).
- `docs/plans/spine-avatar-mini-v2.md` — Minis v2 (done 2026-10-28): seven hand-drawn shapes and any colour in one `mini.spineavatar`, through the format's `options` and `presets` (phase M2).

## GitHub Issue Workflow

### Starting an issue
Use the `/spine-issue <id>` skill to begin working on a GitHub issue. It will:
1. Fetch issue details from GitHub.
2. Create a branch named `issue/<id>-<slug>` (e.g. `issue/42-fix-crash-on-startup`).
3. Create `issues/<id>-<slug>.md` as the living changelog for that issue.
4. Write an initial plan section in that changelog — ask the user before proceeding if anything is ambiguous or if multiple approaches exist.

### Branch naming
```
issue/<id>-<kebab-case-title>
```
Example: `issue/17-android-ripple-overflow`

### Changelog file (`issues/<id>-<slug>.md`)
Each issue gets its own file under `issues/` at the solution root. Structure:

```markdown
# Issue #<id> — <Title>

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/<id>
**Branch:** issue/<id>-<slug>
**Status:** In Progress | Completed | Abandoned

## Plan
<!-- Written before any code. Document approach, key decisions, open questions. -->

## Changes
<!-- Updated as work progresses. One bullet per meaningful change. -->

## Decisions
<!-- Any non-obvious choices made during implementation and why. -->
```

### Rules
- Always reference the GitHub issue URL in the changelog.
- Keep the changelog updated as you work — add to **Changes** and **Decisions** as you go.
- If a decision requires user input, pause and ask before writing code.
- On PR creation, link to the issue and reference the changelog.
