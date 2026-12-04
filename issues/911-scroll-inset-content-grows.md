# Issue #911 — Apple: a ScrollView's bottom inset stays stale when its content grows but still fits the screen

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/911
**Branch:** issue/911-scroll-inset-content-grows
**Status:** Completed

## Plan
`ApplyScrollInset` (SafeAreaExtensions.Apple.cs) sets the bottom inset from the content's DesiredSize and runs on
`SafeArea.MapperKey` and `IScrollView.ContentSize`. MAUI keeps ContentSize at least the ScrollView's height, so content
that grows while it still fits does not re-run it. Re-run it when the ScrollView's content is measured anew.

## Changes
- `WatchContent` on the `IScrollView.Content` mapping: a `ContentWatch` per ScrollView (ConditionalWeakTable) follows the
  content's `MeasureInvalidated` and re-applies the inset on the next main-loop turn, once per burst; a new Content
  replaces the old subscription.
- Sample: Pages > "Content that grows" (`ScrollInset/GrowingContentPage`), a ScrollView whose sections are added with
  the header's plus.
- docs/wiki/regions.md: the range is worked out again when the content is measured.

## Decisions
- Measure invalidation rather than the content's SizeChanged: MAUI arranges the content at least as tall as the
  ScrollView, so its arranged size does not change in exactly the case that is broken.
- Found in HOME:Dash Connect's Device page (content 868 pt in an 874 pt ScrollView under a 116 pt header: inset
  `{116, 0, -116, 0}` instead of `{116, 0, 27.7, 0}`); the app has a workaround that can go once a release has this.
