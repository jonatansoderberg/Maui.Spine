# Calendar

`Calendar` (package `Plugin.Maui.Spine.Controls.Calendar`) is a month calendar built from plain MAUI
views. Swipe or tap the arrows to change month; tap the title for the months of the year, and again
for the years of the decade. ISO 8601 week numbers run down the side, colours follow the app's
theme, and month and weekday names follow the culture.

## Platforms

Android, iOS, Mac Catalyst, Windows. On Mac Catalyst a click-drag swipes the month and wheel or
trackpad scrolling reaches the scroll view as usual. On Windows a mouse wheel scrolls the page as usual;
touch has not been verified there. MAUI's pan recognizer sets the element's manipulation mode on
Windows, which can keep a touch drag that starts on the calendar from scrolling a parent `ScrollView`.

## Setup

```bash
dotnet add package Plugin.Maui.Spine.Controls.Calendar
```

No registration is needed. The first calendar the app creates registers the calendar's own text
(the week column header and the words a screen reader speaks) with [strings](strings.md). The
package depends on `Plugin.Maui.Spine`.

In XAML the control needs no prefix: it is in the `Plugin.Maui.Spine.Controls` namespace, which the
build declares for every Spine package the app references (see [Page pattern](page-pattern.md#global-xaml-namespaces)).

In C#, a file that also imports `System.Globalization` sees two `Calendar` types. Alias the one you
mean:

```csharp
using Calendar = Plugin.Maui.Spine.Controls.Calendar;
```

## A calendar on a page

```xml
<ScrollView>
    <VerticalStackLayout Padding="{x:Static HeaderBarConstants.PagePadding}">
        <Calendar SelectedDate="{Binding Date}"
                  DisplayDate="{Binding Month}"
                  ShowWeekNumbers="True"
                  FirstDayOfWeek="Monday" />
    </VerticalStackLayout>
</ScrollView>
```

A calendar inside a `ScrollView` does not take the vertical scroll: a drag that starts on it scrolls
the page unless it is more horizontal than vertical.

## Look

- **Selected** — a filled accent circle with contrasting bold text.
- **Today** — an accent ring, always drawn, with bold accent text.
- **Today and selected** — the ring with a smaller fill inside it.
- **Marked** — a soft accent circle behind the number; fainter on adjacent-month days. Under the
  today ring when today is marked, with the number in the marked colour so it stays readable; the
  selected fill wins over it. With `MarkStyle="Dot"`, a small
  accent dot under the number instead, which stays on today and on the selected day.
- **Year view** — the displayed month in an accent pill, the current month in a quieter highlight.
- **Decade view** — the ten years and the next two, dimmed; the displayed year in an accent pill,
  the current year highlighted.

## Marking days

The calendar does not hold events. An `ICalendarMarkSource` tells it which days of a range have
something, and the calendar asks for what it shows:

```csharp
public interface ICalendarMarkSource
{
    ValueTask<IReadOnlyCollection<DateOnly>> GetMarkedDatesAsync(DateOnly first, DateOnly last, CancellationToken cancellationToken);
    event EventHandler? Changed;
}
```

- **One question per month page**: `first`..`last` are the 42 days of the page, trailing days
  included. Showing a month also asks for the months either side, so the neighbour that slides in
  during a swipe or an arrow tap already has its marks. Answers are kept for the last 12 pages.
- **Stale questions are cancelled.** A question still running for a month that is no longer the
  displayed one or its neighbour gets its token cancelled.
- **`Changed`** (raise it from any thread) makes the calendar ask again for the pages it shows. The
  marks on screen stay until the new answer arrives, so nothing blinks.
- **Only while loaded.** The calendar listens to `Changed` between `Loaded` and `Unloaded`, so a
  source registered as a singleton does not keep a closed page alive. When it comes back on screen it
  asks again, since the data may have changed while it was not listening. A question still running
  when it leaves is cancelled.
- **Failures are logged, not thrown.** An exception from the source is logged with the source type
  and the range (`ILogger<Calendar>` from the app's services, otherwise `Trace.TraceError`), and
  those days show no marks.
- **Answers are applied on the UI thread**; a source may complete anywhere. A source that answers
  synchronously (a completed `ValueTask`) marks the page in the same render.

### In memory

`CalendarMarks` is a ready-made source for a view model that already has the dates:

```csharp
public CalendarMarks Marks { get; } = new();

Marks.Set(bookings.Select(b => DateOnly.FromDateTime(b.Start)));
Marks.Add(new DateOnly(2026, 10, 3));
Marks.Remove(new DateOnly(2026, 10, 3));
```

```xml
<Calendar MarkSource="{Binding Marks}" />
```

Every change raises `Changed`. It is thread-safe.

### From a service

Derive from `CalendarMarkSource`, or wrap a delegate with `CalendarMarkSource.From`, and call
`NotifyChanged()` when the service's data changes:

```csharp
// api.DaysWithEventsAsync returns ValueTask<IReadOnlyCollection<DateOnly>>
var marks = CalendarMarkSource.From((first, last, ct) => api.DaysWithEventsAsync(first, last, ct));

// Later, after a sync:
marks.NotifyChanged();
```

## Days with their own look

`DaySource` gives each day of a range its own look: a `CalendarDay(Background, Dot, Description)`.
It is asked, cached and refreshed exactly as a mark source is (`ICalendarDaySource.GetDaysAsync` for
the 42 days of a page and its neighbours, `Changed` to ask again). `CalendarDays` is the in-memory
source and `CalendarDaySource.From` wraps a delegate.

- `Background` fills the day in the day's shape, such as a tint for how the day went; the number on it
  is black or white, whichever reads on it. It stays when
  the day is selected or today; a ring round it says which (in the number's colour for the
  selection, the accent for today). On a day of an adjacent month it is faded.
- `Dot` draws a small dot under the number in that colour, with or without a background, such as an
  event on that day.
- `Description` is said after the date instead of "Marked".
- A `CalendarDay` with neither colour (`CalendarDay.Marked`) is drawn as a marked day.

With `DayShape="RoundedSquare"` in the style options the days are tiles instead of circles, which
reads better for a calendar of coloured days. Days that have not happened yet stay plain with
`MaximumDate` set to today.

```xml
<Calendar DaySource="{Binding Days}" SelectedDate="{Binding Day}" MaximumDate="{Binding Today}" MinimumDate="{Binding FirstDay}">
    <Calendar.StyleOptions>
        <CalendarStyleOptions DayShape="RoundedSquare" />
    </Calendar.StyleOptions>
</Calendar>
```

```csharp
Days.Set(report.Days.Select(d => KeyValuePair.Create(d.Date, new CalendarDay(
    Background: TintFor(d.InRangePercent),
    Dot: d.Lows > 0 ? Color.FromArgb("#F2643D") : null,
    Description: $"{d.InRangePercent} percent in range"))));
```

### Extending

A count per day can be added the same way, beside `ICalendarDaySource`, without changing it.

## Styling

`CalendarStyleOptions` holds every font and colour. The calendar looks it up on every render:

1. the `StyleOptions` set on the calendar,
2. an application resource keyed `DefaultCalendarStyleOptions`,
3. the code defaults.

A colour left unset (`null`) comes from the next step and in the end from the theme, so setting one
colour on one calendar keeps the rest themed.

```xml
<!-- App.xaml: every calendar in the app -->
<CalendarStyleOptions x:Key="DefaultCalendarStyleOptions" AccentColor="#E4572E" DayFontSize="15" />

<!-- One calendar -->
<Calendar>
    <Calendar.StyleOptions>
        <CalendarStyleOptions WeekNumberBackgroundColor="#FFF1E6" />
    </Calendar.StyleOptions>
</Calendar>
```

The properties are under [CalendarStyleOptions](#calendarstyleoptions).

Colours are assigned in code, so `AppThemeBinding` does not reach them. The calendar repaints
through `SpineTheme.Track` (see [theming](theming.md)) after every theme change and every culture
change; a `DefaultCalendarStyleOptions` resource with fixed colours stays fixed in both themes, so
leave colours unset where they should follow the theme. A change of `StyleOptions` itself rebuilds
the calendar, which is how fonts change.

## Text and accessibility

Month and weekday names come from the culture. The rest is in [strings](strings.md) under the
`Spine.Calendar.` prefix, in English and Swedish; the app overrides any key by defining it itself:

| Key | English |
|---|---|
| `Spine.Calendar.WeekHeader` | Wk |
| `Spine.Calendar.Week` | Week {0} |
| `Spine.Calendar.Today` / `Spine.Calendar.Selected` | Today / Selected |
| `Spine.Calendar.Marked` | Has events |
| `Spine.Calendar.PreviousMonth` / `NextMonth` / `PreviousYear` / `NextYear` / `PreviousDecade` / `NextDecade` | the arrows, per view |
| `Spine.Calendar.ChooseMonth` / `Spine.Calendar.ChooseYear` | the title's hint in the month and year views |

These follow `SpineStrings.Current.Culture`, also when `Culture` pins the calendar to another culture.

A screen reader hears each day as its full date (the culture's long date pattern) plus "Today",
"Selected" and "Has events" where they apply (override `Spine.Calendar.Marked` when the marks mean
something else), week numbers as "Week 39", weekday headers by their full names, and
picker months with their year.

## Background

### Behaviour

- **One tap and one pan recognizer**, both on the grid host and none on the cells. A tap is resolved
  to the cell under it by position. Recognizers on the cells made a swipe from a day move two months
  on iOS and kept swipes from reaching the host on Android.
- **Axis lock after 10 units.** A drag that turns out vertical is left alone for the rest of the
  gesture. On iOS and Mac Catalyst the native pan refuses to begin unless the drag is more horizontal
  than vertical, because once it begins the scroll view around it never gets the touch.
- **Swipes follow the finger** with the neighbouring month beside the page, commit past a third of
  the width or on a fling, and a fling back cancels. The arrows play the same slide. Under Reduce
  Motion (Remove animations on Android) the month changes without the slide; a drag still follows
  the finger.
- **Cheap re-rendering.** Each view has two pages, the one on screen and its neighbour; a committed
  slide swaps them. The 42 day cells of a month page are built once. The year and decade pages are
  built the first time their view opens.
- **Supported years** run from 2 to 9998, so a month grid never leaves `DateTime`'s range.

## Reference

### Calendar

| Property | Type | Default | Notes |
|---|---|---|---|
| `SelectedDate` | `DateTime` | `MinValue` | TwoWay. `MinValue` = no selection. Setting it, by a tap or from a binding, shows its month. |
| `DateSelectedCommand` | `ICommand` | `null` | Run when the user picks a day, with the new date as its parameter. A view model that sets `SelectedDate` itself does not get the command. The `DateSelected` event is raised for every change, with the old and the new date and `IsUserInitiated`. |
| `SelectionCommandTrigger` | `SelectionCommandTrigger` | `UserOnly` | `AnyChange` makes `DateSelectedCommand` run for a change from a binding or from code too. |
| `DayTappedCommand` | `ICommand` | `null` | Run for every tap on a day that can be selected, the day already selected too, with the date as its parameter. `SelectedDate` has the day by then. The `DayTapped` event is raised with it (`DayTappedEventArgs.Date`). Use it for what a tap opens, such as the day's events: `DateSelectedCommand` runs only when the date changes, so not for a second tap on the same day. A faded day outside the limits, and a hidden trailing day, raise nothing. |
| `DisplayDate` | `DateTime` | the 1st of this month | TwoWay. Any day of the month on screen; navigation writes the 1st of the new month, so a host can load that month's data on change. |
| `Today` | `DateTime` | `DateTime.Today` when created | The day with the today ring. Bind it when the app defines "today" differently (UTC, a server clock) or runs past midnight. |
| `ShowSelectedDate` | `bool` | `true` | `false` = taps still set `SelectedDate`, but no selection is drawn. |
| `ShowTrailingDays` | `bool` | `true` | Days of the adjacent months, dimmed. `false` hides them and ignores taps there. |
| `ShowWeekNumbers` | `bool` | `true` | The ISO 8601 week column, taken from each row's Thursday, so it is right whatever `FirstDayOfWeek` is. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | |
| `Culture` | `CultureInfo?` | `null` | Month and weekday names. `null` = `SpineStrings.Current.Culture`, followed live: switching the app's language re-labels the calendar. |
| `MarkSource` | `ICalendarMarkSource?` | `null` | Where marked days come from; see Marking days. |
| `DaySource` | `ICalendarDaySource?` | `null` | A colour, a dot and a description per day; see Days with their own look. Used in place of `MarkSource` when both are set. |
| `MinimumDate` / `MaximumDate` | `DateTime?` | `null` | Days outside are faded, show no marks and ignore taps, and the calendar does not move to a month past them (arrows, swipes, the pickers, `DisplayDate`). |
| `StyleOptions` | `CalendarStyleOptions?` | `null` | Fonts and colours for this calendar; see Styling. |

### CalendarStyleOptions

| Property | Default | Used for |
|---|---|---|
| `FontFamily` | app default | every label |
| `DayFontSize` / `DayOfWeekFontSize` / `HeaderFontSize` / `PickerFontSize` / `WeekNumberFontSize` | 14 / 13 / 18 / 16 / 12 | |
| `AccentColor` | the app's accent (`SpineTheme.GetAccent`: `IThemeService.Accent`, else the `Primary` resource, `PrimaryDark` in dark mode when present), else system blue | arrows, today ring, selected fill, displayed month/year pill |
| `HeaderTextColor` | black / white | title |
| `DayTextColor` | black / white | day numbers, picker cells |
| `TodayTextColor` | accent | today's number, unless selected or marked |
| `SelectedTextColor` | white, or black on a light accent | text on the accent fill |
| `TrailingTextColor` | light grey / dark grey | adjacent-month days, next decade's years |
| `DayOfWeekTextColor` | system grey | weekday row |
| `CurrentHighlightColor` | accent blended into the background (opaque) | current month/year in the pickers |
| `WeekNumberBackgroundColor` / `WeekNumberTextColor` | system grouped grey / secondary text | week column |
| `MarkStyle` | `Fill` | `Fill`: a circle behind a marked day; `Dot`: an accent dot under the number |
| `MarkFillColor` | accent blended into the background (opaque) | the circle behind a marked day |
| `TrailingMarkFillColor` | a fainter blend | the circle behind a marked adjacent-month day |
| `MarkedTextColor` | black / white | a marked day's number (today included), unless selected |

## Limits

Disabled dates inside the limits, range selection, and event lists: the calendar marks days but
never holds or shows the events behind them.

## Sample

The sample's Calendar page has a stand-in service that answers after 300 ms, a switch that sets and
clears `MarkSource`, and a button that changes the data.
