# Issue #949 — A command for the selection of SegmentedControl, TopTabs and Calendar

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/949
**Branch:** issue/949-selection-commands
**Status:** Completed

## Plan

Step E5 of `docs/plans/out-of-the-box.md` (#924). A view model gets a command for the three selections that had
none, named after the event beside it.

## Changes

- `SegmentedControl.SelectionChangedCommand` and `TopTabs.SelectionChangedCommand`: run when `SelectedIndex` changes,
  with the new index (`int`) as the parameter, right after the `SelectionChanged` event.
- `Calendar.DateSelected` (event, `DateChangedEventArgs` with the old and the new date) and
  `Calendar.DateSelectedCommand` (the new date as the parameter).
- `segmented-control.md` and `calendar.md`.

## Decisions

- **The command follows the event: a tap or a change from code.** One rule for the event and the command. A view
  model that sets the bound index or date itself gets the command too; it already knows, and a guard there is one
  line. A tap-only command would differ from the event beside it.
- **Names:** `SelectionChangedCommand` as on MAUI's `CollectionView`; `DateSelected` as on MAUI's `DatePicker`, with
  MAUI's own `DateChangedEventArgs`. `DateTime.MinValue` stays the calendar's "no selection" in both.
- **The parameter is the new value**, not the event args, so `[RelayCommand] void RangePicked(int index)` binds
  without a converter.
- **No tap on the day that is already selected.** `SelectedDate` does not change, so nothing is raised. An app that
  opens a day on every tap needs a `DayTapped`; none of the apps does today.

## Verification

- The core and Calendar built for iOS and Android.
- **Not run**: the Showcase has no page that uses the commands yet (its pages are rewritten in #936), and there are
  no unit tests for these controls.
