# Page Actions (Header Bar Buttons)

**Page actions** are buttons rendered in Spine's built-in header bar. The trailing side holds the page's actions; one `Primary` action can take the back button's place on the leading side. Each action shows a text label or an SVG icon, and can carry a small badge.

<p align="center">
  <img src="images/animated-label-and-page-actions.png" width="210" alt="An SVG page action (gear) in the header bar">
  <img src="images/sheet-detents-medium.png" width="210" alt="A text page action (Save) in a sheet header">
  <img src="images/sheet-simple-blur.png" width="210" alt="Close as the secondary action, top right">
</p>
<p align="center"><sub>Page actions: an SVG icon, a text label, and close moved to the trailing slot</sub></p>

## Platforms

iOS, Android, Mac Catalyst and Windows. On iOS 26 and Mac Catalyst 26 the buttons are Liquid Glass ([Liquid Glass on iOS 26](#liquid-glass-on-ios-26)). On Windows the actions are in the title bar while it is shown ([Desktop (Windows)](#desktop-windows)). The glyph's size and line width per platform are under [SVG icons](#svg-icons).

## Declaring page actions

Put `[PageAction]` on a `[RelayCommand]` method. Spine creates the `PageAction` once, before the page first appears, and wires it to the generated command:

```csharp
public partial class MainPageViewModel(INavigationService _navigation) : ViewModelBase
{
    // Icon-only button (an embedded SVG, see svg.md)
    [PageAction(Svg = "settings.svg")]
    [RelayCommand]
    private async Task OpenSettings() => await _navigation.NavigateToAsync<SettingsPage>();

    // A confirm: a checkmark, which a screen reader calls "Save"
    [PageAction("Save", Role = PageActionRole.Confirm)]
    [RelayCommand]
    private async Task Save() { /* ... */ }

    // Text button, for an action with no standard icon
    [PageAction("Filter")]
    [RelayCommand]
    private void Filter() { /* ... */ }
}
```

The text is shown as written, or looked up in the string store when it is a key there (`[PageAction("Common.Save")]`, see [Strings](strings.md#titles-in-attributes)).

The command property is found by the toolkit's naming rule (`SaveAsync` and `Save` both give `SaveCommand`). The attribute also works on a property of type `ICommand`, and `Command = "MyCommand"` names the property explicitly when neither applies. The attribute's properties are listed under [Attribute properties](#attribute-properties).

### Adding actions by hand

`PageActions` is an ordinary observable collection. Add to it from the constructor, or at any time while the page shows; the header bar follows both additions and removals:

```csharp
PageActions.Add(new PageAction(text: "Cancel", command: CancelCommand) { Placement = PageActionPlacement.Primary });
PageActions.Remove(cancel);
```

Declared actions are added before the page first appears and stay for the life of the view model, so there is nothing to guard against in `OnAppearingAsync`.

## Changing an action while the page shows

`PageAction` is observable. Set a property on the instance and the button updates in place:

```csharp
private PageAction FilterAction => PageActions.First(a => a.Command == FilterCommand);

void OnFilterChanged(int count)
{
    FilterAction.Text = count > 0 ? $"Filter ({count})" : "Filter";
    FilterAction.Badge = count > 0 ? count.ToString() : null;
}

void OnEditingChanged(bool editing) => FilterAction.IsVisible = !editing;
```

Every property is listed under [PageAction](#pageaction).

## A search field

`[PageSearch]` on a string property puts a search field with the header bar, declared the same way as an action. See [Search](search.md).

## An action that opens a menu

`new PageAction(null, menu) { Svg = "more.svg" }` opens a native menu instead of running a command: sections, a picker with checkmarks, submenus, toggles and destructive rows, from one `MenuItems` declaration. See [Menu buttons](menus.md).

## A toggle that is on

`IsSelected = true` marks a button whose toggle is on, such as a torch or a filter. The button is filled with the header bar's foreground colour, white under a light-on-dark header and the label colour otherwise, and its glyph or text is drawn in the colour that reads on that fill. On iOS 26 with glass header actions it is glass tinted with that colour, the way a confirm is tinted with the accent. The command still decides what a tap does; set `IsSelected` from the state it changes:

```csharp
partial void OnIsTorchOnChanged(bool value) => _torch.IsSelected = value;
```

### A colour of its own

`Tint` gives a button a colour of its own: its glyph or text is drawn in it instead of the header bar's foreground (or the accent of a text button), and a confirm or a filled selected button is filled with it instead. `DarkTint` replaces it in dark mode. A tint follows the theme as it changes; a fixed `HeaderBarForeground` over a photo does not override it.

`SelectedStyle = PageActionSelectedStyle.Tinted` shows a selected button another way: the glyph or text in the tint (the accent without one) over a faint wash of the same colour, about 15 %, on the glass circle on iOS 26 and in the button's circle or capsule elsewhere. It suits a toggle whose "on" is a colour, such as a green bolt while a Live Activity runs, where a black fill would read as a pressed button. For a button that looks as usual while it is off, set the tint with the state:

```csharp
_bolt = new PageAction(null, LiveMenu) { Svg = "Bolt.svg", SelectedStyle = PageActionSelectedStyle.Tinted };

partial void OnIsLiveChanged(bool value)
{
    _bolt.IsSelected = value;
    _bolt.Tint = value ? Color.FromArgb("#34C759") : null;
    _bolt.DarkTint = value ? Color.FromArgb("#30D158") : null;
}
```

## A status beside the buttons

`IsStatus = true` shows an action as a status instead of a button: a small `Svg` glyph in its `Tint` followed by `Text` in the secondary label colour, with no button shape and no glass. It suits a desk app's header, where there is room for a line such as "Sent 14:05" next to the buttons. A tap runs `Command` when there is one, and `Description` is the tooltip. The text is 13 points in the app's default font; `FontSize` and `FontFamily` match it to the app's own small text. Change `Text`, `Svg` and `Tint` as the state changes:

```csharp
_sent = new PageAction(null, OpenDeviceCommand) { IsStatus = true, Svg = "Check.svg", FontFamily = "Inter" };

void ShowSent(DateTimeOffset at, string? error)
{
    _sent.Svg = error is null ? "Check.svg" : "Warning.svg";
    _sent.Tint = Color.FromArgb(error is null ? "#34C759" : "#FF3B30");
    _sent.Text = error is null ? $"Sent {at:HH:mm}" : "Not sent";
    _sent.Description = error;
}
```

On a phone the header has no room for it; show the same line in the page instead.

## A view of its own in the button

`Content` draws a view in the button in place of the icon: a count that rolls, a ring that empties, a small live chart. The view sits centred on the button's circle (the glass on iOS 26), and the button keeps the taps, the `Command`, the `Description` and the transitions; the view gets no input. Size it to the circle, 44 points with glass and 40 elsewhere, or smaller. A view has one parent, so give each action a view of its own. Where a bar cannot hold a view (the Windows title bar row) the `Svg` or the `Text` shows instead.

A countdown to the next refresh, whose seconds roll ([AnimatedLabel](animated-label.md)) inside a ring the view draws itself:

```csharp
// In the view model: the button, and what a tap does.
CountdownAction = new PageAction(null, RefreshNowCommand) { Description = "Refreshes in 15 seconds" };
PageActions.Add(CountdownAction);

// In the page: the view is the page's to make.
var seconds = new AnimatedLabel { Mode = AnimatedLabelMode.RollingNumber, HorizontalTextAlignment = TextAlignment.Center };
seconds.SetBinding(AnimatedLabel.TextProperty, static (MyViewModel m) => m.SecondsLeft);
model.CountdownAction.Content = new Grid { WidthRequest = 44, HeightRequest = 44, Children = { new Ring(), seconds } };
```

## A busy action

`IsBusy = true` shows that the work a button started is under way, such as saving: the button dims and does not respond to taps until `IsBusy` is set back. That is all a confirm, send or save button needs.

`SpinsWhenBusy = true` also turns the icon while it is busy, for a glyph that means going round, such as a refresh. It turns until `IsBusy` is set back, finishing the turn it is on rather than snapping back. Only the glyph turns; the glass circle or filled circle under it stays still. A text button only dims, and with Reduce Motion the icon only dims too.

`ShowsBusy = true` on the attribute sets `IsBusy` for as long as the async command runs, so the page needs no code of its own; add `SpinsWhenBusy = true` for the turn:

```csharp
[PageAction("Save", Role = PageActionRole.Confirm, ShowsBusy = true)]
[RelayCommand]
private Task SaveAsync() => StoreAsync();

[PageAction(Svg = "Reload.svg", Placement = PageActionPlacement.Primary, ShowsBusy = true, SpinsWhenBusy = true)]
[RelayCommand]
private Task RefreshAsync() => LoadAsync();
```

`ShowsBusy` needs an async command; on a synchronous one, preparing the page throws. Set `IsBusy` yourself for work that is not one command, or that should keep the button busy longer than the command runs:

```csharp
_refresh.IsBusy = true;
try { await Task.WhenAll(SyncAsync(), Task.Delay(900)); }   // at least one turn, so a quick refresh still shows
finally { _refresh.IsBusy = false; }
```

## A haptic on tap

`[PageAction("Save", Haptic = Haptic.Success)]` or `new PageAction("Save", SaveCommand) { Haptic = Haptic.Success }` plays a haptic when the button is tapped, before the command runs. See [Haptics](haptics.md).

## Liquid Glass on iOS 26

On iOS 26 and Mac Catalyst 26 the header bar renders its back button and page actions as Liquid Glass, the way a `UINavigationBar` shows its items. The SVG keeps the tint `PageActionView` gives it (black in light theme, white in dark); a text action keeps the app's accent (`Primary`, or `IThemeService.Accent`). Turn it off in `UseSpine` with `options.Apple.GlassHeaderActions = false`. See [Glass buttons](glass-buttons.md) for the attached property behind it.

Two or more trailing actions share one glass capsule, as the bar button items of one group do in a `UINavigationBar`: each icon shows glass of its own only while it is pressed. A prominent action (a `Confirm`, a selected action) stays in the capsule and shows its prominent glass there, so the group never breaks apart. `options.Apple.GroupHeaderActions = false` gives every action its own circle on iOS and the Mac; the option does nothing on Android and Windows, where the actions are icon buttons.

When an action is replaced (Back into Cancel, an icon into a text capsule), UIKit morphs the glass: one glass button whose content and size change inside a spring animation, as a `UINavigationBar`'s items do. `options.Apple.MorphHeaderActions = false` crossfades two buttons instead.

`HeaderBarGlass = HeaderBarGlass.Transient` (on the attribute, in `options.RegionDefaults`/`SheetDefaults`, or on the view model) draws the buttons as plain icons and shows regular glass while one is pressed or a pointer is over it (`GlassStyle.Transient`), like the icons of a Mac toolbar. It is the default of region and tab pages on the Mac. A `Confirm` stays prominent glass. Where the buttons are not glass, `Transient` is a bare icon button with the platform's pressed state. On iOS 26 transient buttons sit next to each other without a gap, as one group of a navigation bar's does, so the bare icons are not spread out.

With glass buttons (iOS 26) a left-aligned title on a page without a leading action starts at the page margin (`HeaderBarConstants.PageMargin`), where the page's content and the outer button's edge are.

## Placement

| Value | Position | Typical use |
|---|---|---|
| `Secondary` | Trailing / right side | Page-specific actions (Save, Edit, Share) |
| `Primary` | Leading / left side | Navigation-level actions (Menu, Cancel) |

The leading side shows the **first visible** `Primary` action. The back button occupies it implicitly; an explicit `Primary` action replaces it for that page.

The trailing side shows **every visible** `Secondary` action, as a navigation bar's right bar button items: the first one declared sits at the edge and the next ones line up inward. An action that hides itself (`IsVisible = false`) leaves the row and the others close up.

```csharp
[PageAction(Svg = "Settings.svg")]   // at the edge
[RelayCommand] private Task OpenSettings() => …;

[PageAction(Svg = "WifiOff.svg")]    // next to it, only while offline
[RelayCommand] private Task Retry() => …;

[PageAction(Svg = "Reload.svg")]     // innermost
[RelayCommand] private Task Refresh() => …;
```

```csharp
[PageAction("Cancel", Role = PageActionRole.Cancel)]   // Primary by its role
[RelayCommand]
private async Task Cancel() => await _navigation.BackAsync();
```

## Roles: confirm and cancel

Confirming and cancelling are the header actions every editing screen and sheet has, and the platforms
draw them as icons: a **checkmark** to confirm and an **X** to cancel (the iOS 26 Human Interface
Guidelines; Spine uses the same on Android). `Role` picks the icon, the slot and what a screen reader says:

| Role | Icon | Slot | Screen reader |
|---|---|---|---|
| `Confirm` | `check.svg` (Spine's) | `Secondary` (right) | The action's text, or the localised `Spine.Header.Done` |
| `Cancel` | `close.svg` (Spine's) | `Primary` (left) | The action's text, or the localised `Spine.Header.Cancel` |

A `Confirm` is also drawn **prominently**, as the one action the screen leads with: on iOS 26 it is Liquid Glass
tinted with the accent (`GlassStyle.Prominent`), elsewhere a filled accent circle (Material 3's filled icon
button); the glyph takes the colour that reads on the accent.

An explicit `Svg`, `Description` or `Placement` still wins. For a hand-made action:

```csharp
PageActions.Add(new PageAction("Save", SaveCommand) { Role = PageActionRole.Confirm });
```

Use a text button only for an action with no standard icon (Filter, Sort, a word the user must read).

## SVG icons

Icons are embedded SVGs, named by file name ([SVG → Adding SVG assets](svg.md#adding-svg-assets)): `<EmbeddedResource Include="Resources\Svg\*.svg" />`.

```csharp
[PageAction(Svg = "settings.svg")]
[RelayCommand]
private Task OpenSettings() { /* ... */ }
```

The header bar draws the glyph at the size of the platform's own bar icons, with round line ends and corners like theirs, and heavier than Spine's own lines: about halfway between those and the system icons' 2-point lines, so a Spine icon sits next to a system one without looking thin. The numbers are on `HeaderBarConstants`, measured against a `UINavigationBar` on iOS 26 and a `MaterialToolbar` on Android:

| | iOS and Mac Catalyst | Android | Windows |
| --- | --- | --- | --- |
| `GlyphSize` | 25 points | 24 dp | 22 |
| `GlyphLineWidthScale` | 1.5 (1.5-point lines; SF Symbols have 2) | 1.5 (1.45 dp; Material Symbols at weight 400 have 2) | 1 |
| `BackGlyphSize` / `BackGlyphLineWidthScale` | 34 / 1.4 (UIKit's larger back chevron) | 24 / 1.5 | 22 / 1 |

The scale multiplies the SVG's own strokes, so it assumes icons drawn like the Spine set: 2-unit lines in a 50-unit view box. A button of your own that should match the bar takes the same values, `SvgImageSource.LineWidthScale="{x:Static HeaderBarConstants.GlyphLineWidthScale}"` and `SvgImageSource.RoundLineEnds="True"`.

<p align="center">
  <img src="images/header-glyph-weight.png" width="640" alt="A native UINavigationBar with SF Symbols above Spine's header bar on iOS 26: the same glass circles, Spine's glyphs with round ends and slightly lighter lines">
</p>

## Async commands

A `[RelayCommand]` on an async method gives an `IAsyncRelayCommand`; the action exposes it as `AsyncCommand` so the UI can bind to its busy state, and `ShowsBusy = true` makes the button itself show it ([A busy action](#a-busy-action)):

```csharp
[PageAction("Save", Role = PageActionRole.Confirm)]
[RelayCommand]
private async Task SaveAsync() => await _dataService.SaveAsync();
```

## Desktop (Windows)

On Windows, when the native title bar is shown (`IsTitleBarVisible = true`), page actions are rendered inside the title bar chrome using `TitleBar.LeadingContent` and `TitleBar.TrailingContent`. The same `PageActions` collection drives both header bar and title bar contexts, including changes made while the page shows — no extra code needed. A full-screen window (`ToggleFullscreen`) has no title bar, so its actions are in the header bar until the window leaves full screen.

A page that hides the title bar has its header bar in the title bar's place, beside the caption buttons. The empty parts of the header bar then drag the window, as the title bar's do, and its buttons and search field take clicks. Spine keeps the window's passthrough regions for this: after each layout, every control that is on top in a drag region (the title bar's band, or a [hero header](hero-collection-view.md#windows-drag-region)) takes clicks, and the rest of the region drags. A hidden title bar takes no input.

## Reference

### Attribute properties

| Attribute property | Default | Description |
|---|---|---|
| `Text` (constructor) | `null` | Label; leave it out for an icon-only button |
| `Svg` | `null` | SVG resource name, e.g. `"settings.svg"` |
| `Role` | `None` | `Confirm` (checkmark) or `Cancel` (X); see [Roles](#roles-confirm-and-cancel) |
| `Placement` | `Secondary` | `Primary` (left) or `Secondary` (right); `Primary` for a `Cancel` role |
| `Order` | `0` | Order among the page's declared actions |
| `Badge` | `null` | Initial badge text |
| `IsVisible` | `true` | Initial visibility |
| `ShowsBusy` | `false` | `IsBusy` follows the async command while it runs; see [A busy action](#a-busy-action) |
| `SpinsWhenBusy` | `false` | The icon turns while the action is busy, rather than only dimming |
| `Haptic` | `None` | A haptic played on tap; see [A haptic on tap](#a-haptic-on-tap) |
| `Command` | `null` | Name of the command property, when not derived from the member |

### PageAction

| Property | Type | Default | Description |
|---|---|---|---|
| `Text` | `string?` | — | Label shown on the button. `null` for icon-only buttons |
| `Svg` | `string?` | `null` | Short name of an embedded SVG; changing it cross-fades |
| `Badge` | `string?` | `null` | Short text in a small pill over the button, e.g. `"3"`; `null` hides it |
| `Content` | `View?` | `null` | A view drawn on the button's circle in place of the icon; the button keeps the taps. See [A view of its own in the button](#a-view-of-its-own-in-the-button) |
| `ShowsDot` | `bool` | `false` | A small dot over the button with no text, for a state rather than a count ("the filter is changed"); ignored while `Badge` has text |
| `BadgeColor` | `Color?` | `null` | The pill's or the dot's colour; `null` is the red of the native tab badges |
| `DarkBadgeColor` | `Color?` | `null` | The `BadgeColor` in dark mode; `null` uses `BadgeColor` in both |
| `IsEnabled` | `bool` | `true` | Whether the button responds to taps |
| `IsBusy` | `bool` | `false` | Work the button started is under way: dimmed, no taps; see [A busy action](#a-busy-action) |
| `SpinsWhenBusy` | `bool` | `false` | The icon turns while `IsBusy`, such as a refresh |
| `IsSelected` | `bool` | `false` | Whether a toggle the button stands for is on; see [A toggle that is on](#a-toggle-that-is-on) |
| `SelectedStyle` | `PageActionSelectedStyle` | `Filled` | How a selected button shows it: `Filled`, or `Tinted` (the glyph in the tint over a faint wash of it) |
| `Tint` | `Color?` | `null` | A colour of the button's own for its glyph or text; it also fills a confirm or a selected button |
| `DarkTint` | `Color?` | `null` | The `Tint` in dark mode; `null` uses `Tint` in both |
| `IsVisible` | `bool` | `true` | Whether the button is shown; the next visible action in the slot takes over |
| `Command` | `ICommand?` | — | Command executed when the button is tapped (fixed at creation); `null` for an action that opens a `Menu` |
| `AsyncCommand` | `IAsyncRelayCommand?` | `null` | The same command, when the action was created with an `IAsyncRelayCommand` (fixed at creation); see [Async commands](#async-commands) |
| `CommandParameter` | `object?` | `null` | Optional parameter forwarded to the command |
| `Placement` | `PageActionPlacement` | `Secondary` | `Primary` (left) or `Secondary` (right) slot (fixed at creation) |
| `Role` | `PageActionRole` | `None` | `Confirm` (checkmark) or `Cancel` (X) (fixed at creation); see [Roles](#roles-confirm-and-cancel) |
| `Menu` | `MenuItems?` | `null` | A menu the button opens instead of running a command; see [An action that opens a menu](#an-action-that-opens-a-menu) |
| `MenuShowsSelection` | `bool` | `false` | With a text action and a `Menu`, the text follows the picked row |
| `Haptic` | `Haptic` | `None` | A haptic played on tap; see [A haptic on tap](#a-haptic-on-tap) |
| `IsStatus` | `bool` | `false` | Shows the action as a status instead of a button; see [A status beside the buttons](#a-status-beside-the-buttons) |
| `FontFamily` | `string?` | `null` | Font of a status's text; `null` is the app's default font |
| `FontSize` | `double` | `13` | Size of a status's text |
| `Description` | `string?` | `null` | What a screen reader says for an icon-only button; the tooltip of a status |
