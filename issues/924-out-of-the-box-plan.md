# Issue #924 — Out of the box: lift what the apps repeat into Spine (roadmap)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/924
**Branch:** issue/924-out-of-the-box-plan
**Status:** In Progress

## Plan

Nine apps built on Spine were read for what they override, work around or copy, and the core API, the control
packages, the service packages, the wiki and the Showcase were read for uniformity. The result is the living plan
`docs/plans/out-of-the-box.md`. This issue is the roadmap; each step gets an issue of its own when it is built.

## Changes

- `docs/plans/out-of-the-box.md`: the plan, with evidence per app, the proposed change in Spine, a status per step,
  decisions, open questions, the verification backlog and what the apps can delete afterwards.
- `CLAUDE.md`: the plan listed under Active Plans.
- Statuses after the first night: A3 to A5 (#934), B2 (#930), D1 (#929), H1 and part of H2 (#936) in review; step B7
  added for #937; what was seen on the iOS simulator and what is left to verify; three decisions and three open
  questions more.
- Later the same night: B1 and B5 (#939), A7 (#941), E8 (#943), E9 (#945), the first half of C8 (#947) and E5
  (#949) in review; open question 14.
- The morning after: E6 (#951), E2 with G5 and G6 (#953) and H3 (#955) in review, so no step is left "Ready"; open
  questions 15 to 17; the upgrading page takes over the "what the apps can delete" rows as steps merge.
- Decided the same morning: `Icon` is the name for an SVG file name on new API. The question left the open list
  (sixteen remain) and the renames of `Svg` joined E3.
- The open questions were put to the owner one at a time, with the alternatives drawn where a picture helped. All
  but one were answered; the answers are under "Decisions" in the plan and the steps they unlock say "Ready".
- Three of the answers were built the same day: grey row icons (#959), the selection command's trigger (in #949)
  and the internal host types (in #951). `Icon` for `Svg` is #957.
- C1 and C2 built and seen on three platforms (#961). The Windows part of C2 was corrected: the first question
  showed today's Windows wrongly; asked again, the title bar stays. The last open question (`DayTapped`) was
  answered, and the owner named HD's colour discs as the standard picker (D2).
- The colour discs built as `ColorSwatches` (#963) and `DayTapped` added to #949. The owner asked for glass under the
  pointer on the Mac's title bar buttons, and then for a press that grows relative to the button's size (#965).

## Decisions

- The apps were read, not changed. Each clean-up follows the Spine release that makes it possible.
- A step is in the plan when at least two apps do the same thing by hand, or when Spine's docs tell every app to
  paste it.
- Defaults that change how an existing app looks stay proposals until they have been seen on a device.
