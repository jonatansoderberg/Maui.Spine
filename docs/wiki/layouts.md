# Layouts

Two layouts for what MAUI's own leave out. Both are in the main package (`Plugin.Maui.Spine.Layouts`), take their children from XAML or from `BindableLayout.ItemsSource`, and need no registration.

| | For | Instead of |
|---|---|---|
| `MasonryLayout` | Cards of different heights in columns, as many as the width has room for | A `FlexLayout` or a grid, whose rows leave holes under the shorter cards |
| `WrapLayout` | Small things side by side that wrap onto lines: colour swatches, tags, chips | A wrapping `FlexLayout`, which measures taller than its lines inside a stack |

For rows of the same kind that scroll, use a `CollectionView`; these two lay out every child at once and are for tens of items, not thousands.

## Platforms

iOS, Android, Mac Catalyst and Windows: the two are MAUI layouts with no platform code of their own. Dragging a card to a new place in a `MasonryLayout` is not on every platform: see [Reorder](reorder.md#bindable-layouts).

## MasonryLayout

As many columns as fit at `MinColumnWidth` or wider, at most `MaxColumns`. Each child goes to the column that is shortest at that moment, so cards of different heights leave no holes. The columns share the width equally, and the order follows the reading direction.

```xml
<ScrollView>
    <MasonryLayout Padding="{x:Static HeaderBarConstants.PagePadding}"
                   MinColumnWidth="320" MaxColumns="3" Spacing="16"
                   BindableLayout.ItemsSource="{Binding Cards}">
        <BindableLayout.ItemTemplate>
            <DataTemplate x:DataType="Card">
                <Border Padding="14" StrokeThickness="0" StrokeShape="RoundRectangle 14">
                    <VerticalStackLayout Spacing="6">
                        <Label Text="{Binding Title}" FontAttributes="Bold" />
                        <Label Text="{Binding Body}" />
                    </VerticalStackLayout>
                </Border>
            </DataTemplate>
        </BindableLayout.ItemTemplate>
    </MasonryLayout>
</ScrollView>
```

| Property | Default | |
|---|---|---|
| `MinColumnWidth` | 320 | The narrowest a column may be. A layout narrower than this has one column |
| `MaxColumns` | 3 | The most columns, however wide the layout |
| `Spacing` | 16 | The gap between columns and between the children of a column |

- The page margin goes on the layout as `Padding`, so the `ScrollView` reaches the page's sides ([Regions](regions.md#lists-inside-the-page-margin)).
- A child that is not visible takes no place.
- `WidthFor(columns)` is how wide the layout must be for that number of columns, with its padding and a little slack. A desktop page uses it for the window sizes it suggests ([macOS options](macos-options.md#window-sizes-from-the-content), [Windows options](windows-options.md#window-sizes-from-the-content)).
- `Reorder.Mode` lets the user drag a card to a new place, as in a list ([Reorder](reorder.md#bindable-layouts); iOS, Mac Catalyst and Windows, not Android: `Reorder.IsSupportedOnLayouts`).

## WrapLayout

Children at their own size, side by side, onto a new line when the next one does not fit. The layout measures with the width it is given and is as tall as its lines.

```xml
<WrapLayout BindableLayout.ItemsSource="{Binding Tags}" HorizontalSpacing="8" VerticalSpacing="8">
    <BindableLayout.ItemTemplate>
        <DataTemplate x:DataType="x:String">
            <Border Padding="10,4" StrokeThickness="0" StrokeShape="RoundRectangle 12">
                <Label Text="{Binding .}" />
            </Border>
        </DataTemplate>
    </BindableLayout.ItemTemplate>
</WrapLayout>
```

| Property | Default | |
|---|---|---|
| `HorizontalSpacing` | 0 | The gap between two children on a line |
| `VerticalSpacing` | 0 | The gap between two lines |

- It is the layout for swatches in a `SpineSection`: one of the section's rows, with a `Padding` that lines it up with the rows' titles ([Rows](rows.md#swatches-and-chips-in-a-section)).
- A wrapping `FlexLayout` in the same place measures taller than its lines and leaves an empty band under them: 102 points for two lines of 48-point swatches on an iPhone, where `WrapLayout` is 96.
- A child wider than the layout gets a line of its own, and one that is not visible takes no place.

## Sample

- **Masonry** (`samples/MauiSpineSampleApp/Pages/Masonry`): cards in one to three columns, with options for the column width, the number of columns and the spacing, and drag to reorder.
- **Rows** (`samples/MauiSpineSampleApp/Pages/Rows`): colour swatches in a `WrapLayout` inside a section.
