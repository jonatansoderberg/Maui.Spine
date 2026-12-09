# Issue #981 — Follow-ups the merged out-of-the-box pull requests left to each other

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/981
**Branch:** issue/981-merged-pr-followups
**Status:** Completed

Part of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`).

## Plan

Twenty-two pull requests of the plan were open at once. Where two changed the same lines of a wiki page or a
Showcase file, one of them left the lines alone and wrote the edit in its changelog. All are merged, so each note
is checked against `master` and done here. Sources: `issues/959-grey-row-icons.md`, `issues/961-platform-defaults.md`,
`issues/963-color-swatches.md`, `issues/965-mac-hover-glass.md`, `issues/951-dead-api.md`,
`issues/941-svg-files-embed.md`. None of the notes had been done by another PR.

## Changes

From #959 (grey row icons):

- The Showcase's Settings page names no `IconBackground` any more: its six rows have grey glyphs.
- `docs/wiki/rows.md`: the `IconBackground` row says that `null` is no badge and a colour is for the few rows with
  one of their own; the Styling paragraph says icon and chevron in the system grey and no longer "24 dp icons"; the
  page example has no `IconBackground`.
- `CLAUDE.md`: settings pages have "grey icons without a colour of their own".

From #961 (platform defaults):

- `docs/wiki/regions.md`: the platform defaults table has a row per platform (`Center` on iOS; `Left` on Android,
  Mac Catalyst and Windows); "The title's style" gives the platform typography the title has without a
  `HeaderBarTitle` style.
- The Showcase's `MauiProgram.cs` no longer sets `RegionDefaults.TitleAlignment`, so its title follows the default
  (leading on the Mac, as on Android and Windows), nor `Windows.PersistWindowPosition` and `Windows.IsMaximizable`,
  which repeated the defaults.

From #963 (`ColorSwatches`):

- `ColorSwatches.SelectionCommandTrigger` (`UserOnly` by default, `AnyChange` runs the command for a change from a
  binding or code too), as `SegmentedControl`, `TopTabs` and `Calendar` have it; a row in `color-swatches.md`.
- The Colours example of the Showcase's Rows page is a `ColorWell` row over `ColorSwatches`, both bound to the same
  colour; `RowsSwatch`, `SwatchPadding` and `MarkSwatch` are gone from the view model.
- `rows.md` ("Swatches and chips in a section") and `pickers.md` (Sample) say so; the Rows package description
  names `ColorSwatches`.

From #965 (hover glass on the Mac):

- `regions.md`: the `HeaderBarGlass` row gives the Mac's default (`Transient`) and "pressed or under a pointer".
- `page-actions.md`: the `Transient` paragraph says the same.

From #951 and #941:

- `regions.md`: the swipe-back sentence says "the region", not the internal type `NavigationRegion`.
- `packages.md`: the Svg package's build-asset row names the embedding of `Resources\Svg`.
- The Showcase imports the Svg package's targets and has no `EmbeddedResource` entry of its own for
  `Resources\Svg`, so the Showcase exercises the default, and gets `AppIcons`.

Left over from #979: three places that still said "core" for the main package (`rows.md`, the `spine-controls`
skill, the framework table in `packages.md`, which also still said "Base").

## Decisions

- **`tab-host.md`'s "How it works (internals)" keeps the internal type names.** The section is labelled as internals
  and describes what the types do; #951's note was about pages that present them as API.
- **The Showcase's Svg targets are imported in its own project file,** not in `samples/Directory.Build.targets`:
  the other samples would get `AppIcons` and the embedding too, unasked.

## Checked

- `Plugin.Maui.Spine.Controls.Rows` builds for `net10.0-ios`, `net10.0-android`, `net10.0-maccatalyst`; the
  Showcase for `net11.0-ios` (`SpineAppIcons.g.cs` is written).
- iPhone 17 Pro simulator, iOS 26.4, dark: the Settings page shows six grey glyphs and no badge; the Rows page's
  Colours example shows the row with its well over ten discs starting at the title's edge, orange ringed; a tap on
  green moves the ring and the well follows.
- Not seen: the Mac's title now leading in the Showcase (the Mac build was not run for this PR; the default itself
  was seen on the Mac in #961), `SelectionCommandTrigger="AnyChange"` (no sample uses it), Android, Windows. No
  Windows-conditioned code changed; the two removed `options.Windows` lines repeated defaults.
