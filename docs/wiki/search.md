# Search in the header bar

A page declares a search field the way it declares a header button: with an attribute in its view model. Spine draws the field with the header bar, where the platform puts search, and keeps it in step with a string property. The page filters its own list as the text changes; Spine draws no results.

The field is MAUI's `SearchBar`, so the keyboard's search key, the clear button and the keyboard itself are the platform's own. Everything is in the main package, `Plugin.Maui.Spine`.

<img src="images/search-ios.png" width="241" alt="A list of towns filtered by a search field in a row below the header bar on iOS 26"> <img src="images/search-android.png" width="241" alt="The same page on Android, with a Material 3 capsule below the header bar">

## Platforms

iOS, Android, Mac Catalyst and Windows. The field is the platform's own and sits where that platform puts search, which differs on each: [Where the field goes](#where-the-field-goes) has the table.

## Declaring search

Put `[PageSearch]` on the string property that holds the text:

```csharp
public partial class TownsPageViewModel : ViewModelBase
{
    [PageSearch(Placeholder = "Search towns", Submit = nameof(OpenFirstCommand))]
    [ObservableProperty]
    public partial string Query { get; set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<Town> Towns { get; private set; } = AllTowns;

    partial void OnQueryChanged(string value) =>
        Towns = AllTowns.Where(t => t.Name.Contains(value, StringComparison.CurrentCultureIgnoreCase)).ToArray();

    [RelayCommand]
    private Task OpenFirst(string text) => /* the keyboard's search key, with the text */;
}
```

```xml
<!-- Nothing for the field in XAML: the list the page already has is what search filters. -->
<CollectionView ItemsSource="{Binding Towns}" />
```

Spine creates `ViewModelBase.Search`, a `PageSearch`, once before the page first appears. Typing writes `Query`, and setting `Query` in code writes the field, so `Query = ""` clears it.

| Attribute property | Meaning |
|---|---|
| `Placeholder` | The prompt while the field is empty |
| `Submit` | A command run with the text when the search key is pressed: an `ICommand` property (`nameof(OpenFirstCommand)`) or a `[RelayCommand]` method (`nameof(OpenFirst)`) |
| `Placement` | `Automatic` (the default) or `Top`; see below |
| `Width` | How wide the field is at the trailing end of the header bar (iPad, Mac Catalyst), in points; 0 (the default) leaves the platform's width |

The attribute also works on a toolkit field (`[ObservableProperty] private string _query;`). A page has one search field. A property that is not a string, a second `[PageSearch]` or a `Submit` that names no command throws when the page is prepared, with the type and member in the message.

## Changing it while the page shows

`PageSearch` is observable, like `PageAction`:

