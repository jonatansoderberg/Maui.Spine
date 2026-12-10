# The shape of a wiki page

Every page about a feature (a control, a service, a package, an attribute) has the same sections in the same order, so a reader who knows one page finds the platform support, the setup and the property tables of any other in the same place. `ci/wiki-check.py` checks it.

Pages that are not about a feature keep a shape of their own: a process (`releasing.md`), a convention (`control-conventions.md`, this page), a list (`packages.md`, `upgrading.md`) or a tutorial (`getting-started.md`). `ci/wiki-pages.json` lists them, each with its reason.

## The sections

| Order | Section | Holds |
|---|---|---|
| 1 | The opening, without a heading | `# Title`, then in a few lines what the feature is for and which package it is in. Pictures. A first example when it is short |
| 2 | `## Platforms` | What works where. Required |
| 3 | `## Setup` | What an app does once before it can use the feature |
| 4 | Task sections | One section per thing the reader wants to do, under the page's own headings |
| 5 | `## Background` | How it works inside, and why, for the reader who needs to know |
| 6 | `## Reference` | Tables: properties, options, attributes, attached properties, keys |
| 7 | `## Limits` | What it does not do, known faults, and what has not been verified |
| 8 | `## Sample` | Where the Showcase shows it |
| 9 | `## See also` | Links to the pages a reader goes to next |

Only Platforms is required. **A section the page has nothing for is left out, not left empty.** The fixed sections have exactly these names: not Registration, Installation, Availability, Platform notes, Properties, Property reference, Options, How it works, Implementation notes, Known limitations, Not in v1, Not yet, Related or In the Showcase.

### Platforms

One line when the answer is the same everywhere:

```markdown
## Platforms

iOS, Android, Mac Catalyst and Windows.
```

A table when it differs, with the member that answers the question in code where there is one ([Feature availability](packages.md#feature-availability)):

```markdown
## Platforms

| Platform | Status |
|---|---|
| iOS, Mac Catalyst | Supported |
| Android | Supported from API 26; `Haptics.IsSupported` is `false` below |
| Windows | Compiles; does nothing (`IsSupported` is `false`) |
```

It tells the truth, also about what was tried: "built in CI, not run on a device" is a status. A server package says what it runs on (`net10.0`, any host that runs ASP.NET Core). A few lines on how the platforms differ belong here; a long account per platform is a task section or goes under Background, and Platforms links to it.

### Setup

The package to reference, the call in `MauiProgram`, project-file entries, permissions, entitlements, and what a server needs. In the order the app does them. A feature of the main package that needs nothing says so in the opening and has no Setup section.

### Task sections

Named for what the reader wants to do or for the thing they reach for ("Opening a sheet", "A page takes keys", `SpineRow`), in the order a new app meets them: the common case first, the special cases after it. A name that says nothing (Usage, Overview, Notes, Tips) is replaced by what the section holds when no link depends on it; an overview joins the opening.

### Background

How it is drawn, how it works per platform, what was measured, why it is built this way. Each as a `###` sub-section when there is more than one.

### Reference

The tables a reader looks things up in, each as a `###` sub-section named for the type or the kind (`### SpineRow`, `### Style options`, `### Attribute properties`). A table that explains one task and is short stays with its task; a table of everything goes here.

### Limits

What the feature does not do, what is not built yet, known faults with their issue numbers, and what was not verified on which platform.

### Sample

The Showcase page by its name and its folder under `samples/MauiSpineSampleApp/Pages`, and in a line what it shows.

### See also

A list of links, with a few words on what is there where the title does not say it. No prose.

## A skeleton

```markdown
# Feature name

What it is for, in two or three lines. In `Plugin.Maui.Spine.Package`.

## Platforms

iOS, Android, Mac Catalyst and Windows.

## Setup

## The first thing a reader does

## The next thing

## Background

## Reference

### TypeName

## Limits

## Sample

## See also
```

## Moving a page to the template

The text moves; it is not rewritten. What is new on a moved page is its Platforms section, a heading here and there, and a sentence where two moved pieces need joining.

- **Nothing is dropped.** Text that fits no fixed section goes to the nearest task section, or under Background.
- **Code samples stay byte for byte.**
- **Links keep working.** A renamed heading changes its anchor: keep the heading where other pages, the READMEs or the skills link to it, or update every link. The checker finds them.
- **Platforms is written from what is known**: the page's own statements, the package's frameworks in [Packages](packages.md#target-frameworks), `IsSupported` in the code. Not from a guess; "not verified on Windows" is an answer.

```bash
python3 ci/wiki-check.py --page docs/wiki/x.md        # the template's order, empty sections, the page's links
python3 ci/wiki-check.py --lost-text origin/master docs/wiki/x.md   # what the page said before and says nowhere now
python3 ci/wiki-check.py                               # every link and anchor, and every templated page
```

`--lost-text` compares code blocks byte for byte and prose sentence by sentence, wherever in the page they went. What it lists is either put back or explained in the issue's changelog (a sentence that was split to join two pieces, a duplicate that was merged).
