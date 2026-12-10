# Plugin.Maui.Spine.Core

What Spine's controls share, without navigation. `Plugin.Maui.Spine` (the main package) references this package and forwards its types, so an app that uses the main package installs nothing extra and changes no `using`. The control packages that need nothing else reference it instead of the main package: Calendar, Charts, Markdown, Shimmer and MeshBackground.

```bash
dotnet add package Plugin.Maui.Spine.Core
```

Install it yourself only to build a control or a library on these types without the main package. The namespace is `Plugin.Maui.Spine.Core`, the same one the main package uses for its own basic types.

| Type | What it does |
|---|---|
| `SpineTheme` | `Track(view, repaint)` runs a callback after every theme, accent or language change while the view is attached, and once on re-attach if it missed one. `GetAccent(theme)` reads the app's accent. `Version` tells a control whether it painted before the last change |
| `SpineAccent` | An accent for light and dark mode; `TextOn(colour)` gives black or white, whichever reads on it |
| `SpineStyleOptions<TSelf>` | Base for a code-drawn control's style options: the instance, then the `Default…StyleOptions` application resource, then the code defaults for the theme in effect |
| `ReducedMotion` | `IsOn` and `Changed`: Reduce Motion on iOS and Mac Catalyst, Remove animations on Android, Animation effects off on Windows |
| `SpineColors`, `SpineMetrics`, `SpineStyles` | The colours, sizes, text styles and button styles Spine's controls share, with each platform's value: `SpineColors.SecondaryText(theme)`, `SpineMetrics.RowHeight`, `SpineStyles.Label(SpineTextStyle.Footnote)`, `SpineStyles.Button(SpineButtonRole.Primary)` |
| `IHeaderBarHero` | A list with a collapsing header of its own, for Spine's header bar to follow on an overlay page: the bar tells it its height and brings its title and background in as the header closes. `HeroCollectionView` implements it |
| `PlatformValue` | A value per operating system or idiom (`PlatformValue.ForAndroid(8).Fallback(0)`), and `IsMacIdiom` |

## With and without `UseSpine()`

Nothing is registered. Without `UseSpine()` the tracker follows `Application.RequestedThemeChanged` and the string store itself, and `GetAccent` reads the MAUI template's `Primary` and `PrimaryDark` colour resources. With `UseSpine()` the main package's theme service takes over: it announces theme and accent changes once, after its token dictionary is in place, and `GetAccent` reads the keys configured in `SpineThemeOptions`.

```csharp
public sealed class Gauge : GraphicsView
{
    public Gauge()
    {
        SpineTheme.Track(this, Invalidate);
    }
}
```

Depends on `Plugin.Maui.Spine.Common` (the string store) and `Microsoft.Maui.Controls`. Platforms: Android, iOS, Mac Catalyst, Windows.

## Documentation

- [Packages](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/packages.md)
- [All packages](https://github.com/jonatansoderberg/Maui.Spine#packages)
