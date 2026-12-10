# Reorder

`Reorder.Mode` lets the user drag the items of any `CollectionView` (a `HeroCollectionView` too) to a new place. The platform's own drag does the work:

- the item lifts and follows the finger;
- the other items make room;
- the list scrolls when the item is held near its top or bottom edge;
- a haptic marks the lift, every new place and the drop.

Screen readers get the same feature without a drag: every item offers **Move up**, **Move down**, **Move to top** and **Move to bottom**.

`Reorder` is in the main package, `Plugin.Maui.Spine` (namespace `Plugin.Maui.Spine.Extensions`). Nothing needs to be registered.

```xml
<CollectionView ItemsSource="{Binding Cards}"
                Reorder.Mode="Handle"
                Reorder.Command="{Binding SaveOrderCommand}">
    <CollectionView.ItemTemplate>
        <DataTemplate x:DataType="Card">
            <Grid ColumnDefinitions="*,44" Semantic.Merge="True">
                <Label Text="{Binding Title}" />
                <Image Grid.Column="1" SvgImageSource.Svg="griphorizontal.svg" Reorder.IsHandle="True" />
            </Grid>
        </DataTemplate>
    </CollectionView.ItemTemplate>
</CollectionView>
```

```csharp
public ObservableCollection<Card> Cards { get; } = [...];

// Runs once after the drop. Cards already has the new order.
[RelayCommand]
private Task SaveOrderAsync(ReorderMove move) => _store.SaveOrderAsync(Cards);
```

## Platforms

A `CollectionView` reorders on every platform:

| Platform | How it works |
|---|---|
| iOS | `UICollectionView`'s interactive movement. The item scales up slightly and casts a shadow; with Reduce Motion it only casts the shadow. |
| Mac Catalyst | As on iOS. A long-press with the pointer needs only 0.1 seconds. |
| Android | `ItemTouchHelper`. The item scales up slightly, unless animations are turned off. The lift haptic is the one `ItemTouchHelper` plays itself. |
| Windows | `ListView`'s own reordering. A mouse drags at once, so `Handle` works on the whole item. There are no screen-reader actions and no haptics. |

