# Regions

A **region** is a full-screen page that participates in Spine's stack-based navigation. Navigating forward pushes a new page onto the stack; navigating back pops it off. The header bar, back button, and slide transitions are handled automatically.

<p align="center">
  <img src="images/region-settings.png" width="210" alt="A region page with the header bar and back button">
  <img src="images/animated-label-and-page-actions.png" width="210" alt="A region page with a page action in the header bar">
  <img src="images/navigation-parameter.png" width="210" alt="A region page opened with a typed parameter">
</p>
<p align="center"><sub>Regions from the sample app: the header bar, the back button, and page actions come with the page</sub></p>

## Platforms

iOS, Android, Mac Catalyst and Windows. The header bar's defaults differ per platform ([Attribute properties](#attribute-properties)), and so does what its backgrounds and its scroll edge become ([Backgrounds](#backgrounds)).

## Declaring a region page

Apply `[NavigableRegion]` to the code-behind class:

```csharp
namespace MyApp.Pages;

[NavigableRegion(Title = "Settings")]
public partial class SettingsPage { public SettingsPage() => InitializeComponent(); }
```

## Navigating to a region page

Inject `INavigationService` into the ViewModel and call `NavigateToAsync<TPage>()`:

```csharp
public partial class MainPageViewModel(INavigationService _navigation) : ViewModelBase
{
    [RelayCommand]
    private async Task OpenSettings() => await _navigation.NavigateToAsync<SettingsPage>();
}
```

Spine automatically decides the presentation style — if the target page carries `[NavigableRegion]` it will be pushed onto the stack; if it carries `[NavigableSheet]` it will be presented as a bottom sheet.

### Showing a page from outside the app

`NavigateToAsync` always pushes: tapping the same shortcut twice would stack two copies. For every way into the app from outside it (app shortcuts, widget and notification taps, links), use `ShowAsync`:

```csharp
await _navigation.ShowAsync<SettingsPage>();
await _navigation.ShowAsync<ScanPage, OpenScanner>(new OpenScanner());
```

| Where the page is | What `ShowAsync` does |
|---|---|
| In front | Nothing moves; a parameter still reaches `OnNavigationParameterAsync` |
| Further down the region's stack | Closes an open sheet, hands over the parameter, and goes back to it in one back transition |
| Not on the stack | Closes an open sheet and pushes it, as `NavigateToAsync` |
| A `[NavigableTab]` page | Switches to the tab |

