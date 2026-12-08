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

## Decisions

- The apps were read, not changed. Each clean-up follows the Spine release that makes it possible.
- A step is in the plan when at least two apps do the same thing by hand, or when Spine's docs tell every app to
  paste it.
- Defaults that change how an existing app looks stay proposals until they have been seen on a device.
