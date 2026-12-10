# Colour swatches

`ColorSwatches` is a choice of colour as discs, a ring round the one in use: the colours a settings page offers for an accent, a tint or a label. It is the standard way to choose a colour in a Spine app, on every platform, and it stands beside a [`ColorWell`](pickers.md) row where the system has a picker for any colour.

It is in the package `Plugin.Maui.Spine.Controls.Rows`, with the rows and sections it is used in ([Rows and taps](rows.md)).

## Platforms

iOS, Android, Mac Catalyst and Windows. The sizes differ per platform ([Style options](#style-options)). The system's picker for any colour, which the [`ColorWell`](pickers.md) row beside the discs opens, is on iOS and Mac Catalyst only (`ColorPicker.IsSupported`).

## Setup

Nothing to register. The control is in `Plugin.Maui.Spine.Controls` (assembly `Plugin.Maui.Spine.Controls.Rows`), the same XAML namespace as `SpineRow`.

## A colour setting

The arrangement for a colour in a settings page: the row that names the setting, then the discs.

```xml
<SpineSection Header="Colour">
    <!-- iOS and the Mac: a colour well, and a tap on the row opens the system's picker for any colour -->
    <SpineRow Icon="palette.svg" Title="Colour"
              Command="{Binding PickAnyColourCommand}" IsVisible="{Binding CanPickAnyColour}">
        <SpineRow.Accessory>
            <ColorWell SelectedColor="{Binding Colour}" />
        </SpineRow.Accessory>
    </SpineRow>
    <!-- Elsewhere: the colour's name as the value -->
    <SpineRow Icon="palette.svg" Title="Colour" Value="{Binding ColourName}" IsVisible="{Binding HasNoColourPicker}" />

    <ColorSwatches ItemsSource="{Binding Colours}" SelectedColor="{Binding Colour}" />
</SpineSection>
```

```csharp
public IReadOnlyList<ColorSwatch> Colours { get; } =
[
    new(Color.FromArgb("#FF3B30"), "Red"),
    new(Color.FromArgb("#FF9500"), "Orange"),
    new(Color.FromArgb("#34C759"), "Green", darkColor: Color.FromArgb("#30D158")),
];

[ObservableProperty]
public partial Color? Colour { get; set; }

public bool CanPickAnyColour => ColorPicker.IsSupported;

[RelayCommand]
private async Task PickAnyColour()
{
    var before = Colour;
    Colour = await ColorPicker.PickAsync(before, "Colour", changing: c => Colour = c) ?? before;
}
```

A tap on a disc sets `Colour` and moves the ring. A colour from the picker that is none of the discs' shows no ring and stays in `Colour`; the well shows it.

## In a section and outside one

As a row of a [`SpineSection`](rows.md#spinesection) the first disc starts where the titles of the rows start, whatever icons and `SpineRowStyleOptions` the rows have, and the separator above the discs starts there too. The section takes the inset from the nearest visible `SpineRow` above the discs (below them when there is none above). The ring of the first disc reaches a few points left of that line.

Outside a section there is no indent: the first tap target starts at the control's leading edge. Give the control a `Margin` to place it.

## Accessibility and pointer

Each disc is one element to VoiceOver, TalkBack and Narrator, a button named by `ColorSwatch.Name`, with ", selected" on the one in use (key `Spine.ColorSwatches.Selected`, English and Swedish included; [Strings](strings.md)). A pointer over a disc shows the name as a tooltip. A tap gives the platform's press feedback, as [`Tap.Command`](rows.md#tapcommand) does.

The control repaints after a theme, accent or language change. It has no animation.

## Reference

### ColorSwatches

| Property | Type | Default | Notes |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` of `ColorSwatch` | `null` | The discs, in order. An `ObservableCollection` is followed, and so is a change of a swatch's colour or name. The control listens weakly, so a list that lives longer than the page does not keep the page. |
| `SelectedColor` | `Color?` | `null` | TwoWay. The disc that has the colour, as its `Color` or its `DarkColor`, gets the ring. A colour no disc has shows no ring and is kept. Colours are compared as drawn, 8 bits a channel. |
| `SelectedItem` | `ColorSwatch?` | `null` | TwoWay. The disc with the ring; `null` when the colour is none of the discs'. Setting it sets `SelectedColor` to the disc's colour in the theme in use; clearing it clears the colour. |
| `SelectionChangedCommand` | `ICommand` | `null` | Run when the user picks a disc, with its `ColorSwatch` as the parameter, after both properties have it. A change from a binding or from code does not run it, and neither does a tap on the disc already selected. |
| `SelectionCommandTrigger` | `SelectionCommandTrigger` | `UserOnly` | With `AnyChange` the command also runs when a binding or code changes the selection. `SelectionChanged` is raised for every change either way. |
| `StyleOptions` | `ColorSwatchesStyleOptions` | `null` | Sizes and colours, below. |

The `SelectionChanged` event is raised for every change, with `OldItem`, `NewItem`, `OldColor`, `NewColor` and `IsUserInitiated`.

`SelectedColor` and `SelectedItem` say the same thing and follow each other; bind the one the view model keeps. A view model that owns the value can bind `SelectedColor` one way and act in the command:

```xml
<ColorSwatches ItemsSource="{Binding Accents}" SelectedColor="{Binding AccentColor, Mode=OneWay}"
               SelectionChangedCommand="{Binding PickAccentCommand}" />
```

The control writes its own properties the way a platform control does, so the one-way binding stays after a pick.

### ColorSwatch

| Property | |
|---|---|
| `Color` | The colour of the disc |
| `DarkColor` | The colour in dark mode; `null` = `Color` in both themes |
| `Name` | What a screen reader and a pointer's tooltip call it ("Blue"). Without one they get the hex code |

The properties are bindable and the control follows them: a view model that renames its swatches when the language changes keeps the same list. Derive from `ColorSwatch` to carry what the app chooses with the colour (an accent, a theme), and read it from the command's parameter.

### Style options

`ColorSwatchesStyleOptions`, on one control (`StyleOptions`) or app-wide as a resource keyed `DefaultColorSwatchesStyleOptions`:

| | iOS, Windows | Android | Mac idiom | |
|---|---|---|---|---|
| `DiscSize` | 32 | 32 | 20 | Diameter of a disc |
| `RingSize` | 42 | 42 | 28 | Outer diameter of the ring |
| `RingThickness` | 2 | 2 | 1.5 | |
| `TargetSize` | 44 | 48 | 30 | The square a disc is tapped in |
| `Spacing`, `LineSpacing` | 4 | 4 | 2 | Between two targets, and between two lines |
| `VerticalPadding` | 10 | 10 | 6 | Above the first line and under the last |
| `OutlineThickness` | 0.5 | 0.5 | 0.5 | A hairline round each disc, so one of the background's colour still shows; 0 = none |

`RingColor` is the text colour (near black in light mode, white in dark), so it shows round a disc of any colour; `OutlineColor` is a faint dark line in light mode and a faint light one in dark. `DisabledOpacity` (0.4) dims the discs while `IsEnabled` is `false`.

## Sample

The settings page of `samples/MauiSpineSampleApp` (the gear on its start page) chooses the app's accent with it, each disc with a light and a dark colour: a pick applies at once, and a colour from the system's picker leaves the discs without a ring.
