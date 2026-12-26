# Continuous corners

A `Border` with the corners iOS draws: the bend begins further out than the radius and tightens evenly, so there is no joint to see where the straight side meets it. In `Plugin.Maui.Spine`; nothing to register.

```xml
<Border StrokeShape="{ContinuousCorners 22}" StrokeThickness="0">
    ...
</Border>
```

## Platforms

iOS, Android, Mac Catalyst and Windows: the same path on each, drawn by MAUI's own `Border`. Seen on Mac Catalyst, in the iOS simulator and in the Android emulator; built for Windows, not run there.

## One radius, or one for each corner

`{ContinuousCorners 22}` where MAUI's own shape is written `RoundRectangle 22`. Four values are top left, top right, bottom left and bottom right, in quotes because of the commas:

```xml
<Border StrokeShape="{ContinuousCorners '22,22,0,0'}" />
```

The shape by its own name is for a radius that is bound or that comes from a resource:

```xml
<Border>
    <Border.StrokeShape>
        <ContinuousRoundRectangle CornerRadius="{Binding Radius}" />
    </Border.StrokeShape>
</Border>
```

```csharp
border.StrokeShape = new ContinuousRoundRectangle { CornerRadius = 22 };
```

## What follows the corners

The border's background, its line and what it clips follow the shape, as with any `StrokeShape`. So does what Spine draws over or behind the view: a [material](materials.md), the highlight of a [`Tap.Command`](buttons.md#any-view-as-a-button-tapcommand), a [focus ring](key-focus.md), a view that is lifted in a [reorder](reorder.md), the blocks of a [skeleton](shimmer.md), a [highlight](highlight.md) and the corners of a [shared element](transitions.md) in flight. A blur, a tint and the highlight on iOS and the Mac have the very same corner. The others (the ring, the skeleton's blocks, the flight, Android's ripple) take the radius and draw a circle's corner with it.

## Background

A corner of radius 22 begins 33.6 points from the corner instead of 22 (1.52866 radii) and is three curves. The numbers were measured from the path SwiftUI gives for a `RoundedRectangle` with the continuous style.

A side has to have room for the longer bend. Where it has not, the corner goes over to a circle's a little at a time, so a radius of half the height is a true capsule and nothing jumps while the radius or the size changes. Radii that do not fit on a side shrink together, as UIKit and CSS have it.

## Limits

- **It is a shape for a `Border`**, not a view: placed in a layout by itself it draws nothing. A `Clip` takes a `Geometry`, and a `BoxView` has corners of its own; put a `Border` there.
- **Under a thick line** the content is clipped to the outer radius, not to the smaller inner one MAUI works out for its own `RoundRectangle`. With a line of a few points it does not show.
- **A `Button`** has a `CornerRadius` of its own and draws it as before.

## Sample

`samples/MauiSpineSampleApp/Pages/Corners`: the corner over a circle's with a slider for the radius, on a picture, a line and a material, and what Spine draws after it.

## See also

- [Materials](materials.md)
- [Buttons](buttons.md)
