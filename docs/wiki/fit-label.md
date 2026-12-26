# FitLabel

A `Label` whose text finds room for itself: at its full size when there is room, then a little smaller, then on the lines it is allowed, and cut off with an ellipsis only when nothing else is left. In `Plugin.Maui.Spine`; nothing to register.

```xml
<Grid ColumnDefinitions="*,Auto">
    <FitLabel Text="{Binding Course}" FontSize="20" MaxLines="2" />
    <FitLabel Grid.Column="1" Text="{Binding Time}" WidthRequest="64" IsAlwaysWhole="True" />
</Grid>
```

## Platforms

| Platform | Status |
|---|---|
| iOS, Mac Catalyst | Supported |
| Android | Supported |
| Windows | A label that ends in an ellipsis (`FitLabel.IsSupported` is `false`) |

## A name that may be long

The order is always the same: smaller, then more lines, then an ellipsis. `MaxLines` says how many lines it may take, one unless told otherwise. `MinimumFontSize` says how small it gets before it takes another line or is cut; left alone it is a little over three quarters of `FontSize` and never below 11, so the rows of a list still look like one list.

More lines are taken only when no word has to be broken for them: a word in two pieces reads worse than an ellipsis. In a row of a fixed height the lines are kept to that height too, so nothing is cut across.

## A time or a price that must be whole

`IsAlwaysWhole="True"` is for text that says something else when it is cut: a time, a number, a price. It stays on one line and gets as small as it has to. `MinimumFontSize` and `MaxLines` do not count then.

## Give it something to fit into

The text is measured in the room the layout offers. A label in an `Auto` column, or in a `HorizontalStackLayout`, is offered all the room there is and has nothing to fit into: give it a star column or a `WidthRequest`.

## Reference

| Member | Default | |
|---|---|---|
| `MinimumFontSize` | `0` | The smallest size, in the same measure as `FontSize`. 0 is 0.78 of `FontSize`, and never below 11 |
| `IsAlwaysWhole` | `False` | Never cut and never on two lines |
| `MaxLines` | `1` | `Label`'s own; here the most lines the text may take |
| `FontSize` | `Label`'s own | The size when there is room. It keeps the value the app set: only what is drawn changes |
| `IsSupported` | | Static: whether the text is fitted on this platform |

## Limits

- **`FormattedText`** is not fitted; use `Text`.
- **Each label for itself.** Two labels beside each other can end up at two sizes; there is no group that shares the smallest.
- **The user's own text size counts**, as on any label: at a large one the text gets smaller, or takes its lines, sooner.

## Sample

`samples/MauiSpineSampleApp/Pages/Fitting`: the same texts in a box whose width a slider sets, and a list with names of every length beside times.

## See also

- [Typography](typography.md)
- [Rows](rows.md), whose texts wrap and move by themselves
