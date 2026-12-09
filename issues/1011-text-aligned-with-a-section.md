# Issue #1011 — Loose text lines up with a section's header and footer (B6)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1011
**Branch:** issue/1011-text-aligned-with-a-section
**Status:** Completed

Step B6 of `docs/plans/out-of-the-box.md`.

## Plan

Decided 2026-12-09: only the alignment. Text between sections takes the section's text inset without a
hand-written `Margin="16,0"`, and the inset is a public value. No note or error line on the section, no notice
control and no colour (the parked step D4).

1. An attached property on `SpineSection` for any view, and the inset as a static value.
2. The Showcase's six notes with `Margin="16,0"` use it; a before and after screenshot of one page are compared
   pixel by pixel.
3. Docs: `rows.md`, `control-conventions.md`, `upgrading.md`, the plan.

## Changes

- `SpineSection.TextInset` (attached, `bool`): sets the view's left and right margin to the section's text inset
  and keeps its top and bottom margin. A `Margin` set afterwards, by a later attribute or a style, gets its sides
  put back; the inset is read again after a theme change, when the style options are resolved anew.
- `SpineSection.DefaultTextInset` (static `double`): `TextInset` of the app-wide `DefaultSpineSectionStyleOptions`,
  or the platform's (16; 12 on the Mac; 1 on Windows).
- Showcase: the four notes of the Rows page and the two of the growing-content page have
  `SpineSection.TextInset="True"` in place of `Margin="16,0"`.
- Docs: "Text between sections" in `docs/wiki/rows.md`, a line under "Sizes and times" in
  `docs/wiki/control-conventions.md`, a line in `docs/wiki/upgrading.md`, the plan.

## Seen

iPhone 17 Pro simulator (iOS 26.4), light mode, the growing-content page with its two notes above the first
section: the screenshot after the change is the screenshot before it, pixel for pixel, below the status bar's
clock. The Rows page's top differs only in a rolling detail text caught at another moment; its notes are below the
fold and were not compared. The Showcase builds for iOS, Android and Mac Catalyst. The Mac's 12 and Windows' 1 were
not looked at.

## Decisions

- **An attached property, named for what it gives.** `SpineSection.TextInset="True"` reads as
  `SafeArea.PageMargin="True"` does: the owner and the thing the view gets. A verb (`AlignText`) is not among the
  conventions' boolean forms. A named label style was ruled out by the decision's reason: a label has one `Style`,
  and the app's own would lose to it or win over it.
- **The margin, not the padding.** `Margin` exists on every view, so the property works on a label, a button or a
  layout; the section's own header gets the same number as a label's padding, which puts the text at the same
  place.
- **The app-wide inset only.** The property does not look for a neighbouring section with `StyleOptions` of its
  own: which neighbour would be a guess, and none of the apps that were read sets `TextInset` on one section.
- **No unit test.** The Rows package has no test project and the control tests do not reference it; the proof is
  the pixel comparison.