A region page is looked for in the current region (with tabs, the selected tab's), a sheet page in the open sheet. A page already in front gets its parameter but no `OnAppearingAsync`, since nothing appeared, so act on the parameter in `OnNavigationParameterAsync` when it has to do something. The guard of the page in front (`OnBackRequestedAsync`) still applies to going back.

## Navigating back

```csharp
await _navigation.BackAsync();
```

The back button in the header bar calls this automatically. Implement `OnBackRequestedAsync` to intercept or cancel it:

```csharp
public override async Task<bool> OnBackRequestedAsync()
{
    // e.g. ask the user if there are unsaved changes
    return await _navigation.ShowConfirmAsync("Discard changes?", confirmText: "Discard", isDestructive: true);
}
```

Return `false` to cancel the navigation; return `true` (the default) to allow it.

## Singleton pages

Use `Lifetime = ServiceLifetime.Singleton` to retain state when the user navigates away and returns:

```csharp
[NavigableRegion(Title = "Settings", Lifetime = ServiceLifetime.Singleton)]
public partial class SettingsPage { public SettingsPage() => InitializeComponent(); }
```

## When a page is closed

A page is made each time it is opened, unless its `Lifetime` says otherwise, and let go when it is closed: popped, passed over by `PopToAsync`, replaced as the root, or in a sheet or a lightbox that closes. Spine disconnects the handlers of its views once it has left the window, as MAUI's own navigation does, so the page, its view model and its pictures can be collected.

- **A page the app keeps** and shows again, or a view it takes out of a closed page, is best registered as a singleton (above); Spine leaves those alone. A single view that has to keep its handler takes MAUI's `HandlerProperties.DisconnectPolicy="Manual"`, and the app calls `DisconnectHandlers()` itself when it is done with it.
- **What still holds a closed page** is what the app gave it to: an event of a service that lives as long as the app. Subscribe with `WhileVisible` ([Work that lives with the page](#work-that-lives-with-the-page)), which unsubscribes when the page goes.
- **A service registered as transient that is `IDisposable`** is kept by the app's service provider until the app ends, with everybody listening to its events. A page that subscribes to one, such as `IVoiceSession`, unsubscribes when it is closed.

The Showcase has a check of this for all its pages: start it with the environment variable `SPINE_SHOWCASE_LEAKS=all`, a part of the pages (`2/3`) or their names (`SearchPage,ChatPage`), on Android with `adb shell am start … --es leaks all`. It opens and closes each page twice, prints which are still in memory and what holds them, and exits.

## Keeping a page loaded

A page leaves the window while another is shown over it, and comes back when that page goes back. Most views draw again at once. A GL view does not: SkiaSharp's `SKGLView` on Android gets a new GL context and surface, and the first frames after the page is back are blank, so the page blinks as it slides in. `KeepLoaded` keeps the page in the window, hidden, while the next page is over it:

```csharp
[NavigableRegion(Title = "Calendar", KeepLoaded = true)]
public partial class CalendarPage { public CalendarPage() => InitializeComponent(); }
```

- Only the page right under the front one is kept; one further down leaves the window as before.
- Its `Unloaded` is not raised meanwhile, so what the page stops on `Unloaded` keeps going. `OnDisappearingAsync` and `WhileVisible` still stop as usual.
- Going back, the page is not moved: Spine swaps which of its two layers is in front, on Android with `BringChildToFront`, on iOS and Mac Catalyst with `BringSubviewToFront`, on Windows with a z-index, so no page leaves the window to change places.

## Lifecycle hooks

Override these methods in the ViewModel to react to navigation events:

```csharp
public partial class SettingsPageViewModel : ViewModelBase
{
    public override async Task OnAppearingAsync(NavigationDirection navigationDirection)
    {
        // navigationDirection == NavigateTo  ? page was pushed
        // navigationDirection == Back        ? returned to this page from a child page
        await LoadDataAsync();
        await base.OnAppearingAsync(navigationDirection);
    }

    public override Task OnDisappearingAsync(NavigationDirection navigationDirection)
    {
        // Called just before the page leaves the screen
        return base.OnDisappearingAsync(navigationDirection);
    }

    public override async Task OnResumedAsync()
    {
        // Called when the app comes back to the foreground while this page is shown
        await LoadDataAsync();
        await base.OnResumedAsync();
    }
}
```

`NavigationDirection` values:

| Value | Meaning |
|---|---|
| `None` | Page set as root (first shown) |
| `NavigateTo` | Page was pushed onto the stack |
| `Back` | Returned to this page because a child was popped |

### Coming back to the app

`OnResumedAsync` is called when the app returns to the foreground, or its window is activated again, on the pages that are **shown**: the current page of the region (or of the selected tab), and of an open sheet together with the page under it. Pages covered by another page on the stack, or on another tab, are not called; they get `OnAppearingAsync` when they are shown again. The page does not subscribe to window events itself; Spine owns the window.

It is not called at launch, because the first `OnAppearingAsync` covers that. It is called only after the app was deactivated, and anything that takes the window out of the foreground or out of focus counts: going to the background, but also the notification shade or a system dialog on a phone, and another window on the desktop. Keep the override cheap, or check whether anything actually changed.

Spine does not follow the calendar day. A page that shows "today" compares the date when it comes back, and runs its own timer to midnight if it must turn while it is on screen:

```csharp
public override async Task OnResumedAsync()
{
    var today = DateOnly.FromDateTime(DateTime.Now);

    if (Day != today)
        await ShowDayAsync(today);

    await base.OnResumedAsync();
}
```

## Header bar

Three settings shape the header bar. Each is on the page attribute, is an app-wide default in `options.RegionDefaults` / `TabDefaults` / `SheetDefaults`, and can be set on the page's view model while the page is shown. They are independent: every combination works.

| Setting | Decides |
|---|---|
| `HeaderBar` (`Normal`, `Overlay`) | Where the content starts: below the bar, or at the top of the screen behind it |
| `LargeTitle` | Whether the page opens on a large title that collapses into the bar |
| `HeaderBarBackground` (`Auto`, `Solid`, `Transparent`, `SoftEdge`, `SoftStatusBar`, `HardEdge`) | What is behind the bar's title and actions when content is under the bar |

`HeaderBarForeground` (a fixed colour for the title and the action icons) and `StatusBarStyle` (the clock's colour) go with a page whose top is a photo. The sample's **Header bar** page combines all of them live, explains each choice and shows the code for the combination on screen.

### Backgrounds

The background only shows once content scrolls under the bar, as behind a navigation bar. At rest the bar shows nothing, under `Normal` and `Overlay` alike: an `Overlay` page's top sits under the bar without it. `Normal` and `Overlay` treat every background the same; they differ only in where the content starts.

| Value | iOS / Mac Catalyst 26 | iOS / Mac Catalyst before 26 | Android | Windows | Pick it for |
|---|---|---|---|---|---|
| `Auto` (default) | The navigation bar's default, on a region or tab page whose list fills it from the top: `SoftEdge` on iOS 26, `HardEdge` from iOS 27; `Solid` otherwise | `Solid` | `Solid` | `Solid` | Almost every page: the platform's own bar |
| `Solid` | The page's colour; content under the bar is hidden | Same | Same | Same | A classic bar; a photo page whose bar closes once the list scrolls |
| `Transparent` | Nothing; content shows through, the title floats over it | Same | Same | Same | A photo or a map under an `Overlay` bar |
| `SoftEdge` | UIKit's scroll edge effect, soft style: content fades and blurs into the whole header (on iOS 27 Spine stretches UIKit's soft edge back over the header, as on 26) | `Solid` | Android 12+: the rows under the header blurred, darkened as iOS 26 does, fading out from inside the bar to below it. Before 12: the page's colour, slightly see-through, fading out below the bar | The page's colour, slightly see-through, fading out below the bar | The iOS 26 navigation bar look, on every version |
| `SoftStatusBar` | The soft effect behind the status bar only; content behind the title and the actions stays sharp | `Solid` | The same as `SoftEdge`, behind the status bar only | The same band behind the status bar only | A light bar, where rows should stay readable behind the title |
| `HardEdge` | The hard style: a frosted, nearly opaque band with a clear edge | `Solid` | Android 12+: the rows blurred with the page's colour over them, frosted, with a hairline at the bar's bottom edge. Before 12: the page's colour, nearly opaque, with the hairline | The page's colour, nearly opaque, with the hairline | The iOS 27 navigation bar look, on every version and platform |

`Auto` resolves the same way under `Overlay` as under `Normal`. With Reduce Transparency on (iOS/Mac), or transparency effects off (Windows), every scroll edge value is `Solid`. `ViewModelBase.EffectiveHeaderBarBackground` says what the page got: what `Auto` resolved to, and `Solid` where a scroll edge value could not be drawn.

<p align="center">
  <img src="images/header-bar-backgrounds-ios.png" width="820" alt="The five backgrounds on iOS 26 with cards scrolled under the bar">
</p>
<p align="center">
  <img src="images/header-bar-backgrounds-ios-dark.png" width="820" alt="The five backgrounds on iOS 26 in dark mode">
</p>
<p align="center">
  <img src="images/header-bar-backgrounds-android.png" width="820" alt="The five backgrounds on Android with cards scrolled under the bar">
</p>
<p align="center"><sub>The same list scrolled under a normal bar: iOS 26 light and dark, then Android, where <code>Auto</code> is <code>Solid</code></sub></p>

- **`Solid` under `Normal`** gives the bar a row of its own; the content starts and stays below it. Under `Overlay` or a large title, where content starts under the bar, the colour fades in over the first `HeaderBarConstants.ScrollEdgeFadeLength` points of scroll, so at rest it looks the same.
- **The scroll edge values are hidden at rest.** UIKit's edge effect is hidden until the scroll source leaves its top, so the hard band of iOS 27 (and any edge over an `Overlay` page's photo) only appears once content scrolls under the bar; the Android and Windows stand-ins fade in over the first `HeaderBarConstants.ScrollEdgeFadeLength` points. The colour is the page's own background when it has an opaque one, otherwise what the platform paints behind pages (the system background on iOS, the window background on Android).
- **`Transparent` and the scroll edge values under `Normal`** lay the page out under the bar, and Spine adds `Top` to the scroll source's `SafeArea.ScrollInset`, so the first row starts below the bar at rest and scrolls under it.
- **`Auto` follows the navigation bar's default:** `SoftEdge` on iOS 26, `HardEdge` from iOS 27. Spine pins the style per version rather than leaving it to UIKit's automatic style, which is soft on iOS 26.4 and hard on iOS 27.0.
- **`SoftStatusBar`** puts UIKit's interaction on a view of its own, as tall as the status bar, holding a label: UIKit sizes the effect to the labels, images and controls in the container and ignores an empty one.
- **Before `Auto` on iOS 26 or later picks a scroll edge value,** the page's scroll view (`HeaderBar.ScrollSource`, or else the first `ScrollView` / `CollectionView`) must fill the page from the top: every container between the page and the list holds only the list, or is a grid in which the list spans all rows (a list with a floating button). A page with fixed content above its list keeps `Solid`, so nothing that does not scroll ends up under the bar. Sheets keep `Solid`.

### Overlay header

A page that opens on a photo, a map or a hero wants the content to start at the top of the screen with the header floating over it, in a colour that reads on the image:

```csharp
[NavigableRegion(Title = "Trip",
                 HeaderBar = HeaderBarMode.Overlay,
                 HeaderBarForeground = "#FFFFFF",
                 StatusBarStyle = StatusBarStyle.LightContent,
                 SafeAreaEdges = PageEdges.Left | PageEdges.Right)]
```

<p align="center">
  <img src="images/header-bar-overlay-ios.png" width="820" alt="An overlay page at rest, and scrolled with each background">
</p>
<p align="center"><sub>An <code>Overlay</code> page at rest, then scrolled with each background (iOS 26)</sub></p>

- `HeaderBar = Overlay`: the content host is not padded at the top; the title row and the actions sit over the content, pushed down by the status bar. Page actions keep their glass on iOS 26, which is what makes them readable over imagery. Where there is no glass, each icon action sits on a circle instead. With `HeaderBarGlass.Regular` that is a tonal circle in the surface container's tone, slightly translucent, with the icon in the foreground colour (on Windows and iOS before 26; Android keeps Material 3's standard icon button, with no container, as its top app bar has); with `Clear` it is a dark translucent circle. The tonal circle is dark under a light icon (dark mode, or `HeaderBarForeground = "#FFFFFF"`) and light under a dark one. The circle fades out as the bar's background fades in on scroll, so a scrolled page shows the plain Material icon button, and it comes back at rest. A `Transparent` background never fades in, so its buttons keep their circles.
- The page keeps clear what it wants to. `ViewModelBase.SafeAreaInsets.Top` reports status bar plus header height (`HeaderBarConstants.BarHeight`); a list takes it with `SafeArea.ScrollInset="Top"` to start below the bar, or leaves it off to start its first item (a photo) under the bar. Spine does not add a top inset under `Overlay`.
- `HeaderBarForeground`: the title and the action icons take this colour instead of the theme's. It stays fixed on a `Solid` or scroll edge bar too, where white disappears in light mode; `Transparent` is the background that goes with it.

- `HeaderBar.Backdrop`: the image that lies behind the bar, for a page that opens on a photo. Each of the bar's buttons is tinted for the part of the image behind it, white over a dark part and black over a light one, and the tint follows the image as the page scrolls. A button the image has left follows the theme again (or `HeaderBarForeground`, when the page fixes one). Use it instead of a fixed `HeaderBarForeground` when the photo is not the same tone everywhere, or changes:

  ```csharp
  public HomePage()
  {
      InitializeComponent();
      HeaderBar.SetBackdrop(this, Hero.Photo);   // an Image somewhere in the page's scroll content
  }
  ```

  ```xml
  <ContentView ... HeaderBar.Backdrop="{x:Reference Photo}">
  ```

  The image's source has to be one Spine can read the pixels of: a file in the app package, a stream or a URI. The sampling is `ImageBackdrop` in `Plugin.Maui.Spine.Svg`, the same that `HeroCollectionView`'s adaptive overlay uses for the views in its own header; it reads the image itself, so a scrim or a gradient drawn over the photo is not counted. An image drawn scaled (its own `Scale` or a parent's, as when a page stretches its hero while it is pulled past its top) is read where it is drawn. A button with a `Tint` of its own keeps it. The page's header has to follow its scroll (an `Overlay` bar, a large title or a scroll edge background), which is what a page that opens on a photo has.
- `PullStretch.Mode`: the photo fills the gap above it when the page is pulled past its top. On iOS and the Mac a scroll view can be dragged past its top and springs back; its content moves down with the finger, and the page's background shows above a photo that should reach the top edge. Set it on the photo and on what is drawn over its top edge:

  ```xml
  <ScrollView>
      <VerticalStackLayout>
          <Grid HeightRequest="300">
              <Image x:Name="Photo" Source="forest.jpg" Aspect="AspectFill"
                     PullStretch.Mode="Uniform" PullStretch.Anchor="Right" />
              <BoxView HeightRequest="130" VerticalOptions="Start" PullStretch.Mode="Vertical" ... />
              <Label Text="{Binding Phrase}" VerticalOptions="Start" PullStretch.Mode="Pinned" />
              <Label Text="{Binding Title}" VerticalOptions="End" />
          </Grid>
          ...
      </VerticalStackLayout>
  </ScrollView>
  ```

  | `PullStretch.Mode` | The view |
  |---|---|
  | `None` (default) | Moves down with the content |
  | `Uniform` | Grows in both directions and keeps its proportions: a photo |
  | `Vertical` | Grows in height only: a gradient or a plain surface |
  | `Pinned` | Keeps its size and its place on the screen while the content moves down under it: a line of text beside the bar's buttons |

  A view without a mode follows the content, so a title on the photo's bottom edge stays on the first row under it. A `Uniform` photo is wider than the page while it is stretched; `PullStretch.Anchor` says which side stays on the page's edge: `Center` (default), `Left` or `Right`, for a photo whose subject stands at one side.

  The view is drawn with a transform, so nothing is laid out while the finger moves, and its `Scale`, `ScaleY`, `TranslationX` and `TranslationY` are taken over. A parent with `IsClippedToBounds` cuts the photo off at its old top edge. It works in a `ScrollView` and in the header of a `CollectionView`; a list whose header also collapses is [HeroCollectionView](hero-collection-view.md), which stretches its header itself. Android and Windows open no gap at the top, and the property does nothing there.
- `StatusBarStyle`: applied when the page appears, when the page changes it, and on a theme change. On Android it sets the window's light/dark status bar appearance. On iOS it needs `<key>UIViewControllerBasedStatusBarAppearance</key><false/>` in `Info.plist`; without it Spine logs a hint and leaves the bar alone.
- The background stays out of the way at rest, whichever it is: a photo under the bar is untouched until the page scrolls. `Auto` gives the platform's bar once it does; `Transparent` keeps the photo showing through at every offset.

### Large title

The iOS large title and the Material 3 medium top app bar: the page opens on its own large title, and as that title scrolls away under the bar the bar's own title fades in.

```csharp
[NavigableRegion(Title = "Inbox", LargeTitle = true)]
```

```xml
<CollectionView ItemsSource="{Binding Messages}">
    <CollectionView.Header>
        <HeaderBarLargeTitle />
    </CollectionView.Header>
    …
```

`HeaderBarLargeTitle` shows the page's title (set `Text` to show something else) in the platform's large-title size, weight, row height and margin, in the header's `HeaderBarForeground` when the page fixes one and in the app's label style otherwise. Spine measures it to decide when the bar's title fades in, wherever it sits in the scroll content, and the two cross-fade: the large title fades out as the bar's title fades in, and back as the page returns to the top. For a title of your own, the numbers are public on `HeaderBarConstants` (`LargeTitleFontSize`, `LargeTitleFontAttributes`, `LargeTitleHeight`, `LargeTitleMargin`); set `HeaderBar.CollapseDistance` on the page to where its text has gone.

- A large title always has content scrolling under the bar, so the page is laid out under it. Under `Normal`, Spine adds `Top` to the scroll source's `SafeArea.ScrollInset`, so the large title starts right under the bar without the page doing anything.
- The background is whatever `HeaderBarBackground` says: with `Auto` that is the navigation bar's own scroll edge on iOS 26 and later, and a bar that turns from transparent to the page's colour elsewhere.
- `Overlay` and `LargeTitle` combine: a hero with a greeting in it, and `HeaderBar.CollapseDistance` set to where the greeting has gone. A photo has nothing under the bar to hide while most of it is still showing, so on a page that names its photo with `HeaderBar.Backdrop` the bar's background waits for the bar's title: it fades in over the last `HeaderBarConstants.ScrollEdgeFadeLength` points before the collapse distance, instead of at the first point of scroll as a band across the photo. `HeaderBar.ScrollEdgeStart` sets another start, and is what a page without a `Backdrop` sets to get the same.
- A list under a hero that collapses is [HeroCollectionView](hero-collection-view.md#on-the-pages-header-bar): on an `Overlay` page it needs none of this. The bar's title and background follow the hero's collapse without `LargeTitle`, a collapse distance or a start, and the bar's buttons are tinted for its photo.
- `HeaderBar.ScrollSource` (on the page) names the `ScrollView` or `CollectionView` to follow. Without it Spine follows the page's first one, and waits for it when the page builds it later (a state view that swaps in its body). On iOS Spine reads the native scroll offset, because MAUI's `CollectionView` stops raising `Scrolled` while only its header is on screen.
- The bar's title fades in over the last `HeaderBarConstants.LargeTitleFadeLength` points before the collapse distance: `HeaderBar.CollapseDistance` when the page sets it, otherwise the offset at which the `HeaderBarLargeTitle`'s text has gone under the bar (its top in the scroll content plus half its row and half its font size), otherwise `HeaderBarConstants.LargeTitleCollapseDistance`.
- `ViewModelBase.HeaderBarCollapseProgress` (0 to 1) follows the title's fade, for a page that fades something of its own with it. It is kept on every page whose header follows its scroll, an `Overlay` page without a large title included; a `HeroCollectionView` has its own `CollapseProgress`, which runs over the whole collapse.
- With Reduce Motion on (iOS), animations removed (Android) or animation effects off (Windows) there is no fade: the title and the background switch at the middle of their ranges.
- The large-title constants are per platform: 34-point bold in a 52-point row on iOS (26-point bold in a 40-point row with the Mac idiom), 24 sp in 56 dp on Android (Material 3 medium top app bar), 28 bold in a 48-point row on Windows, all with the page margin at the sides (`HeaderBarConstants.LargeTitleMargin`).

### The title's style

The bar's title is a `Label` with the platform's own title typography: 17 points and bold on iOS, 22 sp and regular on Android, 15 points and bold on the Mac, 14 points and bold in a header bar on Windows, in the app's default font. Give it another with a `Style` keyed `HeaderBarTitle` in the app's resources (`App.xaml`, or a dictionary merged into it such as `Styles.xaml`). When the app defines the key, Spine sets that style on the title of every header bar: regions, tabs and sheets. Without the key the title keeps the platform's typography.

```xml
<!-- Resources/Styles/Styles.xaml -->
<Style x:Key="HeaderBarTitle" TargetType="Label">
    <Setter Property="FontSize" Value="17" />
    <Setter Property="FontAttributes" Value="Bold" />
</Style>
```

- Spine looks the key up when a header bar's title is created, in the application's resources and the dictionaries merged into them. A page's own resources are not searched.
- `TextColor` in the style has no effect. The title is black or white with the theme, or the page's `HeaderBarForeground`.
- The large title is not styled by this key: `HeaderBarLargeTitle` has the platform's large-title size and weight.
- A title can open a menu: set `TitleMenu` on the page's view model and the title, the bar's and the large one, ends in a chevron and opens the platform's menu on a tap ([Menus](menus.md#on-the-page-title)).

### Scroll edge

How the iOS 26 effect is drawn. On a page that gets `SoftEdge` or `HardEdge`, the header's title row gets a `UIScrollEdgeElementContainerInteraction` pointing at the scroll view, and UIKit draws the edge effect as it does behind a `UINavigationBar`: from the top of the screen over the status bar and the whole bar. The glass page actions stay as they are.

- UIKit sizes the effect to the elements in the container view (labels, images, controls), not to the container itself: an empty view in the container does not count, and the effect stops below the lowest element. That is why the title label fills the bar's height. A page with a visible header bar but an empty title has nothing for UIKit to size the effect to.
- Under an inline title with `HardEdge` the label ends with the 44-point item row instead, because that is where UIKit's own hard band stops behind an inline navigation bar title (see [Header bar height](#header-bar-height)).
- **The effect is as wide as the scroll view.** UIKit draws it inside the scroll view, so a list with a side `Margin`, or inside a parent with side `Padding`, leaves the bar's sides without it. Let the scroll source reach the page's sides and keep the page margin inside it: `SafeArea.PageMargin="True"` on a `CollectionView` (see [Lists inside the page margin](#lists-inside-the-page-margin)), `HeaderBarConstants.PagePadding` on a `ScrollView`'s content. Spine writes a `[Spine]` line to the console, once per page, when the scroll source is narrower than the page.
- The Android and Windows versions are a [material](materials.md) behind the bar and fade in as rows pass under it. On Android 12+ that is a real blur of the rows.
- **iOS 27.** UIKit's soft edge only covers the status bar from iOS 27: its progressive blur layer is cut to the status bar's height. For `SoftEdge`, Spine finds that layer and keeps it as tall as the header plus 36 points, which stretches the blur's mask with it. It also puts back the darkening iOS 26 applied (22 % in light mode, 40 % in dark). The result was measured against iOS 26.4 band by band, for sharpness and luminance. The layer is found by its structure, not through private API; where it is not found, the edge stays UIKit's own.

### Lists inside the page margin

Every page lines its content up with the header bar's outermost buttons: `HeaderBarConstants.PageMargin`, 16 points (20 on wide iPhones and iPad, 16 dp on Android). A `CollectionView` gets that margin inside itself with one attached property, so the list still reaches the page's sides and the scroll edge covers the whole bar:

```xml
<CollectionView ItemsSource="{Binding Tiles}" SafeArea.PageMargin="True">
    <CollectionView.ItemsLayout>
        <GridItemsLayout Orientation="Vertical" Span="2" HorizontalItemSpacing="10" VerticalItemSpacing="10" />
    </CollectionView.ItemsLayout>
    ...
</CollectionView>
```

- The rows, the `Header` and the `Footer` are laid out inside the margin; give them no side margin of their own. A grid keeps the margin at its outer edges only, and the gap between its columns is `HorizontalItemSpacing`. With a uniform margin on each item instead, that gap would come out twice the outer edge.
- **iOS and Mac Catalyst, a list:** each row's view gets the page margin added to its own `Margin`, and so do the list's header, footer and empty view (once, as the list makes them; the margin comes off again if `PageMargin` is turned off or the list becomes a grid). The rows' own side margin should therefore be zero. On iOS 26, MAUI 10.0.60 and later give every section of a list `ContentInsetsReference = None`, so neither the collection view's layout margins nor a side content inset reach the rows any more (#842).
- **iOS and Mac Catalyst, a grid:** the margin becomes the collection view's layout margins, and its compositional layout lays its sections out inside them (`ContentInsetsReference = LayoutMargins`); the header and footer get it as their content insets. On iOS 26 and macOS 26 with MAUI 10.0.60 or later the sections ignore it, and there `SafeArea.PageMargin` does nothing for a grid: its cells, its header and its footer reach the list's sides (#937; MAUI has been asked for a way in). The same margin on every cell would double the gap between the columns. Until there is a way in, give the header and the footer the page margin as their own side `Margin`, and each cell a margin by its column, keeping `HorizontalItemSpacing`: `left = PageMargin − column × 2 × PageMargin / Span` and `right = 2 × PageMargin / Span − left`. The cells are then equally wide and start at the page margin. In a grid of three or more columns the outermost cells are drawn a few points outside their slots (the margin is negative), which is fine for a grid whose items stay put and shows while cells move in a reorder. `GridPageMargin` in the Showcase (`samples/MauiSpineSampleApp/Controls`) does both, only where it is needed.
- **Android:** the margin is added to the `RecyclerView`'s padding (with `clipToPadding` off, as for `SafeArea.ScrollInset`), on top of the negative padding MAUI gives a list with item spacing.
- **Windows:** the margin is added to the list's `Padding`.
- A `ScrollView` has no `PageMargin`: put `Padding="{x:Static HeaderBarConstants.PagePadding}"` on its content, or `Padding="{PagePadding Top=12}"` when the content also has a top of its own. Both give the page margin at the sides. A bottom is seldom needed: a page that scrolls under the bottom bar gets 24 points after its last row from Spine ([Scrolling under a bar](#scrolling-under-a-bar)); `{PagePadding Top=12, Bottom=24}` is for content that does not scroll, such as a short sheet.

### A row under the header bar

A page whose content is about one thing, or depends on one choice for all of it, keeps that in view as part of the header: whose figures and which period, above a report that scrolls. `SpinePage.HeaderRow` is a view in a row of its own below the bar, as the [search row](search.md) is:

```xml
<SpinePage ...>
    <SpinePage.HeaderRow>
        <VerticalStackLayout Padding="{x:Static HeaderBarConstants.PagePadding}" Spacing="10" Margin="0,4,0,8">
            <Label Text="{Binding PersonName}" HorizontalTextAlignment="Center" />
            <SegmentedControl SelectedIndex="{Binding PeriodIndex}">
                <Segment Title="7 d" />
                <Segment Title="30 d" />
            </SegmentedControl>
        </VerticalStackLayout>
    </SpinePage.HeaderRow>

    <ScrollView> ... </ScrollView>
</SpinePage>
```

- **The row is part of the header.** It moves with the page in a push or a pop, the way the title does. Under a floating header (`Overlay`, a large title, or a scroll edge background) the content scrolls under the row as well as the bar: `SafeAreaInsets.Top` and the scroll inset include it, and the scroll edge effect or solid background reaches below it. Fixed content above a page's list would keep the bar `Solid` (see [Scroll edge](#scroll-edge)); in the header row it does not.
- **Its height is its own:** the row is laid out at the height it asks for, across the page's width inside the safe area, and a change in that height (a line that wraps, a part shown or hidden) moves the content with it. It gets no side margin from Spine: give it `HeaderBarConstants.PagePadding`, as the page's content has.
- It gets the page's `BindingContext`, as `Footer` does.
- **With a search row** the header row goes below the field. While a search takes the bar's place the row goes up with the bar and fades, and the content moves into its place.
- A page without a header bar (`IsHeaderBarVisible = false`) shows no header row.

### Changing the header while the page is shown

`HeaderBarMode`, `LargeTitle`, `HeaderBarBackground`, `HeaderBarForeground` and `StatusBarStyle` are properties on `ViewModelBase`. The attribute sets them before the page appears; set them later and Spine resolves the header again (`Auto`, Reduce Transparency and the fallbacks included) and lays the page out again, under the bar or below it.

```csharp
// In the page's view model, e.g. from a setting:
HeaderBarBackground = HeaderBarBackground.HardEdge;
LargeTitle = true;
```

Opt out of the iOS 26 effect app-wide with `options.RegionDefaults.HeaderBarBackground = HeaderBarBackground.Solid` (and the same on `TabDefaults`), or per page on the attribute.

### Header bar height

The header bar is a row of items (`HeaderBarConstants.Height`: the back button, the title, the page actions) with the bar below it. `HeaderBarConstants.BarHeight` is the whole bar, measured from under the status bar. Everything that depends on the header's height uses it: where content below the bar starts, `SafeAreaInsets.Top` and the scroll inset under a floating bar, a `Solid` background, the Android/Windows scroll edge band, and the element UIKit sizes the scroll edge effect to.

| Platform | `Height` (items) | `BarHeight` (bar) |
|---|---|---|
| iOS / Mac Catalyst 26 and later | 44 | 54: the items at the top, 10 points of bar below, as `UINavigationBar` |
| iOS / Mac Catalyst before 26 | 44 | 44 |
| Mac Catalyst with the Mac idiom | 32 | 40 |
| Android | 48 | 48 |
| Windows | 32 | 32 |

The title's text centres on the item row, not on the whole bar, so it lines up with the buttons. Measured against a `UINavigationController` on the iOS 26 simulator: the bar is 54 points in a region and in a sheet (where it starts 16 points below the sheet's top edge), and a large title's 52-point row starts at the bar's bottom edge. The scroll edge effect differs by case. The soft style fades a little past the bar's bottom edge. The hard band ends at the bar's bottom edge under a large title and in a sheet. Under an inline title in a region, UIKit's hard band stops at the bottom of the items, 10 points above the bar's edge, and Spine does the same.

## Scrolling under a bar

A page whose `ScrollView` or `CollectionView` reaches its bottom edge scrolls under the bottom bar — the home indicator,
Android's gesture bar, the floating tab bar inside the tab host — by default, as a list does under a navigation
controller: nothing to set on the page. Spine leaves `Bottom` out of the page's `SafeAreaEdges` and gives that scroll
view `SafeArea.ScrollInset="Bottom"`, so the content runs to the screen's edge while scrolling and the last row still
comes clear of the bar. A page shorter than the screen scrolls only as far as its last row needs to clear the bar, not the whole
inset into empty space (on iOS and Mac Catalyst, where MAUI makes the content at least as tall as the `ScrollView`). Without it the content stops above the bar and is cut off there.
Spine works that range out again whenever a `ScrollView`'s content is measured anew, so sections that appear after the
page opened (data that loads, `IsVisible` turned on) still scroll into view: the content's size alone did not change
while it stayed shorter than the screen, and such a page could not be scrolled to its end (#911).

**The last row ends 24 points above the bar.** On such a page Spine also keeps
`HeaderBarConstants.PageBottomSpace` (24 points) after the last row, on top of the bar's inset: the page's content needs
no bottom padding, margin or spacer of its own, and every page ends the same distance from the bar. The space belongs
to what scrolls, like the inset: a list's rows still draw to the bottom edge while scrolling, and a `ScrollView` whose
content fits the screen does not scroll because of it. It is the scroll view's `SafeArea.BottomSpace`; set that
yourself for another distance, or `SafeArea.BottomSpace="0"` for content that ends flush with the bar (a photo that
runs to the edge). `SpineForm` keeps the same space wherever it is.

```xml
<!-- nothing to write: the last row ends 24 points above the home indicator or the tab bar -->
<CollectionView ItemsSource="{Binding Rows}" SafeArea.PageMargin="True" />

<!-- the page's own distance -->
<ScrollView SafeArea.BottomSpace="48"> … </ScrollView>
```

"Reaches the bottom edge" means every container between the page and the scroll view holds only that branch, or is a
grid in which it spans to the last row (a list with a floating button over it). A page with a footer under its list,
inside the page or as `SpinePage.Footer` (a chat's composer), keeps its bottom padding, so the footer stays clear of
the home indicator, and its list gets no space from Spine: the distance to the footer is the page's.

The default applies to a page that leaves its bottom edge to Spine. That is a page that says nothing about its edges,
and also one whose edges, on the attribute or in `options.RegionDefaults` / `TabDefaults` / `SheetDefaults`, are what
Spine sets itself: `SafeAreaEdges` without `Bottom` and nothing else removed, `ScrollInset` empty or `Bottom` (what an
app wrote before the default existed; it can be deleted). A page that names any other set of edges keeps exactly what
it set, and so does one that writes `SafeAreaEdges = PageEdges.All` or `ScrollInset = PageEdges.None` on its own
attribute, or `SafeArea.ScrollInset` on the scroll view. Turn it off with
`options.RegionDefaults.ScrollUnderBottomBar = false` (and `TabDefaults` / `SheetDefaults`).

**A floating button or a fixed footer.** `ViewModelBase.SafeAreaInsets.Bottom` is the bottom bar's inset on a page
that scrolls under it: the home indicator or the gesture bar, and inside the tab host the tab bar as well. A button
that floats over the list sits clear of the bar with it, without arithmetic of the app's own:

```xml
<Grid>
    <CollectionView ItemsSource="{Binding Rows}" />
    <Button Text="Add" HorizontalOptions="End" VerticalOptions="End"
            Margin="{Binding SafeAreaInsets}" TranslationY="-16" TranslationX="-16" />
</Grid>
```

The value is zero on the edges Spine pads, so the same markup is right on a page that does not scroll under the bar.

Only a page that must keep a different set of edges needs the rest of this section; the default above covers a list that reaches the bottom edge.

Excluding an edge from `SafeAreaEdges` lets content draw behind that bar — the home indicator, the gesture bar, or the floating tab bar inside the tab host. A list that does this still has to let its last row scroll clear of the bar. Give the list the inset as a *content inset* instead of a spacer:

```xml
<CollectionView ItemsSource="{Binding Rows}" SafeArea.ScrollInset="Bottom" />
```

`SafeArea.ScrollInset` works on `ScrollView`, `CollectionView` and `HeroCollectionView`. It reads the page's `ViewModelBase.SafeAreaInsets` (non-zero only on the edges Spine is not padding; inside the tab host the bottom value includes the tab bar) and applies it natively: `UIScrollView.ContentInset` on iOS and Mac Catalyst, padding with `clipToPadding` off on Android, `Padding` on Windows. The rows keep drawing through the bar; only the scrollable range grows. Rotation and tab-bar changes flow through automatically.

To apply it without touching the list, set it on the attribute — or once for every page through `options.RegionDefaults.ScrollInset` (and `TabDefaults` / `SheetDefaults`):

```csharp
[NavigableRegion(SafeAreaEdges = PageEdges.Top | PageEdges.Left | PageEdges.Right,
                 ScrollInset = PageEdges.Bottom)]
```

Spine then sets `SafeArea.ScrollInset` on the page's first `ScrollView` or `CollectionView`, and with a bottom inset the 24 points after the last row as well (`SafeArea.BottomSpace`). A view that sets its own `SafeArea.ScrollInset` keeps it and gets no space from Spine: give it `SafeArea.BottomSpace="24"` (`HeaderBarConstants.PageBottomSpace`) beside the inset.

## The on-screen keyboard

While the on-screen keyboard is up, the page ends where the keyboard begins: the content host's bottom padding becomes the part of the region the keyboard covers, so a list shrinks, a footer moves up with it, and a field at the foot of the page stays in view. The padding moves with the keyboard: inside a UIKit animation with the keyboard's own duration and curve on iOS, frame by frame from `WindowInsetsAnimationCompat` on Android. It works the same in a region, a tab and a sheet, and nothing is needed on the page.

Only the region that holds the focused field moves. A page under an open sheet, or in another tab, stays where it is. A floating or undocked keyboard (iPad, or Gboard's floating mode) covers nothing the page could move away from, so it changes nothing.

`ViewModelBase.KeyboardInset` reports how far the keyboard covers the region, in device-independent units, and goes back to `0` when it hides. While it is up, `SafeAreaInsets.Bottom` is `0`: the page no longer reaches the home indicator or the gesture bar, so a list with `ScrollInset = Bottom` loses that extra space above the keyboard.

A page that handles the keyboard itself turns it off on the attribute, or for every page through `options.RegionDefaults`, `TabDefaults` and `SheetDefaults`. `KeyboardInset` is still reported:

```csharp
[NavigableRegion(Title = "Chat", KeyboardAvoidance = false)]
```

`KeyboardAvoidance` can also be changed on the view model while the page is shown.

**MAUI's `SafeAreaEdges="SoftInput"`** has no effect inside a Spine page. Spine turns off MAUI's safe-area handling on its hosts so that it can pad each page itself, and the keyboard inset goes through that same handling. Use `KeyboardAvoidance` and `KeyboardInset` instead.

**On Android** Spine sets the activity window to `adjustResize`. Edge to edge, that no longer resizes the window: it hands the keyboard's height to Spine, which lifts the page. `adjustPan` would slide the whole window, header bar included, on top of that.

## Work that lives with the page

Three members of `ViewModelBase` take care of the bookkeeping a live page otherwise repeats: a timer with its own cancellation, subscribe-on-appear/unsubscribe-on-disappear with a dispatch to the UI thread, and a refresh on resume.

```csharp
public LiveViewModel(IScoreService scores)
{
    // Runs on the UI thread when the page appears, then every 15 s; pauses in the background and
    // while the page is hidden; runs again at once when the page or the app is back.
    Poll(TimeSpan.FromSeconds(15), ct => RefreshAsync(ct));

    // Subscribed while the page shows, handler marshalled to the UI thread. Overloads for
    // Action, Action<T> and EventHandler<T>; a raw (subscribe, unsubscribe) pair for anything else.
    WhileVisible(h => scores.Changed += h, h => scores.Changed -= h, OnScoresChanged);
}

// A load that should not outlive the page: PageLifetime cancels when the page is left.
private Task RefreshAsync(CancellationToken ct) => _scores.LoadAsync(PageLifetime);
```

| Member | Starts | Stops |
|---|---|---|
| `PageLifetime` | a new token when the page appears | cancelled when the page disappears (not on backgrounding) |
| `Poll(interval, work)` | when the page appears, and again at once on activation | while the page is hidden or the window is deactivated |
| `Poll(ClockBoundary, work)` | when the page appears, then on each second, minute, hour or midnight of the local clock, and at once on activation; see [Small helpers](small-helpers.md#on-the-clock-pollclockboundary-) | as `Poll(interval, work)` |
| `WhileVisible(...)` | subscribes when the page appears | unsubscribes when the page disappears |
| `Load(load, isEmpty, placeholder)` | loads when the page appears with nothing to show | cancelled when the page disappears; see [Loading states](loading-states.md) |

Register them once, from the constructor or `OnAppearingAsync`; a registration lives as long as the view model, so a singleton tab page polls every time it is shown. Spine's own service events (`ILiveActivityService.ActivitiesChanged`, `IPushNotificationService.RegistrationChanged`, `IWidgetService.PushTokenChanged`) are raised on the UI thread.

## Interactive back-swipe gesture

On mobile, the user can swipe from the left edge to go back, matching the native iOS behavior. This is built into the region and requires no extra configuration.

The gesture only claims a drag that starts at the leading edge, runs rightward and more sideways than up or down, and only while there is a page to go back to. Anything else — a vertical drag in a list, a drag inside a canvas that handles its own touches, a drag on the root page — is left to the content. On iOS and Mac Catalyst that is enforced on the native pan recognizer before it begins, since a `UIPanGestureRecognizer` that has begun cancels the touches of the views under it.

On Android the page's own views see a touch first: a `ScrollView` or `CollectionView` takes it as it goes down, so a gesture recognizer on the region never saw a swipe there. The region's front layer therefore watches every touch on its way to the page (`OnInterceptTouchEvent`), and once a drag from the leading quarter has run rightward past the touch slop, more sideways than up or down, it takes the rest of the drag; the page gets a cancel, as a list does when a pager takes a sideways drag. With gesture navigation the first few millimetres at the screen's edge belong to the system's own back gesture, which also goes back (without following the finger).

## Overriding global defaults per page

Properties not set on the attribute fall back to `SpineOptions.RegionDefaults`. Set them on the attribute to override for a specific page:

```csharp
[NavigableRegion(
    Title = "Detail",
    IsHeaderBarVisible = true,
    TitleAlignment = TitleAlignment.Left)]
public partial class DetailPage { public DetailPage() => InitializeComponent(); }
```

## Reference

### Attribute properties

| Property | Type | Default | Description |
|---|---|---|---|
| `Title` | `string` | `""` | Text shown in the header bar or title bar |
| `Lifetime` | `ServiceLifetime` | `Transient` | `Transient` creates a fresh instance each navigation; `Singleton` retains state |
| `IsHeaderBarVisible` | `bool` | platform default | Show/hide the Spine in-page header bar |
| `IsBackButtonVisible` | `bool` | `true` | Show/hide the back arrow in the header bar |
| `IsTitleBarVisible` | `bool` | platform default | Show/hide the native window title bar (desktop only) |
| `TitlePlacement` | `TitlePlacement` | platform default | `HeaderBar`, `TitleBar` or `None` |
| `TitleAlignment` | `TitleAlignment` | platform default | `Left` or `Center` |
| `SafeAreaEdges` | `PageEdges` | `All` | Which edges Spine pads for system bars (`PageEdges.Top`, `Bottom`, `Left`, `Right`, `All`, `None`; the type was called `SafeAreaEdges` like the property, and clashed with MAUI's type of that name). Exclude an edge to render edge-to-edge behind it — use `ViewModelBase.SafeAreaInsets` to offset content manually. A page that sets neither this nor `ScrollInset` and whose scroll view reaches its bottom edge scrolls under the bottom bar by itself; see [Scrolling under a bar](#scrolling-under-a-bar) |
| `HeaderBar` | `HeaderBarMode` | `Normal` | Where the content starts: below the bar (`Normal`) or at the top of the screen behind it (`Overlay`). See [Header bar](#header-bar) |
| `LargeTitle` | `bool` | `false` | The page opens on its own large title, which collapses into the header bar as it scrolls. See [Large title](#large-title) |
| `HeaderBarBackground` | `HeaderBarBackground` | `Auto` | What is behind the header bar when content is under it: `Auto`, `Solid`, `Transparent`, `SoftEdge`, `SoftStatusBar` or `HardEdge`. See [Backgrounds](#backgrounds) |
| `HeaderBarForeground` | `string?` | `null` (Auto) | A fixed colour (hex) for the header bar's title and action icons; `null` follows the theme |
| `HeaderBarGlass` | `HeaderBarGlass` | `Regular` (the Mac: `Transient`) | The Liquid Glass of the header bar's buttons on iOS 26: `Regular`, `Clear` for a bar that lies over a photo or a map, or `Transient` for plain icons that show glass only while pressed or under a pointer, like a toolbar's (a `Confirm` keeps its tinted glass). `Transient` is the default of region and tab pages on the Mac, where the buttons lie in the title bar row; sheets keep `Regular`. Where the buttons are not glass (Android, Windows, iOS before 26), `Clear` puts each on a dark translucent circle so it reads over the picture, and `Regular` on an `Overlay` page puts each on a tonal circle (Material 3's filled tonal icon button), except on Android, where it stays a standard icon button with no container. Either circle fades out as the bar's background fades in |
| `StatusBarStyle` | `StatusBarStyle` | `Auto` | `Auto` follows the theme; `LightContent` or `DarkContent` fix the status bar's clock and icons while the page is shown |
| `ScrollInset` | `PageEdges` | `None` | Edges on which the page's first `ScrollView` / `CollectionView` takes the safe-area inset as a native content inset, so it can scroll under an excluded bar and still reach its last row. See [Scrolling under a bar](#scrolling-under-a-bar) |
| `KeyboardAvoidance` | `bool` | `true` | The content and footer end above the on-screen keyboard while it is up. Turn it off for a page that handles the keyboard itself. See [The on-screen keyboard](#the-on-screen-keyboard) |
| `KeepLoaded` | `bool` | `false` | The page stays in the window, hidden, while the next page is shown over it, so it is drawn at once when that page goes back. For a page with GL views. See [Keeping a page loaded](#keeping-a-page-loaded) |
| `HidesTabBar` | `bool` | `false` | The tab bar goes away while this page is pushed in a tab's stack. See [Tab host](tab-host.md) |

Platform defaults:

| Platform | `IsHeaderBarVisible` | `IsTitleBarVisible` | `TitlePlacement` | `TitleAlignment` |
|---|---|---|---|---|
| iOS | `true` | `false` | `HeaderBar` | `Center` |
| Android | `true` | `false` | `HeaderBar` | `Left` |
| Mac Catalyst | `true` | `false` | `HeaderBar` | `Left` |
| Windows | `false` | `true` | `TitleBar` | `Left` |

The title's typography is the platform's too, until the app gives it a style: see [The title's style](#the-titles-style).
