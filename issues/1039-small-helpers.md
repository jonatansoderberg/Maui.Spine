# Issue #1039 — Small helpers: IsDesktop, a clock-aligned Poll, a typed setting, and XAML expressions in place of converters (D9)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1039
**Branch:** issue/1039-small-helpers
**Status:** Completed

## Plan

Step D9 of `docs/plans/out-of-the-box.md`. Decided: no converters (MAUI 11's XAML expressions cover negation, null and text checks), a public "on a desktop" fact, a `Poll` that follows the clock, and a small typed setting over `Preferences` with no generator, migration or file store. The rule for all four: use what .NET and MAUI already have, and add only what is general.

- Wiki: one page, `small-helpers.md`, with the expressions (what was verified against MAUI 11.0.10), `IsDesktop`, the clock poll and `Setting<T>`.
- `PlatformValue.IsDesktop`; rename the internal Windows-only `IsDesktop()`; say what `ForDesktop` means.
- `ViewModelBase.Poll(ClockBoundary, work, TimeProvider?)`, tests with a fake time provider.
- `Setting<T>` in `Plugin.Maui.Spine.Core`, tests with a fake store.
- Showcase: a clock and a switch row on the Page lifetime sample.

## Changes

- `Core/PlatformValue.cs` (Core package): `IsDesktop` (`OperatingSystem.IsMacCatalyst() || OperatingSystem.IsWindows()`). The documentation of both `ForDesktop` members says they follow `DeviceInfo.Idiom`, where a Mac app scaled to match iPad is a tablet.
- `Core/SpineOptions.cs`: the private `IsDesktop()` of `NavigableDefaults` is `IsWindowsDesktop()`. No behaviour changed.
- `Core/ClockBoundary.cs`: the enum (`Second`, `Minute`, `Hour`, `Day`) and the internal `ClockBoundaries`: the next boundary on a zone's clock, and a wait for it through a `TimeProvider`, taken a minute at a time so a clock set by hand or a new zone is seen.
- `Core/PollLoop.cs`: the loop that was `ViewModelBase`'s private `PollRegistration`, moved out so the tests reach it, now with an interval or a boundary and a `TimeProvider`.
- `Core/ViewModelBase.cs`: `Poll(ClockBoundary boundary, Func<CancellationToken, Task> work, TimeProvider? timeProvider = null)`.
- `Core/Setting.cs` and `Setting.Preferences.cs` (Core package): `Setting<T>` with `Key`, `DefaultValue`, `Value`, `IsSet`, `Reset()`, `ValueChanged` and `INotifyPropertyChanged`. The public constructor takes an optional `IPreferences`.
- Tests: `ClockBoundaryTests` (twelve: the boundaries, a zone 45 minutes off, the 23-hour and the 25-hour day, a midnight that daylight saving skips, a poll on the minute, stop and start, a day poll across a daylight saving change, a clock set forward, work that throws, the interval poll) and `SettingTests` (nine). `Microsoft.Extensions.TimeProvider.Testing` in the Core tests.
- Showcase: "On the clock" on the Page lifetime page: a clock from `Poll(ClockBoundary.Second, …)` and a "Show seconds" switch row bound to a `Setting<bool>`.
- Docs: `small-helpers.md`, `regions.md` (the table of work that lives with the page), `upgrading.md`, `getting-started.md`, the README, the plan.

## Decisions

- **The setting is bound through a property of the view model** (`{Binding ShowSeconds.Value}`), not `Source={x:Static …}`: a compiled binding follows `x:DataType`, and a generic type has no tidy `x:DataType` of its own.
- **One instance per key announces its own changes.** Watching the platform's store for changes from elsewhere would need a listener per platform for something an app does not do: it has one object per setting.
- **An enum is stored by name**, so reordering the members does not change what is stored, and a name that is gone reads as the default.
- **Types the preferences cannot store throw in the constructor**, not at the first write. JSON for larger values would be the file store that was decided against.
- **`Setting<T>` sits in the Core package**, next to `PlatformValue`: it needs MAUI's `IPreferences` and nothing of Spine, and a control package may want one.
- **The clock poll runs once more after a pause**, as `Poll` does: the label is right the moment the page is back, and the next run is on the boundary.
- **The wait is taken a minute at a time.** `Task.Delay` counts elapsed time, so a wait for midnight would not notice a clock set by hand or a flight to another zone. A minute bounds how late that is seen and costs a wake-up a minute at most, only while the page shows.
- **`ForDesktop` keeps its meaning.** Changing the idiom chain to count every Mac app as a desktop would change the look of apps that rely on tablet values on the Mac; the documentation now says which is which, and `IsDesktop` is the platform fact.
- **Windows was not built or run here.**
