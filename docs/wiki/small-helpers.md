# Small helpers

Four small things most apps wrote for themselves: a converter for "not" and "has text", a check for "on a desktop", a timer that follows the clock, and a class around `Preferences`. Spine has an answer for each, and for the first one the answer is MAUI's own.

## Platforms

iOS, Android, Mac Catalyst and Windows. The XAML expressions are MAUI 11's, so they need an app on .NET 11.

## Negation, null and text checks: XAML expressions, not converters

Spine ships no `Not`, `IsNull` or `HasText` converter. MAUI 11 compiles C# expressions in XAML, which covers them and reads as what it does:

```xml
<SpinePage ... x:DataType="GamePageViewModel">

    <Button Text="Save" IsEnabled="{= !IsBusy}" />
    <Label Text="{Binding Note}" IsVisible="{= !string.IsNullOrEmpty(Note)}" />
    <Label Text="Nothing selected" IsVisible="{= Selected == null}" />
    <Label Text="{= $'{Name} ({Count})'}" />
    <Label Text="{= IsHome ? 'Home' : 'Away'}" />
    <Label IsVisible="{= IsSignedIn &amp;&amp; HasPlus}" />
    <Label Text="{= Selected?.Note}" />
```

What they need, and what was checked against MAUI 11.0.10:

- **`x:DataType` on the view** (a Spine page has it already). Without it the names are looked up on the view's own class and the build fails.
- **An app on .NET 11.** They are on by default there, with no preview flag. Spine's own packages target .NET 10 and do not use them.
- **A change of any property in the expression updates the target**: an expression compiles to a typed binding with a handler per property, also inside a `DataTemplate` (with the template's own `x:DataType`).
- **A null in the middle of a path needs `?.`**: `{= Selected.Note}` is a nullable warning (CS8602) when `Selected` can be null; write `{= Selected?.Note}`.
- **Text in single quotes, `&&` as `&amp;&amp;`, `<` as `&lt;`**, since the expression sits in an XML attribute.
- One-way only. A two-way value (`IsToggled`, `Text` of an entry) stays a `{Binding}`.

A converter is still the right tool when the same non-trivial conversion is used on many pages (a status to a colour, a duration to a text), when it needs a parameter or a service, or when it converts back. Keep such a converter in the app; a one-line negation is not one.

## On a desktop: `PlatformValue.IsDesktop`

```csharp
if (PlatformValue.IsDesktop)
    ShowKeyboardShortcuts();
```

True on Mac Catalyst and on Windows. It is a fact about the platform, not about the idiom: `DeviceInfo.Idiom` is `Tablet` for a Mac app scaled to match iPad (`UIDeviceFamily` 2) and `Desktop` only for one with the Mac idiom, so `DeviceInfo.Idiom == DeviceIdiom.Desktop` misses half of the Mac apps.

| Question | Ask |
|---|---|
| Is there a window, a pointer, a keyboard, a menu bar? | `PlatformValue.IsDesktop` |
| Is this the Mac drawn 1:1, with the Mac's own sizes? | `PlatformValue.IsMacIdiom` |
| A value per operating system | `PlatformValue.ForMacCatalyst(…).ForWindows(…).Fallback(…)` |
| A value per idiom | `PlatformValue.ForPhone(…).ForTablet(…).ForDesktop(…).Fallback(…)` |

`ForDesktop` in the idiom chain follows `DeviceInfo.Idiom`: Windows and a Mac app with the Mac idiom. A Mac app scaled to match iPad takes the tablet's value there. For "on a desktop, whatever the idiom" use `IsDesktop`, or the operating system chain.

## On the clock: `Poll(ClockBoundary, …)`

`Poll(interval, …)` runs every so often, counted from when the page appeared. A clock, a "3 min ago" label and a "today" heading should change when the clock does:

```csharp
public HomePageViewModel()
{
    Poll(ClockBoundary.Minute, _ =>
    {
        Time = DateTime.Now.ToString("t");
        return Task.CompletedTask;
    });
}
```

| Boundary | Runs |
|---|---|
| `ClockBoundary.Second` | on each new second |
| `ClockBoundary.Minute` | on each new minute |
| `ClockBoundary.Hour` | on each new hour of the local clock (also in a zone that is 30 or 45 minutes off) |
| `ClockBoundary.Day` | at local midnight: 23 or 25 hours after the last one when daylight saving changes, and at the first time that exists in a zone whose change skips midnight |

The rest is as for the other `Poll` ([Regions](regions.md#work-that-lives-with-the-page)): the work runs on the UI thread when the page appears, the poll pauses while the page is hidden or the window is deactivated, and it runs at once on the way back, so a label is never a boundary behind. A clock set by hand and a new time zone are followed within a minute.

The third argument is a `TimeProvider`, for a view model's test: `Poll(ClockBoundary.Minute, work, fakeTime)`.

## A setting that stays: `Setting<T>`

A key, a default and a typed `Value` that is stored in the platform's preferences when set and announced to bindings:

```csharp
public static class AppSettings
{
    public static Setting<bool> ShowSeconds { get; } = new("clock.seconds", false);
    public static Setting<Unit> Unit { get; } = new("unit", Unit.Metric);
}
```

```csharp
// The view model hands it to the page.
public Setting<bool> ShowSeconds => AppSettings.ShowSeconds;
```

```xml
<SpineRow Title="Show seconds" IsToggled="{Binding ShowSeconds.Value}" />
```

| Member | |
|---|---|
| `Value` | The stored value, or the default while nothing is stored. Setting it stores it at once; null (for a nullable type) removes it |
| `DefaultValue`, `Key` | As given |
| `IsSet` | Whether a value is stored |
| `Reset()` | Removes the stored value |
| `ValueChanged` | After the value changed, with the new value. `PropertyChanged` for bindings |

- **One instance per key.** A setting announces the changes made through it, so keep it in a static property or a singleton and hand that instance out. Code elsewhere listens with `WhileVisible<bool>(h => setting.ValueChanged += h, h => setting.ValueChanged -= h, …)`.
- **Types:** text, `bool`, `int`, `long`, `double`, `float`, `DateTime`, an enum (stored by name, so the members can be reordered; a name that no longer exists reads as the default), and the nullable form of each. Another type throws when the setting is made.
- **Not for** a list or an object (a file or a database), nor a secret (`SecureStorage`). There is no migration and no generator: a renamed key is a new setting.
- **In a test** pass an `IPreferences` of your own as the third argument.
