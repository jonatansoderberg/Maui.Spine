# Theming

`IThemeService` owns the app's light/dark theme: the user's choice, what is in effect, a change
signal that fires once the palette is in place, and a repaint hook for views that colour
themselves in code.

## Platforms

iOS, Android, Mac Catalyst and Windows. Where a platform differs: how a plain control looks, and what Spine does on Android and on iOS and the Mac for it to follow a theme change ([Plain MAUI controls](#plain-maui-controls)); the window's background on Android ([Android background](#android-background)); and the launch screen's dark colour, which was not looked at on Windows ([The launch screen](#the-launch-screen)).

## The user's choice

```csharp
public partial class SettingsPageViewModel(IThemeService _theme) : ViewModelBase
{
    [RelayCommand]
    private void UseDark() => _theme.Current = AppTheme.Dark;      // applied at once, stored

    [RelayCommand]
    private void FollowSystem() => _theme.Current = AppTheme.Unspecified;
}
```

`Current` is what the user picked; `Unspecified` follows the system. Spine stores it in
`Preferences` and applies it again at the next launch, in the application's constructor, before the
first page is built and on Android before the activity inflates its window, so a dark app does not
flash light. Turn the storage off with `options.Theme.Persist = false`.

`Effective` is `Light` or `Dark`, never unspecified: what is on screen right now.

## The accent

`IThemeService.Accent` is the app-wide accent the user picked: a `SpineAccent` with a light and a
dark colour, or `null` for the app's own colour resources.

```csharp
_theme.Accent = new SpineAccent(Color.FromArgb("#FF2D55"), Color.FromArgb("#FF375F"));  // light, dark
_theme.Accent = new SpineAccent(Colors.Teal);                                          // same in both
_theme.Accent = null;                                                                  // the app's own again
```

It is stored with the theme choice (`options.Theme.Persist`) and applied again when the first
window is created, before the first page. Setting it writes four colour resources into the
dictionary Spine merges into the application resources, and then announces the change exactly like
a theme switch: `Version` is bumped, `Changed` is raised and every `Track` callback runs, so views
that colour themselves in code repaint without navigation.

| Option | Default key | Holds |
|---|---|---|
| `AccentLightKey` | `Primary` | the light-mode accent |
| `AccentDarkKey` | `PrimaryDark` | the dark-mode accent |
| `AccentKey` | `Accent` | the accent of the theme in effect |
| `OnAccentKey` | `OnAccent` | black or white, whichever reads on `Accent` (`SpineAccent.TextOn`) |

`Primary` and `PrimaryDark` are the MAUI template's names, so the Calendar, the DataGrid and the
header bar's text actions, which read them, follow. Set a key to `null` to leave that resource
alone. With `null` as the accent, `Accent` and `OnAccent` are still kept up to date from the app's
own `Primary` / `PrimaryDark`, as they were when the first window was created.

Styles that should follow the accent at runtime use the one key that changes with both the theme
and the accent. `{AppThemeBinding Light={StaticResource Primary}, …}` captures the colour at load
and does not see a runtime change.

```xml
<Color x:Key="Primary">#007AFF</Color>        <!-- the default accent, light -->
<Color x:Key="PrimaryDark">#0A84FF</Color>    <!-- and dark -->

<Style TargetType="Button">
    <Setter Property="BackgroundColor" Value="{DynamicResource Accent}" />
    <Setter Property="TextColor" Value="{DynamicResource OnAccent}" />
</Style>
<Style TargetType="Switch">
    <Setter Property="OnColor" Value="{DynamicResource Accent}" />
</Style>
```

A control drawn in code reads the accent with `SpineTheme.GetAccent(theme)` inside its `Track`
callback; it returns `null` when the app declares no accent, and the control keeps its own default. The resources `Accent` and `OnAccent` then hold the system blue and the text colour on it, unless the app defines the keys itself, so that the [button styles](buttons.md) and the app's own XAML always have an accent to read.
A tab bar follows with `SelectedColorKey = "Accent"`.

Native colours that come from the platform theme rather than from MAUI properties (Android's
Material `colorPrimary`, which tints the radio button circle and the text cursor) are fixed at
build time: give them the default accent in `Platforms/Android/Resources/values/colors.xml`.

## Plain MAUI controls

Spine puts no implicit style on a MAUI control. A `Button`, `Entry`, `Editor`, `Picker`, `DatePicker`, `Switch`,
`Slider`, `CheckBox`, `RadioButton`, `SearchBar`, `ProgressBar`, `ActivityIndicator` or `Label` with nothing set
looks as the platform draws it, in an app with Spine as in one without:

| | iOS and the Mac | Android |
|---|---|---|
| `Button` | Text in the tint, no fill | A filled Material button in `colorPrimary` |
| `Entry`, `Picker`, `DatePicker` | A rounded border | An underline |
| `Switch` | Green when on | Material, tinted with `colorPrimary` |
| `CheckBox`, `RadioButton`, `Slider`, `ProgressBar` | The system blue (the radio button is black or white) | `colorPrimary` |
| `ActivityIndicator` | Grey | `colorPrimary` |
| `Label` | Black on light, white on dark | The theme's text colour |

On Android `colorPrimary` and the other Material colour roles come from Spine's overlay, which takes the accent from
`colorAccent` in `Platforms/Android/Resources/values/colors.xml` (and `values-night`): see
[Android's Material colours](#androids-material-colours). The `spine-app` template sets it to the default accent; the
MAUI template's is indigo.

Spine's look is in what an app asks for by name: the button styles (`PrimaryButton`, `IconButton`,
[Buttons](buttons.md)), the text styles (`BodyLabel`, [Design tokens](design-tokens.md#text-styles)), the rows
and the other controls. To style plain controls, the app writes its own implicit styles in `App.xaml`, as in
[The accent](#the-accent) above, and they win: Spine adds nothing under them.

What Spine does to a plain control without being asked is not its look, with one exception:

- A `Switch` on iOS settles a tap the moment the touch lifts, also inside a sheet or a page that can be swiped back.
- A `Switch` on Windows is as wide as its track: WinUI keeps 154 points for "On"/"Off" text that MAUI never shows.
- A `ScrollView` and a `CollectionView` under the header bar get their insets ([Regions](regions.md)).

**On Android, Spine makes plain controls follow a theme change while the app is open.** MAUI's activity handles
the change itself, so nothing is recreated and a native view keeps what it read from the theme when it was made.
MAUI reads the text colour of `Entry`, `Editor` and `SearchBar` again and nothing else, so without help a `Label`,
a `Picker` or a `DatePicker` with no `TextColor` stays dark on dark, the underlines keep their old tint, and a
`RadioButton` sits on a box in the old window colour.

After a change, the system's or the app's own (`IThemeService.Current`), Spine goes through the pages in the window
and an open sheet and gives every control **whose colour the app has not set** what a new control of its kind reads
from the theme now: text and placeholder colours, the underline of a text field and of the search bar, the radio
button's ring and the fill MAUI puts behind it, and the tracks of `Switch` (Material 2 and 3), `Slider` and
`ProgressBar`. A colour the app set stays as it is, so no style is needed for this, and one an app added for it can
go. An open sheet's surface is painted again, and the sheet is a child of the host page, so `AppThemeBinding` and
`DynamicResource` colours in it follow too.

What it costs and where it stops:

- One walk of the visual tree per theme change, with one throw-away native view per kind of text control and one per
  text field (a field's underline is a drawable of its own). Nothing runs when the theme does not change.
- Recreating the activity is the platform's own way and was not chosen: an activity that is recreated starts a
  Spine app's navigation over (seen with a font-size change, which MAUI does not handle itself).
- A page that is kept in memory but is not in the window when the theme changes is not visited.
- A `Label` whose `TextColor` is set and later cleared goes back to the colour MAUI remembered when the label was
  made, which may be the other theme's.

iOS and the Mac follow on their own, with one gap that Spine closes: MAUI hands a new `UserAppTheme` to the topmost
view controller only. With a sheet open that is the sheet, and the page under it kept the old style for everything
UIKit draws from its traits (a segmented control, a switch, the keyboard), also after the sheet had closed. At every
theme change Spine gives each window's root view controller the style as well.

## Android background

MAUI's activity declares `UiMode` among its configuration changes, so a theme switch does not
recreate it and the window keeps the background it was inflated with. Spine paints the window with
the theme's background colour on every change, for the plain host and for the tab host, so an app
no longer needs a `RequestedThemeChanged` handler that pushes a page background.

## Android's Material colours

Material components read their colours from the activity's theme, not from MAUI: a `Switch`, a check box, a radio
button in a menu, a text field's underline and cursor, the date and time pickers, dialogs, popup menus, the tab bar's
indicator, bottom sheets. MAUI's theme leaves those roles at Material's baseline, so an app showed lilac surfaces
(Material 3) or the template's indigo (Material 2) wherever it had not set them one by one.

Spine lays `Spine.ThemeOverlay.Material` over the theme when an activity is created (`OnCreate`, after MAUI's splash
theme has given way and before anything is inflated):

| Roles | Colour |
|---|---|
| `colorPrimary`, `colorSecondary`, `colorTertiary`, `colorAccent`, `colorControlActivated` | `@color/spine_accent`, which is the app's `colorAccent` |
| `colorOnPrimary`, `colorOnSecondary`, `colorOnTertiary` | `@color/spine_on_accent`, white |
| `colorPrimaryContainer`, `colorSecondaryContainer`, `colorTertiaryContainer` | A neutral grey (`#E5E5EA`, dark `#3A3A3C`) with `colorOnSurface` on it |
| `colorSurface`, `colorSurfaceContainer…`, `android:colorBackground`, `colorOutline…`, `colorOnSurface…` | Neutral greys: white and `#F7F7F7`–`#E6E6E6`; dark `#121212` and `#1A1A1A`–`#333333` |

So the accent is declared once for Android, as the MAUI and `spine-app` templates already do:

```xml
<!-- Platforms/Android/Resources/values/colors.xml (and values-night/colors.xml for a dark accent) -->
<color name="colorAccent">#E0144C</color>
```

A light accent, such as yellow, needs black on it: override `spine_on_accent` in the same file
(`<color name="spine_on_accent">#000000</color>`). `spine_accent` itself can be overridden when `colorAccent` has to
stay something else. At the first activity Spine compares the Android accent with the app's
(`SpineTheme.GetAccent`) and writes `[Spine] The Android accent (colorAccent, …) is not the app's accent …` to the
console when they differ.

`options.Android.MaterialColours = false` in `UseSpine` leaves the app's own theme alone, for an app with a Material
theme of its own.

## The launch screen

The launch screen is drawn before any code of the app runs, so its background cannot come from a
resource dictionary. It comes from the splash item in the project file, which takes one colour per mode:

```xml
<MauiSplashScreen Include="Resources\Splash\splash.svg" Color="#F7F7F5" DarkColor="#111315" BaseSize="128,128" />
```

Give it the page background of the light and the dark theme, and the launch screen runs straight into
the first page in both. The mark is the same image in both modes, so it needs a transparent background:
MAUI draws it on each of the two colours.

`DarkColor` is MAUI's own, from .NET 11 (MAUI 11.0): Spine adds nothing to the build for it. An app on
.NET 10 gets one colour for both modes, as before.

| Platform | With `DarkColor` |
|---|---|
| iOS | The launch screen is an asset-catalog colour and image that follow the mode, in place of MAUI's launch storyboard |
| Android | `maui_splash_color` gets a `values-night` value and the mark a `drawable-night` variant, for Android 12's splash screen and the older one |
| Mac Catalyst | A Mac app shows no launch screen |
| Windows | As MAUI makes it; not looked at |

Three things to know when adding it to an app that exists (MAUI 11.0.10):

- **Delete the app's `bin` and `obj` folders once.** In build output left from before the `DarkColor`,
  the second iOS build fails with `Error loading partial Info.plist template file …/MauiInfo.plist`,
  and the Android package is built without the night resources, so its launch screen stays light.
- **An app with a launch storyboard of its own** deletes it, its colour set and image set, and the
  `UILaunchStoryboardName` key in `Platforms/iOS/Info.plist`; a `maui_splash_color` in the app's own
  `Resources/values-night` goes too. See [Upgrading](upgrading.md).
- **iOS keeps the old launch screen.** The system caches an app's launch images, and the daemon that
  draws them keeps reading the asset catalog of the build it saw first, even after the app is deleted
  and installed again: the new launch screen is a plain white or black page without the mark. On a
  simulator, restart that daemon before judging the launch screen
  (`xcrun simctl spawn booted launchctl kill SIGKILL user/foreground/com.apple.splashboard`). Not
  tried on a phone, where a restart is the usual advice.

## Spine's own tokens

Spine adds its semantic colours (`SecondaryText`, `Separator`, `Destructive`, `GroupedBackground`, `RaisedSurface`, `PrimaryText`, `ControlFill`, `AccentSubtle`), its text styles and its [button styles](buttons.md) to the same merged dictionary, and rewrites the colours on every theme change. A key the app defines itself, in its resources or in the token dictionaries below, stays the app's. See [Design tokens](design-tokens.md).

## Token dictionaries

Declare the same keys in a light and a dark `ResourceDictionary` and register both:

```csharp
.UseSpine(options =>
{
    options.Theme.UseTokens<LightTokens, DarkTokens>();
})
```

Spine merges one dictionary into the application resources and copies the right set into it on
every change. Consume tokens with `{DynamicResource}`:

```xml
<Border BackgroundColor="{DynamicResource CardBackground}" Stroke="{DynamicResource CardOutline}">
    <Label TextColor="{DynamicResource CardText}" Text="…" />
</Border>
```

A `{StaticResource}` keeps the value it captured at load, and a `DataTrigger` restores the value it
replaced, which after a switch is the old theme's colour. Use `{DynamicResource}` for tokens and
switch between two styled views for a selected state rather than triggering colours.

## Tab bar colours from keys

`SpineTabBarStyle` takes resource keys next to its fixed colours. A key is read from the application
resources when the bar is styled and again after every theme change, so a token that differs
between light and dark follows the switch; a key that resolves wins over the fixed colour.

```csharp
options.Tabs.Style = new SpineTabBarStyle
{
    SelectedColorKey = "BrandTint",
    UnselectedColorKey = "TextSecondary",
    BadgeBackgroundColorKey = "Signal",
};
```

## Reacting to a change

`Changed` is raised on the UI thread after the token dictionary has been swapped, so a handler
reads a consistent palette. `Version` is bumped before it is raised.

```csharp
public override Task OnAppearingAsync(NavigationDirection direction)
{
    _theme.Changed += OnThemeChanged;
    return Task.CompletedTask;
}

public override Task OnDisappearingAsync(NavigationDirection direction)
{
    _theme.Changed -= OnThemeChanged;
    return Task.CompletedTask;
}
```

The service is a singleton, so a transient page must unsubscribe or it is kept alive by the event.

## Views that colour themselves in code

A Skia-drawn control, or any view that assigns colours once when it builds itself, sees neither
`AppThemeBinding` nor `DynamicResource`. Ask to be told instead:

```csharp
public sealed class Gauge : SKCanvasView
{
    public Gauge()
    {
        SpineTheme.Track(this, InvalidateSurface);
    }

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        var accent = SpineTheme.GetAccent(Application.Current!.RequestedTheme) ?? Colors.Blue;
        …
    }
}
```

`Track` (also on `IThemeService`) runs the callback after every change while the view is attached
to a window, and once when the view is attached again if the theme changed meanwhile, so a page
that was not on screen during the switch does not come back in the old colours. It does not run
the callback at registration; paint the initial state yourself.

Nothing is unsubscribed by hand. Spine holds the subscription weakly and the view holds it through
its own `HandlerChanged` handler, so view, callback and subscription are collected together with
the page, whether or not MAUI disconnected its handler. All subscriptions are dropped when a new
window is built; a live view lists itself again on its next handler change.

`SpineTheme.Track` also works in an app that never calls `UseSpine()`, such as one that uses a
single control package: until `SpineApplication` hands the job to `IThemeService`, the tracker
follows `Application.RequestedThemeChanged` and `SpineStrings.Current.Changed` itself, from the first
subscription made once the application exists. Each change is announced once either way.

`SpineTheme.Version` (or `IThemeService.Version`) is the counter behind the catch-up. A control
that keeps a per-instance options object with colours can record the version it copied the app-wide
defaults at and copy them again when the version moved, so overriding one padding value does not
opt the control out of theming.

## Style options

The controls that take a `…StyleOptions` object (`SpineRowStyleOptions`, `SpineSectionStyleOptions`,
`MarkdownStyleOptions`, `ChatStyleOptions`, `ShimmerStyleOptions`, `CalendarStyleOptions` and
`DataGridStyleOptions`) all look for it in the same order, every time they draw:

1. the `StyleOptions` set on the control,
2. an application resource keyed `Default` + the class name, such as `DefaultSpineRowStyleOptions`,
3. the code defaults for the platform.

```xml
<!-- App.xaml -->
<SpineRowStyleOptions x:Key="DefaultSpineRowStyleOptions" FontFamily="OpenSans-Regular" MinimumHeight="48" />
```

Every property cascades through the three, one by one: a control's own options say only what is
different, each property they leave at its default comes from the app-wide resource, and what that
leaves is the platform's default. So `<SpineRowStyleOptions TitleColor="#FF3B30" />` on one row keeps the
app's font and row height. A colour left unset (`null`) everywhere follows the light or dark theme, so
overriding one size does not freeze the colours.

"Left at its default" is how the options tell that a property was not set: its value is the one a new
options object has on that platform. The consequence: a control's own options cannot put a property
back to that default when the app-wide resource changed it (app-wide `ShowIconBadges="False"`, one
row's options with `ShowIconBadges="True"` still draws no badge). Give such a control the look another
way (a row's `IconBackground` has no say over `ShowIconBadges` either), or leave the property out of the
app-wide resource and set it where it is wanted.

## Spine's own parts

The header bar title, page action buttons and the Android status bar icons follow the theme on
their own, and the page action text buttons follow the accent. The title's font comes from the app's
`HeaderBarTitle` style; see [Regions](regions.md#the-titles-style). The tab bar follows the theme on Android (Material colours re-read from the activity theme) and
on every platform where its style uses keys.

## Sample

The sample's Theme page shows a picker of Apple's system colours.
