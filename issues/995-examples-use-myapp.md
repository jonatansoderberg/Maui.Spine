# Issue #995 — Examples in the docs use MyApp and com.example.myapp, not a real app's name

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/995
**Branch:** issue/995-examples-use-myapp
**Status:** Completed

The rest of step G1 of `docs/plans/out-of-the-box.md` (#924).

## Plan

- Search `docs/wiki`, the READMEs (root and per package), `.claude/skills`, `CLAUDE.md` and the source under `src/` for the names of the apps in the plan's legend and for the owner's domain.
- An example (a bundle id, a namespace, a title, a queue prefix) becomes `MyApp` / `com.example.myapp`. A sentence that cites an app as evidence says "one of the apps".
- `docs/plans`, `docs/proposals` and `issues/` stay: they are the record.

## Changes

- `docs/wiki`: `ai-server`, `biometrics`, `purchases`, `purchases-stores`, `push-notifications`, `push-notifications-server`, `regions`, `settings-pages`, `tab-host`, `tv-apps`, `voice`, `widgets`, `widget-layout-files`.
- XML doc comments and one code comment: `W` (`W.Text("MyApp")`), `AzureStorageMessagingOptions` (`myapp-`), `SpineRow`.
- The READMEs, the skills and `CLAUDE.md` had none.

## Decisions

- **Left as they are, since they are identifiers:** the layout files' XML namespace (`https://schemas.cosmomedia.se/spine/layout`, a constant in the generator that every layout file carries), the Showcase's and the avatar lab's bundle ids, the repository's URL, and the nuget.org user in `releasing.md` (the release workflow's own setting).
- **`glucose` stays as a subject** in examples and class names (`GlucoseActivityLayout`, "glucose over its target range"): it is a kind of data, not an app's name. Only the namespace in front of it changed.
- **Screenshots of real apps stay**; their captions no longer name the app.
- **The TV page keeps what was learned and drops whose it was.** File names in the app's own repository are named as "a script of the app's own".
- **`docs/proposals` was not touched**: like the plans, it is a dated record of a decision.

## Checked

- A search for the nine app names of the legend and the domain in the searched paths finds only the identifiers listed above.
- Built: `Plugin.Maui.Spine.Common`, `Plugin.Maui.Spine.Server.Messaging.AzureStorage`, and `Plugin.Maui.Spine.Controls.Rows` for `net10.0-ios`, `net10.0-android` and `net10.0-maccatalyst` (comments only changed).
- Nothing to run or look at: no behaviour changed.
