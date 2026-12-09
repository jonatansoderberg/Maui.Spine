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
- `SelectionCommandTrigger` (`UserOnly`, the default, or `AnyChange`) on all three controls, one enum in
  `Plugin.Maui.Spine.Common`. The command runs for the user's own picks; `AnyChange` makes it run for a change
  from a binding or from code too.
- `IsUserInitiated` on `SegmentSelectedEventArgs` (the two-argument constructor stays and means "not the user") and
  on the calendar's new `DateSelectedEventArgs`, which replaces MAUI's `DateChangedEventArgs` on `DateSelected`.
- `Calendar.DayTapped` (event, `DayTappedEventArgs` with `Date`) and `Calendar.DayTappedCommand` (the date as the
  parameter): raised and run for every tap on a day that can be selected, the selected day too.

## Decisions

- **The command runs for the user's picks only, unless the control says `AnyChange`** (decided by the owner,
  2026-12-09; the first version of this PR ran it for every change). A view model that sets the bound index or
  date when a page loads does not get its own change back as a command, so a command that saves or reloads does
  not run at load. The event is raised for every change, as on master, and says who caused it.
- **What counts as the user:** whatever the person does to the control. For the segmented control that is the
  platform control's own change (a tap, the keyboard, VoiceOver or TalkBack, all through `OnUserSelected`); for the
  top tabs, a pick in their bar; for the calendar, a tap on a day. A binding, code, and a view model that answers
  a pick by setting another value are not. While the user's pick is being written, a change that a handler makes
  to the same control counts as the user's.
- **One enum, in Common**, so the calendar keeps it when it moves under a base package (plan step F2). The
  property is `SelectionCommandTrigger` on all three, also on the calendar where the command is
  `DateSelectedCommand`: a `CommandTrigger` would be unclear the day a control has a second command.
- **The calendar has its own event arguments.** MAUI's `DateChangedEventArgs` cannot carry the flag, and the event
  is new in this PR, so nothing breaks.
- **Names:** `SelectionChangedCommand` as on MAUI's `CollectionView`; `DateSelected` as on MAUI's `DatePicker`, with
  MAUI's own `DateChangedEventArgs`. `DateTime.MinValue` stays the calendar's "no selection" in both.
- **The parameter is the new value**, not the event args, so `[RelayCommand] void RangePicked(int index)` binds
  without a converter.
- **`DayTapped` for every tap, `DateSelected` for a changed value** (decided by the owner, 2026-12-09; the first
  version had no `DayTapped`). A tap on the day already selected does not change `SelectedDate`, so `DateSelected`
  stays silent and `DayTapped` is what an app that opens a day on every tap listens to.
- **`DayTapped` comes after the selection.** The tap writes `SelectedDate` first (so `DateSelected` and its command
  come first when the day is new), then raises `DayTapped`: a handler that reads `SelectedDate` finds the tapped
  day. A day that cannot be selected (outside `MinimumDate`/`MaximumDate`, or a trailing day when they are
  hidden) raises neither, so `DayTapped` never names a day the calendar would not select.
- **One way to pick a day today, the tap.** The calendar has one tap recognizer on its grid and no keyboard or
  D-pad handling; an assistive technology's activation arrives as that same tap. `OnDayTapped` is the one place,
  so a future key handler that calls it raises `DayTapped` too.
- **`DayTappedCommand` has no trigger setting:** only a person taps, so `SelectionCommandTrigger` does not apply.

## Verification

- The core and Calendar built for iOS and Android.
- Run on the iPhone 17 Pro simulator (iOS 26.4) with temporary logging in three Showcase pages, not committed:
  - Calendar: the date the page sets at load, and its Today and Clear buttons, raised the event with
    `IsUserInitiated` false and no command; a tap on a day raised it with true and ran the command.
  - Segmented control: a tap ran the command; "Next range" (code) raised the event only. Two controls bound to
    the same value: a tap in the first ran its command and, through the binding, the command of the second, which
    was set to `AnyChange`; a tap in the second did not run the first's.
  - Top tabs: a tap on a tab raised the event with `IsUserInitiated` true and ran the command.
- `DayTapped` and its command: Calendar built for iOS and Android; not run on a device or simulator.
- **No unit tests:** the test projects compile single source files without MAUI, and these controls are MAUI
  views. Android, Windows and the Mac were built (Android) or not run at all.
