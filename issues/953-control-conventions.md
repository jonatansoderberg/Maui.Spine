# Issue #953 — Docs: control conventions and a Layouts page

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/953
**Branch:** issue/953-control-conventions (on `issue/925-docs-in-line-with-code`, #933)
**Status:** Completed

Steps E2 and G5 of `docs/plans/out-of-the-box.md` (roadmap #924).

## Plan

1. Survey what the controls call the same things today: every bindable and public property in `src/`, grouped by text, icon, colour, state, selection, command, unit and options type.
2. Write `docs/wiki/control-conventions.md`: one name per kind for new API, and the controls that differ today listed per section.
3. Write `docs/wiki/layouts.md` for `MasonryLayout` and `WrapLayout`, which had no page of their own.
4. Link both from the README, and the convention from `CLAUDE.md`.

## Changes

- `docs/wiki/control-conventions.md`: text (`Text`, `Title`, `Detail`, `Value`, `Header`, `Footer`), icons (`Icon`, `IconSource`), colours (`…Color`, `null` from the theme, `AppThemeBinding`, `X` and `DarkX` where no binding can be written), state (`IsLoading`, `IsBusy`, `IsActive`; `Is…`, `Show…`, `Can…`), selection (property, event, command), commands and events, sizes and times, options types, what every control does unasked, and what comes with a new control.
- `docs/wiki/layouts.md`: both layouts with an example, a property table and notes; the Reorder and Rows pages link to it, and the Reorder page's example lost its `layouts:` prefix (the other pages write Spine's types without one).
- `README.md`: a row for each page in the documentation table.
- `CLAUDE.md`: a line under Code Standards that points to the conventions page.

## Decisions

- The page describes rules for new API and lists today's exceptions; it renames nothing. Renames are step E3 of the plan and wait for a decision.
- Where the controls disagree, the rule took the name most controls already have or MAUI's own: `Icon` over `Svg` (five types against three; it names the role, not the format), `Show…` over `Shows…` (twenty against one), `TimeSpan` over `…Ms`, `…Options` over `…Config` (85 against 6).
- `Icon` against `Svg` is the one rule that goes against the most used API (`[PageAction(Svg = …)]` is in every app), so it is in the plan's open questions.
- Selection follows #950: the event and the command run for a change by the user or from code.
- Based on #933 rather than on master: #933 rewrites the README table and the Rows, Reorder and Regions pages, and already added the `HeaderBarTitle` style section and the link to the TV page that step G5 also asked for.
- Docs only; nothing built.