| Property | Meaning |
|---|---|
| `Text` | The text, the same as the declared property |
| `Placeholder` | The prompt |
| `IsActive` | Whether a search is going on. Set it to `true` to start one from code (the field takes the focus and the keyboard comes up), `false` to end it. It follows the user too; see [While searching](#while-searching) |
| `IsVisible` | Set it to `false` to take the field away; the content moves up. A hidden field still searches: `IsActive = true` shows it for as long as the search goes on and hides it again when the search ends |
| `Placement` | Where the field goes |
| `Width` | How wide the field is at the trailing end of the header bar, in points; `double.NaN` (the default) is 240 on iPad and 140 in the Mac's own sizes. The bar never gives it more than two fifths of its own width |
| `SubmitCommand` | The search key's command (set when the search is created) |

```csharp
Search!.IsActive = true;          // a "Search" row elsewhere on the page
Search.IsVisible = Items.Count > 0;
```

### Behind a button

`Placement = SearchPlacement.Button` puts the search behind a button in the header bar: no field at rest, a magnifier at the trailing end of the bar after the page's own actions, and the field in the bar's place while the search goes on.

```csharp
[PageSearch(Placeholder = "Search towns", Placement = SearchPlacement.Button)]
[ObservableProperty]
public partial string Query { get; set; } = "";
```

Pressing the button starts the search: on iPhone and Android the field takes the header bar's place with the platform's way out (the round X on iOS, the back arrow on Android; see [While searching](#while-searching)), on iPad and the Mac it opens from the button at the trailing end of the bar. When the search ends, the button is back. Spine makes the button, names it for screen readers (*Search*, in the app's language where Spine has it) and hides it while the field shows; there is nothing to write in the page. On Windows, whose search is a field in the title bar, `Button` is `Automatic`.

Use it for a page where search is one of several things to do and a field at rest would take a row from the content: a list with a filter row of its own, a page with a hero. A page that is about finding something keeps the field in view (`Automatic`).

A page that starts its search from something else than the header bar's button, such as a row of its own, hides the field and starts the search itself:

```csharp
Search!.IsVisible = false;        // once, when the page is created

[RelayCommand]
private void Find() => Search!.IsActive = true;
```

Without the attribute, set `Search = new PageSearch { Placeholder = "…", SubmitCommand = … }` yourself and follow `Search.Text` through `PropertyChanged`. Setting `Search = null` removes the field.

## Where the field goes

`Button` shows no field at rest; once the search has started its field goes where `Automatic` puts it.

| | `Automatic` | `Top` |
|---|---|---|
| iPhone | A row below the header bar | A row below the header bar |
| iPad and Mac Catalyst | At the trailing end of the header bar, left of the trailing action; a row below the bar when the window is narrower than 600 points (Split View, a small window) | A row below the header bar |
| Android | A Material 3 capsule in a row below the header bar | The same |
| Windows | In the window's title bar, centred, while the page shows it (`IsTitleBarVisible`) and it has 200 points for the field; a row below the header bar otherwise | A row below the header bar |
| A sheet, anywhere | A row below the sheet's header bar | The same |

- **A field shown only for the search takes its button's place on iPad and the Mac.** With `Placement = Button` (or `IsVisible = false` and a page action of the page's own that sets `IsActive = true`), the field opens at the trailing end of the bar from the button's size to its width and closes to it again, the way Finder's search button does, and the title stays where it is. Spine's button hides itself while the field is there; an action of the page's own does it with `action.IsVisible = !Search.IsVisible`. The search then outlasts the focus while the field has text, so the page keeps what was found; empty, it ends with the focus.
- **In a Mac window's title bar row** the bar's last item, a trailing action or the search field, ends 12 points from the window's edge, as its first starts 12 points after the window buttons.
- **The row is part of the header.** It moves with the page in a push or a pop, the way the title does. Under a floating header (`Overlay`, a large title, or a scroll edge background) content scrolls under the row as well as the bar: `SafeAreaInsets.Top` and the scroll inset include it, and the scroll edge effect or solid background reaches below it.
- **On Apple platforms** the field is the system's own `UISearchBar` in its minimal style, so it looks like the OS version's search field, held to 44 points as a search controller's in a navigation bar (a standalone bar lays it out taller), with 17-point text. UIKit's own cancel button stays off; see [While searching](#while-searching).
- **On Android** it is MAUI's `SearchView` in Material 3's search bar: a fully rounded 56-point capsule 16 points in from the sides, the magnifier centred 24 points in and the text 68 points in, 16-point text, no underline.
- **The keyboard** covers only the list, which Spine already keeps above it (see [The on-screen keyboard](regions.md#the-on-screen-keyboard)).
- **No header bar, no field:** a page with `IsHeaderBarVisible = false` shows no search, except in Windows' title bar, which does not need the header bar.

### In Windows' title bar

On Windows a region page that shows the window's title bar (`IsTitleBarVisible`, the default on the desktop) has its field in the middle of the title bar, `TitleBar.Content`, where File Explorer and Settings put search, and no row below the header bar. It is the same field as the row's, MAUI's `SearchBar` (an `AutoSuggestBox`), up to 360 points wide and 28 tall in the 32-point title bar, so text, the search key and `IsActive` behave as everywhere else; the search follows the focus.

- **It looks like Windows' own search box** everywhere, the row included: Spine gives its `SearchBar` an empty style of its own, so an app's implicit `SearchBar` style (the MAUI template's is transparent and 44 tall) does not reach it.
- **The subtitle gives way.** While the field is in the title bar, the title bar shows no subtitle: it is the page's title, which the header bar shows right under it.
- **Too narrow, it goes in the row.** When the title bar leaves the field less than 200 points, the field goes in the row below the header bar until the window is wide enough, keeping its text.
- **Full screen, the header bar has it all.** A full-screen window (`ToggleFullscreen`) has no title bar, so the field goes in the row and the header bar shows the page's Back and trailing actions again, until the window leaves full screen.
- **Esc ends the search**, as in a Mac or iPad field: the focus leaves the field and the text stays.
- **It follows the page.** Spine swaps the field on every navigation and tab switch, and takes it away while a sheet is open (the sheet's own field is in its row) and on a page without search, `Top` or a hidden title bar.
- **The app's own content comes back.** Whatever the app has put in `TitleBar.Content` is kept while a searching page shows and put back when none does; content the app sets meanwhile is what comes back.
- **Only the page the title bar shows.** That is the current page of the root region (the selected tab's); a page anywhere else, a sheet or a lightbox, keeps its row.
- **`options.Windows.SearchInTitleBar = false`** leaves `TitleBar.Content` to the app; the field then goes in the row below the header bar, as in the table's `Top` column. See [Windows options](windows-options.md#title-bar-desktop-header).
- **A replaced title bar is logged.** An app that sets `Window.TitleBar` to a title bar of its own and leaves `SearchInTitleBar` on gets its field in the row below the header bar, and an error in the log (category `Plugin.Maui.Spine.Search`) naming the page and the option, once per page.

> **Behaviour change.** `SearchInTitleBar` is on by default. A Windows page with `[PageSearch]` and the desktop defaults (title bar shown, header bar hidden) showed no field before, because the row needs a header bar; it now shows one in the title bar. A page that shows both bars has its field move from the row to the title bar. Set `options.Windows.SearchInTitleBar = false` to keep the earlier layout.

The title bar field has been run on Windows 11 with the mouse and keyboard, the app's own `TitleBar.Content`, a replaced title bar, tab apps, the tray and full screen ([#501](https://github.com/jonatansoderberg/Maui.Spine/issues/501)). Narrator and display scales other than 200 % are still to be checked.

<img src="images/search-mac.png" width="482" alt="The search field at the trailing end of the header bar on Mac Catalyst, left of the theme button">

## While searching

When a search starts in the row (the user taps the field, or `IsActive = true`), the header bar gives way to it, the way a `UISearchController` hides its navigation bar and Material 3's search view covers the top app bar. The title, the back button, the page actions and, in a sheet, the sheet's close button slide up and fade, and the field moves up into the header bar's own row, centred on it, while the list glides up into the place of the row the field left — one motion, the same duration and curve. Ending the search runs the same motion back. A field hidden at rest (`IsVisible = false`, the search started from a button of the page's own) changes places with the header bar in its row instead: the bar slides up and fades as the field comes in, and the list does not move at all, neither at the start nor at the end. The screen then shows the field, its clear button while there is text, and one button that ends the search:

- **iOS and Mac Catalyst:** a round button with an X beside the field, the same button as the header bar's page actions (44 points, glass on iOS 26), 11 points from the field, in exactly the frame of the bar's trailing action (in a sheet, of the sheet's close button). This is a little higher than UIKit, which puts an active search field 8 points below the bar's row. It comes in with the search and goes with it, on the same animation as the bar; typing, clearing the text or the keyboard going down do not touch it.
- **Android:** the capsule opens into a search header in the top app bar's row: square, the full width, as tall as the row (48 points), with a divider under it, a back arrow where the bar's navigation icon is and the clear button where its trailing action is. Material 3's search view header is 72 points; Spine keeps the bar's row instead. The page's own list stays below it as the results.

<img src="images/search-ios-active.png" width="241" alt="A search going on on iOS: the header bar has gone, the field sits below the status bar with its clear button and a round close button beside it"> <img src="images/search-ios-sheet-active.png" width="241" alt="The same in a sheet in dark mode: the sheet's title and close button have gone and the field is at the top of the sheet"> <img src="images/search-android-active.png" width="241" alt="A search going on on Android: a flat full-width header with a back arrow, the text and a clear button, under the status bar">

Material 3's own search bar and search view (left) next to Spine's on Android (right), at rest and while searching:

<img src="images/search-android-material.png" width="805" alt="Material 3's SearchBar and expanded SearchView next to Spine's search row at rest and while searching, with the same heights, insets and icons">

- **The keyboard does not autocorrect or suggest words**: the list filters as the text is typed and a partial word is a search of its own, and autocorrect changed it when the field lost the focus, as the user tapped a row the partial word had found.
- **The search lasts until it is ended**, not only while the keyboard is up: after the keyboard's search key the keyboard goes away and the results stay, as in UIKit. It ends with the round X on iOS, back or the back arrow on Android, or `Search.IsActive = false` from code. Ending a search clears its text, so the page shows everything again as the header bar comes back.
- **Leaving the page ends its search**, so the keyboard goes down with it: going back (the back swipe, a back from code), opening another page over it, closing the sheet it is in, or switching tabs.
- **Under Reduce Motion** the change cross-fades on iOS instead of sliding; with Android's animations removed it is immediate.
- **Where the field sits in the bar** (iPad and Mac Catalyst at 600 points and wider) nothing moves, as UIKit keeps the bar on iPad; there, and on Windows, whose field has no button to end a search with, the search follows the focus and the bar stays. The field in the bar has no cancel button.

## Limits

These come later; see `docs/proposals/spine-header-search.md`:

- On iPhone with iOS 26, search at the bottom of the screen above the home indicator.
- Suggestions under the field (on Windows in the title bar's `AutoSuggestBox`), and ⌘F on Mac Catalyst.
- A row that slides away as the list scrolls, and the row below a large title instead of above it.
- Scopes: a menu button next to the field.