A bindable layout reorders on iOS, Mac Catalyst and Windows, and not on Android: `Reorder.IsSupportedOnLayouts` says which ([Bindable layouts](#bindable-layouts), [Limits](#limits)).

## Modes

| `ReorderMode` | Behaviour |
|---|---|
| `Off` | The default. Items stay where they are. |
| `LongPress` | A long-press anywhere on an item lifts it. A normal drag still scrolls the list. |
| `Handle` | Only a view marked with `Reorder.IsHandle` starts a drag, and it starts as soon as the handle is touched, the way a table's reorder control does. The rest of the item scrolls and taps as usual. |

Any view in the item template can be the handle: a grip icon (`griphorizontal.svg` in the icon set), a thumbnail or a whole column. Spine shows the handles while they can drag and hides them otherwise, so leave their `IsVisible` to Spine. In `LongPress` mode the handles are hidden, because the whole item is the handle.

`Handle` is the safest mode on a page with the back-swipe, because a drag on a handle never competes with a horizontal swipe.

## Turning it on and off

`Reorder.IsEnabled` says whether the items can move right now, in any mode. It is true by default. While it is false, the handles are hidden, a long-press does nothing and the screen-reader actions are gone.

Use it to turn reordering off while the list loads or saves:

```xml
<CollectionView ItemsSource="{Binding Cards}"
                Reorder.Mode="LongPress"
                Reorder.IsEnabled="{Binding IsLoaded}" />
```

### An Edit button

Bind `Reorder.IsEnabled` to an edit state and toggle it from a header action. The handles then show only while editing, the way a table in edit mode shows its reorder controls:

```xml
<CollectionView ItemsSource="{Binding Cards}"
                Reorder.Mode="Handle"
                Reorder.IsEnabled="{Binding IsEditing}"
                Reorder.Command="{Binding SaveOrderCommand}" />
```

```csharp
[ObservableProperty]
public partial bool IsEditing { get; set; }

[PageAction("Edit")]
[RelayCommand]
private void ToggleEditing() => IsEditing = !IsEditing;
```

## The order

Spine moves the item in `ItemsSource` itself, and the list animates the move. For this, `ItemsSource` must be a list that can change, such as an `ObservableCollection<T>`. An array or a read-only list cannot be reordered, and Spine leaves it alone.

After the drop, `Reorder.Command` runs once with a `ReorderMove`:

| Property | Value |
|---|---|
| `From` | The item's index before the move. |
| `To` | The item's index after the move. |
| `Item` | The item that moved. |

The command is optional. Use it to save the order. A drop on the item's own place, or a cancelled drag, does not run it. A move made through a screen-reader action runs it in the same way.

## Lists and grids

A vertical list moves its items up and down only, and a horizontal list moves them sideways. A grid (`ItemsLayout="VerticalGrid, 2"`) lets an item go anywhere.

A header and a footer stay where they are.

## Bindable layouts

`Reorder.Mode` works on any layout whose items come from `BindableLayout.ItemsSource` too: a `FlexLayout`, a `Grid`, a stack, an app's own layout, or Spine's [`MasonryLayout`](layouts.md#masonrylayout) (`Plugin.Maui.Spine.Layouts`).

`MasonryLayout` lays cards out in as many columns as fit at `MinColumnWidth` or wider (at most `MaxColumns`), each card in the column that is shortest at that moment, so cards of different heights leave no holes. `Spacing` is the gap between columns and between cards. `WidthFor(columns)` is how wide it must be for a number of columns, for [window sizes](macos-options.md#window-sizes-from-the-content).

```xml
<MasonryLayout BindableLayout.ItemsSource="{Binding Cards}"
               Reorder.Mode="LongPress"
               Reorder.Command="{Binding SaveOrderCommand}" />
```

- A long-press lifts the item, which then follows the pointer. With a pointer on the Mac, 0.1 seconds is enough, and the item lifts when the pointer starts to move (4 points), so a click on it does not make it grow.
- On iPhone and iPad the drag is the system's drag and drop, kept inside the app. Items can also have a `ContextMenu.Items` menu: a long-press held still opens the menu, and moving the finger while it is open turns it into the drag, as on the Home Screen. A quick swipe that starts on an item still scrolls the page.
- The other items slide to their new places, and the item's place shows as an empty dashed frame with the item's corners (a `Border`'s rounded rectangle).
- On the drop the item settles in its place, the source moves once, and `Reorder.Command` runs with the `ReorderMove`.
- The item views stay in the tree during the drag: only the layout's children are reordered, so a template is never rebuilt under the pointer.
- `Reorder.IsDragging` is true on the layout while an item is lifted. An app that rebuilds its items on a timer should wait for it to be false, or the item is taken from under the pointer.
- Every item gets the screen-reader actions, as in a list.

This works on iOS, Mac Catalyst and Windows, in `LongPress` mode; `Handle` behaves the same there. On Windows a mouse or pen lifts the item as soon as it moves, and a finger after a long press. A `CollectionView` reorders on every platform.

## Screen readers

Spine adds the move actions to each item's root view and to its handle. VoiceOver lists them under **Actions**, and TalkBack lists them in its actions menu. An action is only offered where it does something: the first item has no **Move up**.

Give the item's root view `Semantic.Merge="True"`, so the item is one element and the actions are on it. A handle without a `SemanticProperties.Description` reads as **Reorder**.

The action names are the strings `Spine.Reorder.MoveUp`, `Spine.Reorder.MoveDown`, `Spine.Reorder.MoveToTop`, `Spine.Reorder.MoveToBottom` and `Spine.Reorder.Handle`, in English and Swedish. An app can override them, like any other Spine string (see [Strings](strings.md)).

## MAUI's CanReorderItems

`CollectionView.CanReorderItems` is MAUI's own, simpler reordering. It has no handle, no on/off switch, no haptics and no screen-reader actions. Leave it unset on a list that has a `Reorder.Mode`, because Spine sets it itself where it needs it.

## Limits

- Grouped lists (`IsGrouped="True"`) are not supported, and a list that is grouped does not reorder.
- On Android a bindable layout does not reorder yet: `Reorder.IsSupportedOnLayouts` is false there, and the first `Reorder.Mode` set on a layout writes one `[Spine]` line to the console.

## Sample

The **Reorder** page has every mode and an Edit button, as a list and as a grid, with the code for each combination. The **HeroCollectionView** page has a `LongPress` option.
