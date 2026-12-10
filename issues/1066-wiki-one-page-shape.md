# Issue #1066 — Wiki: one page shape (G2)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1066
**Branch:** issue/1066-wiki-one-page-shape
**Status:** Completed

## Plan

Step G2 of `docs/plans/out-of-the-box.md`, decided as the whole template: every feature page of `docs/wiki` gets
the sections Platforms, Setup, task sections, Reference, Limits, Sample, See also. The content is moved, not
rewritten, and links and anchors are checked.

80 pages and 18 500 lines are more than one change, so it goes in two:

1. **Foundation and a first batch (this branch).** The template written down, a checker for links, anchors, the
   section order and lost text, every page classified, and twelve pages moved as examples.
2. **The other 56 feature pages**, by three editors in parallel from three lists of about 4 200 lines each, then
   one pass that applies the link changes they noted, empties `pending` in `ci/wiki-pages.json` and commits.

## Changes

- **`docs/wiki/page-template.md`** (new): the sections in order with what each holds, the rules for moving a page,
  a skeleton. Linked from the README's page table; a line in `CLAUDE.md` points new pages at it.
- **`ci/wiki-check.py`** (new, standard library only): every relative link and `#anchor` in `docs/wiki`,
  `README.md`, the package READMEs, `.claude/skills`, `docs/plans` and `CLAUDE.md` resolves, by GitHub's anchor
  rules, including links to this repository's own files on github.com (1 309 links in 153 files); a templated
  page starts with Platforms, has Setup second, ends with Background, Reference, Limits, Sample, See also in that
  order, has none of the old section names and no empty section; `--page` checks named pages, `--lost-text REF`
  lists code blocks (byte for byte) and sentences and table cells (without markup) that a page had at a git ref
  and has nowhere now.
- **`ci/wiki-pages.json`** (new): the pages with a shape of their own, each with its reason, and the feature
  pages still pending.
- **`ci/test-all.sh`** runs the check after the package tables, so the release workflow does too.
- **One broken link on master**, fixed in its own commit: `links.md` pointed at `widgets.md#opening-the-app`; the
  heading is "Opening the app from the widget". Nothing else was broken.
