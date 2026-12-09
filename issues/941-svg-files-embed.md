# Issue #941 — The app's SVG files in Resources/Svg embed by themselves

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/941
**Branch:** issue/941-svg-files-embed
**Status:** Completed

## Plan

Step A7 of `docs/plans/out-of-the-box.md` (#924). Every app has `<EmbeddedResource Include="Resources\Svg\*.svg" />`
in its project file. The Svg package's build targets add the files instead, the way the core package adds the string
documents (#920).

## Changes

- `build/Plugin.Maui.Spine.Svg.targets`: `Resources\Svg\**\*.svg` becomes `EmbeddedResource`, except files the project
  already embeds. `SpineEmbedSvg=false` turns it off.
- `docs/wiki/svg.md`, "Adding SVG assets": the folder is enough; an entry is only for SVG files elsewhere.

## Decisions

- **Only `Resources\Svg`**, not every SVG under `Resources` as the plan first said: the app icon, the splash screen
  and `MauiImage` files are SVGs too and must not end up in the assembly.
- **In the Svg package, not the core**: an app that uses `Plugin.Maui.Spine.Svg` without Spine gets it too, and the
  package already ships build targets (`AppIcons`).
- **The Showcase keeps its own entry for now.** It references the packages as projects and imports their targets by
  hand; removing the entry and importing this one touches lines #920 rewrites. The entry is harmless next to the
  default (see below), and goes when #920 is in.
- **The `EnableSvg` part of A7 is in #925**, which corrects `svg.md` and the READMEs.

## Verification

With the Svg targets imported into the Showcase (not committed), `net11.0-ios`, counting the SVG resources in the
built assembly:

- the default alone, without the project's own entry: 5 of 5 files embedded, `AppIcons` generated for them;
- `-p:SpineEmbedSvg=false`: none;
- the project's own entry together with the default: 5, no duplicate.

Not checked: an app that gets the targets from the NuGet package, Windows.

## Follow-up

**Done in #981** (`issues/981-merged-pr-followups.md`), after the other PRs merged. The list is kept as it was written.

- `packages.md` gets the Svg package's build-asset row from #925; it should mention the embedding once both are in.
- The Showcase's entry (see Decisions).
