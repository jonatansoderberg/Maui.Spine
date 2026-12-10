# Colour and time pickers

Three pieces for picking a colour or a time the way the platform's own settings do. All are in the main package, `Plugin.Maui.Spine` (namespace `Plugin.Maui.Spine.Presentation`); `UseSpine()` registers what needs registering. The rows in the examples are from `Plugin.Maui.Spine.Controls.Rows` ([Rows](rows.md)).

## Platforms

| | iOS, Mac Catalyst | Android, Windows |
|---|---|---|
| `ColorWell` | iOS's colour well (`UIColorWell`'s look), drawn by Spine | the same |
| `ColorPicker` | `UIColorPickerViewController`: grid, spectrum and sliders | none: `IsSupported` is `false`, the app offers its own colours |
| `WheelTimePicker` | `UIDatePicker` with wheels, in the page | MAUI's `TimePicker` |

## ColorWell

A ring of every hue round a disc of the colour in use, as at the end of a colour row in iOS's settings. It shows a colour and takes no taps (`InputTransparent`): put it in a `SpineRow`'s accessory and let the row's command open the picker.

```xml
<SpineRow Icon="palette.svg" Title="Colour"
          Command="{Binding PickColorCommand}" IsVisible="{Binding CanPickAnyColor}">
    <SpineRow.Accessory>
        <ColorWell SelectedColor="{Binding Colour}" />
    </SpineRow.Accessory>
</SpineRow>
```

| Property | |
|---|---|
| `SelectedColor` | The colour in the middle; `null` draws the ring alone |

The well is 30 points square by default (`WidthRequest`, `HeightRequest`), centred vertically. MAUI has no sweep-gradient brush, so it is drawn with `GraphicsView`: the ring in short arcs, red at the top and round clockwise as UIKit draws it.

## ColorPicker

```csharp
public bool CanPickAnyColor => ColorPicker.IsSupported;

[RelayCommand]
private async Task PickColor()
{
    var before = Colour;
    // The well follows each pick while the picker is open; the picked colour, or null when nothing changed.
    Colour = await ColorPicker.PickAsync(before, "Colour", changing: c => Colour = c) ?? before;
}
```

`PickAsync(color, title, changing, supportsAlpha)` presents the system's picker over the page on top with `color` chosen (white for `null`) and returns when it is closed: the colour chosen then, or `null` when it is still the one it opened with. `changing` is called with each colour while the picker is open, for a preview; `supportsAlpha` (off by default) adds the opacity slider. Wide-gamut colours are clamped to sRGB.

On Android and Windows MAUI has no colour picker: `IsSupported` is `false` and `PickAsync` returns `null` at once. Show the well's row only where it works and offer a fixed set of colours everywhere with [`ColorSwatches`](color-swatches.md), which shows no ring for a colour from the picker that is none of its discs'.

## WheelTimePicker

A time picker whose wheels are in the page, as in iOS's Clock when it adds an alarm, instead of a field that opens them in a second sheet. Use it on a sheet or a page that is about the time; for a time among other settings, a row with MAUI's `TimePicker` is shorter.

```xml
<SpineSection>
    <WheelTimePicker Time="{Binding Time}" Format="HH:mm" HorizontalOptions="Center" FontSize="34" />
</SpineSection>
```

- It is a `TimePicker`: `Time` binds the same way, and on Android and Windows it is MAUI's own, with its `Format`, font and colours.
- On iOS and Mac Catalyst it is `UIDatePicker` in time mode with wheels. The wheels follow the user's clock (12 or 24 hours) unless `Format` asks for one: an `H` in it for 24 hours (`HH:mm`), an `h` for 12 (`h:mm tt`). UIKit draws the wheels in the system font; `FontSize`, `FontFamily` and `TextColor` apply only where MAUI draws the picker.
- A turn of a wheel sets `Time` at once (whole minutes).

## Sample

The Rows page of `samples/MauiSpineSampleApp` (Colours, Time on wheels) shows a `ColorWell` row that opens the picker and follows it while it is open, over [`ColorSwatches`](color-swatches.md), and a `WheelTimePicker` whose time shows in the section's footer.
