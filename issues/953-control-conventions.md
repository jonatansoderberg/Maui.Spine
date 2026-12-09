# Issue #953 — Docs: control conventions, a Layouts page and what an app can delete

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/953
**Branch:** issue/953-control-conventions (on `issue/925-docs-in-line-with-code`, #933)
**Status:** Completed

Steps E2, G5 and G6 of `docs/plans/out-of-the-box.md` (roadmap #924).

## Plan

1. Survey what the controls call the same things today: every bindable and public property in `src/`, grouped by text, icon, colour, state, selection, command, unit and options type.
2. Write `docs/wiki/control-conventions.md`: one name per kind for new API, and the controls that differ today listed per section.
3. Write `docs/wiki/layouts.md` for `MasonryLayout` and `WrapLayout`, which had no page of their own.
4. Link both from the README, and the convention from `CLAUDE.md`.
5. Write `docs/wiki/upgrading.md`: what an app can delete after an upgrade, kept per release (G6).

## Changes

- `docs/wiki/control-conventions.md`: text (`Text`, `Title`, `Detail`, `Value`, `Header`, `Footer`), icons (`Icon`, `IconSource`), colours (`…Color`, `null` from the theme, `AppThemeBinding`, `X` and `DarkX` where no binding can be written), state (`IsLoading`, `IsBusy`, `IsActive`; `Is…`, `Show…`, `Can…`), selection (property, event, command), commands and events, sizes and times, options types, what every control does unasked, and what comes with a new control.
- `docs/wiki/layouts.md`: both layouts with an example, a property table and notes; the Reorder and Rows pages link to it, and the Reorder page's example lost its `layouts:` prefix (the other pages write Spine's types without one).
- `README.md`: a row for each page in the documentation table.
- `CLAUDE.md`: a line under Code Standards that points to the conventions page, and one for the upgrading page.
- `docs/wiki/upgrading.md`: how the page is kept (a line per pull request under "Next release", the version at a release), and what released Spine already replaces in the apps: loading flags, theme and accent storage, entry rows, haptics, action sheets, tap feedback, code boxes. `releasing.md` has the step; the README has a row.

## Decisions

- The page describes rules for new API and lists today's exceptions; it renames nothing. Renames are step E3 of the plan and wait for a decision.
- Where the controls disagree, the rule took the name most controls already have or MAUI's own: `Icon` over `Svg` (five types against three; it names the role, not the format), `Show…` over `Shows…` (twenty against one), `TimeSpan` over `…Ms`, `…Options` over `…Config` (85 against 6).
- `Icon` against `Svg` is the one rule that goes against the most used API (`[PageAction(Svg = …)]` is in every app). Asked and decided 2026-12-09: `Icon` is the rule. The page lists every `Svg` property as today's exception, the menu types included; their renames are in the plan's step E3.
- Selection follows #950: the event and the command run for a change by the user or from code.
- Based on #933 rather than on master: #933 rewrites the README table and the Rows, Reorder and Regions pages, and already added the `HeaderBarTitle` style section and the link to the TV page that step G5 also asked for.
- The upgrading page lists only what is on master. The lines for the open pull requests of this plan stay in the plan's "What the apps can delete afterwards" table and move to the page as each one merges; a page that promised them now would be wrong if it merged first.
- "Prune `macos-options.md` as recipes become defaults" has nothing to prune yet: no recipe has become a default on master. The rule for it is on the upgrading page.
- Docs only; nothing built.
- The selection rule follows the owner's decision of 2026-12-09 (made in #949): the command runs for the user's picks, the event for every change with `IsUserInitiated`, and `SelectionCommandTrigger` widens the command. `SegmentedControl`, `TopTabs` and `Calendar` have it with #950; the other controls with a selection do not yet.
