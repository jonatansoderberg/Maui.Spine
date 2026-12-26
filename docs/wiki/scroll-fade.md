# Fading edges

`ScrollFade.Length` lets a list fade out at its edges instead of being cut there, for a list inside a page: a box with rows in it, a strip of chips. In `Plugin.Maui.Spine`; nothing to register.

```xml
<Border StrokeShape="{ContinuousCorners 22}">
    <CollectionView ItemsSource="{Binding Courses}" ScrollFade.Length="34" />
</Border>
```

## Platforms

| Platform | Status |
|---|---|
| iOS, Mac Catalyst | Supported |
| Android | Supported, with the system's own fading edge |
| Windows | Not built: the list is cut at its edge (`ScrollFade.IsSupported` is `false`) |

## On a list, a strip or a ScrollView

The property goes on the `CollectionView`, `CarouselView` or `ScrollView` itself. The list fades in the direction it scrolls, to whatever is behind it, so there is no colour to give and nothing to change with the theme.

An edge fades only while there is more to scroll to past it, and by as much as has gone past: a list at rest at its top is whole there, and the fade is never seen to be switched on. It is never longer than a third of the list.

A list that runs under the header bar needs none: the bar has an edge of its own ([Scrolling under a bar](regions.md#scrolling-under-a-bar)).

## Limits

- **A blur or glass inside the list** ([Materials](materials.md)) does not work under a fade on iOS and the Mac: UIKit draws neither inside a masked view. A material behind the list is not touched.
- **Both ways at once.** A `ScrollView` with `Orientation="Both"` fades up and down only.

## Sample

`samples/MauiSpineSampleApp/Pages/Fading`: a list in a box with a slider for the length, and a strip of chips that scrolls sideways.

## See also

- [Regions](regions.md#scrolling-under-a-bar)
- [Continuous corners](continuous-corners.md)