- **Twelve pages moved**: `rows`, `sheets`, `regions`, `push-notifications`, `links`, `key-focus`, `charts`,
  `buttons`, `loading-states`, `search`, `settings-package`, `small-helpers`.
  - New text: a Platforms section on ten of them (`loading-states` had one; `key-focus` and
    `push-notifications` had theirs in the opening, `links` and `rows` under "Platform behaviour" / "Platform
    notes"), written from the pages' own statements.
  - `charts`: the package line and the xmlns line left the opening for Setup, the three small charts got a
    section of their own, and the two "not yet" notes became Limits.
  - `push-notifications`: "What each platform needs" is under Setup, "Not in v1" is Limits, "Run the sample
    first" is Sample.
  - `sheets` and `regions`: the attribute's property table is under Reference; in `sheets`, "Opening a sheet"
    follows "Declaring a sheet page".
  - `settings-package`: Options is under Reference, "What stays the app's" under Limits.
  - `loading-states`: "Implementation notes" is Background, the Showcase sentence is Sample.
  - The `---` rules between sections are gone; the template has none.

### Lost text, justified

`--lost-text origin/master` says "nothing lost" for ten pages. The two exceptions:

- `key-focus.md`: the link text "What is not there" became "Limits", as the section did.
- `links.md`: the sentence "See also Push notifications, Widgets, …" became a list of the same five links.

### Every page

68 feature pages get the template; 13 keep a shape of their own.

| Page | Kind | Why, or where it stands |
|---|---|---|
| `agent-skills.md` | Own shape | A list: the skills that ship with the repository |
| `ai-assets.md` | Feature page | Pending, group 1 |
| `ai-client.md` | Feature page | Pending, group 1 |
| `ai-server.md` | Feature page | Pending, group 2 |
| `animated-label.md` | Feature page | Pending, group 3 |
| `app-release.md` | Own shape | A process: releasing an app from its repository |
| `authentication-server.md` | Feature page | Pending, group 2 |
| `authentication.md` | Feature page | Pending, group 3 |
| `avatars.md` | Feature page | Pending, group 3 |
| `background-tasks.md` | Feature page | Pending, group 3 |
| `barcodes.md` | Feature page | Pending, group 3 |
| `biometrics.md` | Feature page | Pending, group 1 |
| `buttons.md` | Feature page | Moved in the first batch |
| `calendar.md` | Feature page | Pending, group 2 |
| `charts.md` | Feature page | Moved in the first batch |
| `chat.md` | Feature page | Pending, group 2 |
| `code-field.md` | Feature page | Pending, group 1 |
| `color-swatches.md` | Feature page | Pending, group 3 |
| `control-conventions.md` | Own shape | A convention: names and behaviour for every control |
| `custom-transitions.md` | Feature page | Pending, group 3 |
| `data-grid.md` | Feature page | Pending, group 1 |
| `design-tokens.md` | Feature page | Pending, group 1 |
| `getting-started.md` | Own shape | A tutorial: the steps of a first app, in order |
| `glass-buttons.md` | Feature page | Pending, group 3 |
| `guards.md` | Feature page | Pending, group 1 |
| `haptics.md` | Feature page | Pending, group 3 |
| `hero-collection-view.md` | Feature page | Pending, group 3 |
| `highlight.md` | Feature page | Pending, group 1 |
| `images.md` | Feature page | Pending, group 2 |
| `key-focus.md` | Feature page | Moved in the first batch |
| `layouts.md` | Feature page | Pending, group 3 |
| `lightbox.md` | Feature page | Pending, group 2 |
| `links.md` | Feature page | Moved in the first batch |
| `loading-states.md` | Feature page | Moved in the first batch |
| `macos-options.md` | Feature page | Pending, group 3 |
| `markdown.md` | Feature page | Pending, group 2 |
| `materials.md` | Feature page | Pending, group 1 |
| `menus.md` | Feature page | Pending, group 1 |
| `mesh-background.md` | Feature page | Pending, group 3 |
| `messaging.md` | Feature page | Pending, group 2 |
| `motion.md` | Feature page | Pending, group 2 |
| `navigation-parameters.md` | Feature page | Pending, group 2 |
| `navigation-results.md` | Feature page | Pending, group 3 |
| `packages.md` | Own shape | A list: every package, generated in part from the project files |
| `page-actions.md` | Feature page | Pending, group 2 |
| `page-pattern.md` | Feature page | Pending, group 2 |
| `page-template.md` | Own shape | A convention: the shape of a wiki page |
| `pickers.md` | Feature page | Pending, group 1 |
| `purchases-stores.md` | Own shape | A process: the store accounts and products behind purchases |
| `purchases.md` | Feature page | Pending, group 3 |
| `push-notifications-server.md` | Feature page | Pending, group 2 |
| `push-notifications.md` | Feature page | Moved in the first batch |
| `reference-app.md` | Own shape | A tutorial: one app walked through page by page |
| `regions.md` | Feature page | Moved in the first batch |
| `releasing.md` | Own shape | A process: releasing the Spine packages |
| `reorder.md` | Feature page | Pending, group 2 |
| `rows.md` | Feature page | Moved in the first batch |
| `search.md` | Feature page | Moved in the first batch |
| `searchable-items.md` | Feature page | Pending, group 1 |
| `segmented-control.md` | Feature page | Pending, group 2 |
| `server-azure-functions.md` | Feature page | Pending, group 3 |
| `settings-package.md` | Feature page | Moved in the first batch |
| `settings-pages.md` | Own shape | A convention: how a settings page is laid out |
| `sheets.md` | Feature page | Moved in the first batch |
| `shimmer.md` | Feature page | Pending, group 2 |
| `shortcuts.md` | Feature page | Pending, group 1 |
| `small-helpers.md` | Feature page | Moved in the first batch |
| `speech.md` | Feature page | Pending, group 1 |
| `strings.md` | Feature page | Pending, group 2 |
| `svg.md` | Feature page | Pending, group 2 |
| `tab-host.md` | Feature page | Pending, group 1 |
| `theming.md` | Feature page | Pending, group 3 |
| `transitions.md` | Feature page | Pending, group 3 |
| `tv-apps.md` | Own shape | A guide to one kind of app, with what is not in Spine yet |
| `typography.md` | Feature page | Pending, group 2 |
| `upgrading.md` | Own shape | A list per release: what an app can delete |
| `versioning.md` | Own shape | A process: how an app and the packages get their version |
| `voice.md` | Feature page | Pending, group 3 |
| `widget-layout-files.md` | Feature page | Pending, group 3 |
| `widgets.md` | Feature page | Pending, group 1 |
| `windows-options.md` | Feature page | Pending, group 1 |

Unsure, and kept in their own shape: `versioning.md` (it has a package, but the page is the procedure),
`tv-apps.md` (a guide to a kind of app, with a table of what is not in Spine yet), `purchases-stores.md` (the
store's side of purchases, done in two web consoles). Unsure, and counted as feature pages: `page-pattern.md`,
`navigation-parameters.md` and `navigation-results.md` (step by step, but about one feature each),
`macos-options.md` and `windows-options.md` (one platform's options and pitfalls), `design-tokens.md` (mostly
tables).

The pages with a shape of their own were not touched. None of them uses an old name for See also, and where one
has a See also it is already last.

## Decisions

- **Task sections keep their headings.** The template names the fixed sections; a task section is named for what
  the reader does or reaches for, which the pages' own headings already are. Renaming them all to one pattern
  would break anchors and rewrite text for nothing.
- **Background is an eighth section**, between the tasks and Reference. The decision's list has no place for
  "How it works" and "Implementation notes", which about twenty pages have, and nothing may be dropped.
- **Only Platforms is required.** Truth per platform is the point of the step (E7 made it visible in code); a
  page with nothing to set up or no sample leaves those sections out.
- **A page is templated unless listed.** `ci/wiki-pages.json` names the exceptions, so a new page is checked
  without anyone remembering to add it.
- **Headings are not compared by `--lost-text`**: they are what a move renames. Links to them are checked instead.
- **The check runs in `ci/test-all.sh`**, so a broken link or a page out of order stops a release as a failing
  test does.
- **Editors do not edit each other's files.** A link from another file to a renamed heading is written to a
  list, and one pass applies them, since three editors work in one checkout without git.

## The rest of the pages (2026-12-10)

- The remaining 56 feature pages moved to the template by three editors working on separate lists, each page
  checked with `ci/wiki-check.py --page` and `--lost-text origin/master`. Text that no longer appears word for
  word is listed per page in the editors' notes: link texts that followed a renamed section ("Availability" →
  "Platforms"), "see below" turned into a link when its table moved to Reference, a "See …" sentence turned into
  a See also list, and one "None." under an old Registration heading that would have read as "no package".
- `packages.md`: five links to `#availability` / `#platform-behavior` now point at `#platforms`.
- `ci/wiki-pages.json`: `pending` is empty, so every page not listed under `own_shape` is checked.
- `layouts.md` said a bindable layout reorders on "iOS and Mac Catalyst for now"; the code and `reorder.md` say
  iOS, Mac Catalyst and Windows (`Reorder.IsSupportedOnLayouts`). Corrected.
- New Platforms sections were written from the pages' own statements, the packages' target frameworks and
  `IsSupported` in the code, not from runs. Pages that name Windows on that basis alone: `page-pattern.md`,
  `strings.md`, `navigation-parameters.md`, `navigation-results.md`, `chat.md`, `markdown.md`, `page-actions.md`,
  `purchases.md`, `code-field.md`, `menus.md`, `guards.md`, `design-tokens.md`, `ai-client.md`,
  `custom-transitions.md`, `layouts.md`. Pages that say outright what was not run: `authentication.md`,
  `server-azure-functions.md`, `theming.md`, `push-notifications-server.md`.
