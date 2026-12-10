# macOS Platform Options

Spine's Mac Catalyst settings live under `SpineOptions.MacOS`. The second half of this page lists what tends to go wrong in a Mac app and how to avoid it.

## Platforms

Mac Catalyst only, for the settings under `SpineOptions.MacOS`. They take effect on Mac Catalyst and are ignored elsewhere. What an app for Windows and the Mac sets once for both is under [Both desktops at once](#both-desktops-at-once-optionsdesktop), and Windows' own settings are on [Windows options](windows-options.md).

## Configuration

```csharp
builder.UseSpine(options =>
{
    options.AddAssembly(typeof(MauiProgram).Assembly);
    options.AppTitle = "My App";

    options.MacOS.Backdrop = WindowBackdrop.Acrylic;   // translucent window
    options.MacOS.ShowTrayIcon = true;                 // menu-bar icon
    options.MacOS.TrayIconSvg = "app_tray.svg";
    options.MacOS.CloseToBackground = true;            // closing hides the window; quit from the menu
    options.MacOS.InitialWidth = 900;                  // the window's size at the first start
    options.MacOS.InitialHeight = 700;
    options.MacOS.MinWidth = 400;                      // the smallest the window can be made
    options.MacOS.MinHeight = 400;
});
```

The tray icon, its tooltip, close-to-background and the window's sizes can be set once for Windows and the Mac instead: see [Both desktops at once](#both-desktops-at-once-optionsdesktop).

| Property | Type | Default | Description |
|---|---|---|---|
| `Backdrop` | `WindowBackdrop?` | `null` | The window's material: `None` (opaque), `Acrylic` (the desktop blurred behind the window, clearly translucent, like System Settings' sidebar) or `Mica` (AppKit's subtler under-window material). `null` takes `options.Desktop.Backdrop`, and without that `None`. See [A translucent window](#a-translucent-window) |
| `UnifiedTitleBar` | `bool` | `true` | Puts a region page's header bar in the title bar row, after the window buttons. `false` gives the window its title bar with the header bar under it. See [One row: the header bar in the title bar](#one-row-the-header-bar-in-the-title-bar) |
| `FitWindowToContent` | `bool` | `false` | Once at launch, when the first page's content does not fit, the window takes the size the page suggests for its width. See [Window sizes from the content](#window-sizes-from-the-content) |
| (page) `SuggestWindowSizes` | `ViewModelBase` override | none | Window sizes offered when the header bar is right-clicked. See [Window sizes from the content](#window-sizes-from-the-content) |
| `ShowTrayIcon` | `bool` | `false` | Shows an icon in the menu bar, with the app's [shortcuts](shortcuts.md) as its menu. Not set, it is `options.Desktop.ShowTrayIcon` |
| `TrayIconSvg` | `string?` | `null` | Embedded SVG for the menu-bar icon, drawn as a template image. Not set, it is `options.Desktop.TrayIconSvg` |
| `TrayIconPath` | `string` | `""` | A file path for the icon instead of an SVG |
| `TrayIconTooltip` | `string` | `""` | Tooltip on the menu-bar icon. Empty, it is `options.Desktop.TrayIconTooltip`, and without that the app's name |
| `InitialWidth`, `InitialHeight` | `int?` | `null` | The window's size at the first start, in the app's points. `null` takes `options.Desktop.InitialWidth` / `InitialHeight`, and without those the size macOS gives a new window. See [The window's first and smallest size](#the-windows-first-and-smallest-size) |
| `MinWidth`, `MinHeight` | `int?` | `null` | The smallest the window can be made. `null` takes `options.Desktop.MinWidth` / `MinHeight`, and without those (or with 0) macOS' own minimum |
| `InDockWhileOpen` | `bool` | `false` | A menu-bar app (`LSUIElement`) is in the Dock and Cmd+Tab while its window is open, and back in the menu bar only when `CloseToBackground` hides the window |
| `CloseToBackground` | `bool` | `false` | The close button hides the window instead of quitting; pair it with `ShowTrayIcon`. Not set, it is `options.Desktop.CloseToBackground` |

An app that lives in the menu bar also sets `LSUIElement` to `true` in `Platforms/MacCatalyst/Info.plist`, so it has no Dock icon. macOS lists only apps with a Dock icon in Cmd+Tab, so such an app can't be reached with Cmd+Tab either. `options.MacOS.InDockWhileOpen = true` switches the app's activation policy with its window: regular (Dock and Cmd+Tab) while the window is open, accessory (menu bar only) once the close button hides it, and regular again when the menu bar icon brings it back. The Dock shows the app's icon meanwhile, so give it one.

## Both desktops at once: `options.Desktop`

An app for Windows and the Mac sets what the two share once, under `options.Desktop`:

```csharp
builder.UseSpine(options =>
{
    options.Desktop.ShowTrayIcon = true;          // the Windows tray and the Mac's menu bar
    options.Desktop.TrayIconSvg = "app_tray.svg";
    options.Desktop.TrayIconTooltip = "My App";
    options.Desktop.CloseToBackground = true;     // closing hides the window on both
    options.Desktop.InitialWidth = 900;           // the size at the first start
    options.Desktop.InitialHeight = 700;
    options.Desktop.MinWidth = 400;               // the smallest the window can be made
    options.Desktop.MinHeight = 400;
});
```

| `options.Desktop` | Type | Not set (`null`) |
|---|---|---|
| `Backdrop` | `WindowBackdrop?` | Windows `Mica`, Mac `None` |
| `FitWindowToContent` | `bool?` | false |
| `ShowTrayIcon` | `bool?` | false |
| `TrayIconSvg` | `string?` | no SVG; the platform's `TrayIconPath` if it has one |
| `TrayIconTooltip` | `string?` | the app's name |
| `CloseToBackground` | `bool?` | false |
| `InitialWidth`, `InitialHeight` | `int?` | Windows 500 by 800; the Mac keeps the size macOS gives a new window |
| `MinWidth`, `MinHeight` | `int?` | the platform's own minimum |

**The platform's own option wins when it is set.** `options.Windows.CloseToBackground = false` under a desktop that says true leaves Windows closing as usual, and `options.MacOS.InitialWidth` / `InitialHeight` give the Mac another first size than Windows. A platform option the app never assigned takes the desktop's value; an empty tooltip or SVG name counts as not set. Options only one desktop has stay where they were (`Windows.StartInBackground`, `Windows.PersistWindowPosition`, `MacOS.InDockWhileOpen`, `TrayIconPath`).

Sizes are in the points the app lays out in, on both.

### The window's first and smallest size

macOS remembers a window by itself: an app that is quit and started again opens its window with the size and place it was closed with (measured with the Showcase: resized, quit from the menu, started again, same frame; a process that is killed does not save the frame). So an initial size on the Mac can only mean the first start:

- **`InitialWidth` / `InitialHeight` are applied once**: the first time the app starts with them, and the first time after their values change (Spine keeps the applied size in the app's preferences). At every other start the window is where the user left it. Windows restores its window too (`Windows.PersistWindowPosition`, on by default).
- Both must be set; one alone does nothing. The window keeps its top left corner and is kept inside its screen.
- UIKit places the scene's window once more right after it first comes on screen and a size given before that is lost, so Spine gives it 0.3 seconds later: on that one start the window is seen at macOS' size for a moment.
- **`MinWidth` / `MinHeight`** go to MAUI's `Window.MinimumWidth` / `MinimumHeight` (UIKit's size restrictions) and to the AppKit window. Spine sets the AppKit minimum itself because UIKit passed on a smaller one in an app scaled to match iPad: 400 points asked for became 238 AppKit points, which is 309 of the app's, where 308 AppKit points is right. Spine puts its value back whenever the window is adopted again.
- Sizes are in the app's points. In an app scaled to match iPad those are 77 % of AppKit's ([AppKit and UIKit measure in different points](#appkit-and-uikit-measure-in-different-points)), so a 900 by 700 window measures 693 by 539 in a window list or a screen picture at 1x.

A page can still suggest sizes from its content: [Window sizes from the content](#window-sizes-from-the-content).

## A translucent window

`options.MacOS.Backdrop = WindowBackdrop.Acrylic` is the Mac counterpart of [`Windows.Backdrop`](windows-options.md). An app for both desktops sets it once with `options.Desktop.Backdrop`, which both use unless their own option is set. Spine:

- puts an `NSVisualEffectView` behind UIKit's content and makes the window non-opaque. It stays translucent when the window has no focus, since a dashboard is often read without clicking into it;
- clears the host page's background, as on Windows. Pages are views inside the host page, so they show the material wherever they have no background of their own. Cards, sections and rows keep theirs;
- tints UIKit's root view with the grouped background at 45 %. Liquid Glass reads only the UIKit content behind it, not AppKit's blur, so header buttons over a clear window turned dark;
- keeps the window's `NSAppearance` on the app's theme, because the material is drawn by AppKit and does not follow `UserAppTheme` on its own;
- lifts a page with no opaque background during navigation the way a sheet's page is lifted. The page stays see-through and the page under it is cut off at its edge, so no colour band crosses the material.

With **Reduce Transparency** turned on, the window stays opaque. Pages then sit on the host page's background, so give that background a real colour (see the first pitfall below).

A page that should stay solid, such as a sheet with a form, sets its own `BackgroundColor`.

## One row: the header bar in the title bar

A Mac window has one row at its top: Spine's header bar lies in the title bar row, the way a unified toolbar does on the Mac and the way the title bar holds the page's actions on Windows. `options.MacOS.UnifiedTitleBar = false` gives the window its title bar with the header bar below it, two rows.

![The header bar in the title bar row](images/unified-titlebar-mac.png)

- Spine gives the window an empty `NSToolbar` in the `UnifiedCompact` style, so the title bar row is a toolbar's height with the close, minimise and zoom buttons centred in it.
- A region page's header bar is laid over that row. Its leading action (a back button or a `Primary` action) and the title start after the zoom button; the trailing actions keep their place at the right.
- The bar's buttons are a toolbar's: compact glass circles, 34 points with a 20-point glyph (28 and 18 with the Mac idiom; `HeaderBarConstants.CompactButtonHeight`, `CompactGlyphSize`). They and the title are centred on the window buttons. The page's content starts below the row.
- The window's own title is hidden in the bar.
- A floating page's content starts where the row ends, so the space above the title equals the space below it. It stays for Mission Control and the Window menu.
- Sheets, and pages without a header bar, are unchanged.
- The buttons are plain icons at rest and show their glass circle while the pointer is over one or it is pressed: `HeaderBarGlass.Transient`, the default of region and tab pages on the Mac. A prominent action (a `Confirm`) keeps its tinted glass. `options.RegionDefaults.HeaderBarGlass = HeaderBarGlass.Regular` gives every button its circle at rest, as a sheet's buttons have.
- A pressed glass button grows by 12 % of its own size. UIKit's glass swells by a fixed number of points, made for a finger on a 44-point button, which took a 25-point toolbar button to 40 points and past the window's edge. So on the Mac a `Glass.Style` button is a plain button with a still glass view of Spine's behind it, and `Material.Interactive` glass keeps still too.

The title starts at the leading edge, as a Mac toolbar's does: `TitleAlignment.Left` is the default on the Mac. A page that asks for a centred title gets it centred in the window.

A page without a header bar that leaves `Top` out of its `SafeAreaEdges` (`None`, or `Left | Right` to keep a phone's sides clear in landscape) draws its own top. On the Mac it reaches up behind the title bar, with or without this option, and the window's title is hidden over it.

## Window sizes from the content

Right-clicking the header bar opens a menu of window sizes the page suggests, as snap layouts offer on Windows: one column of cards, two, three. The page decides, from its content:

```csharp
public override IReadOnlyList<WindowSize> SuggestWindowSizes(Size screen) =>
[
    new("One column", new Size(468, ContentHeight(468)), "rectangle"),
    new("Two columns", new Size(904, ContentHeight(904)), "rectangle.split.2x1"),
];
```

- It is asked each time the menu opens, so the sizes follow the content. `screen` is the room the screen leaves, in the app's points. Leave out the sizes that do not fit.
- A size is the whole window, title bar row included, in the app's points (UIKit's, which an app scaled to match iPad has larger than AppKit's).
- Choosing one resizes the window with AppKit's animation, keeping its top left corner and staying on the screen. The size the window has is checked.
- A right-click on a button stays the button's. With no sizes, right-clicking does nothing.
- `IsCommand = true` makes an item a command rather than a size to pick, such as "Fit to content" (the size for the window's current number of columns): it comes after the sizes behind a separator, is never checked, and the window's own fitting leaves it out.
- Leave a few points of slack over a layout's breakpoint: a window exactly at the width three columns need can lay out two.
- `WindowHeightFor(width)` on the page view model measures the height for you: the page's `ScrollView` content at that width, with the header bar's (and the title bar row's) inset, in UIKit's points. It returns null before the page is laid out. Measuring by hand goes wrong easily: MAUI's `Window.Height` is in AppKit's points on a scaled Mac, and a scroll view's frame under the unified title bar reads lower than it is drawn.

### Fitting the window

- `options.MacOS.FitWindowToContent = true` (or `options.Desktop.FitWindowToContent = true` for Windows as well): once, at launch, when the first page's content does not fit, the window takes the suggestion for its width (the widest no wider than the window, or the narrowest). After that the size is the user's.
- `FitWindowToContent()` on the page view model does it now, smaller or larger: after the content changed, for example when the user hid an item.

Windows offers the same sizes in the window's system menu ([Windows options](windows-options.md#window-sizes-from-the-content)); the choice of size for a width is shared.

## Pitfalls in a Mac app

Each of these showed up while building a menu-bar app on Spine. Spine handles the window-level ones now; the rest are app choices.

### The template's white page style shows as a white title bar

**Symptom:** the title bar area is white when the window has no focus, and it looks right once the window is clicked.

**Cause:** Spine extends the content under a transparent title bar. Without focus, AppKit draws no title bar material of its own, so the host page's background shows through. The MAUI template's implicit `Page` and `ContentPage` style paints it white.

An app without the MAUI template's `Styles.xaml` has no such style and no white title bar: the `spine-app` template has none ([Theming](theming.md#plain-maui-controls)).

**Fix:** take the implicit page style out, or give it the grouped background the pages use, not white:

```xml
<Style TargetType="Page" ApplyToDerivedTypes="True">
    <Setter Property="BackgroundColor" Value="{AppThemeBinding Light=#F2F2F7, Dark=Black}" />
</Style>
```

With `Backdrop` set, Spine clears it.

### The window shows its title twice

**Symptom:** the window's own title sits in the title bar above the header bar, which shows the same title.

**Fix:** hide the title bar's text and keep the title for Mission Control and the Window menu. UIKit's `UITitlebar` does not reach the AppKit window Spine adopts, so set `titleVisibility` on the `NSWindow`. UIKit resets title bar state after focus and resize changes, so apply it on `NSWindowDidUpdateNotification`, and write only when the value differs.

### A window that opens without focus has the opaque system title bar

**Symptom:** a login item or a window opened with `open -g` has the system title bar until it is clicked.

**Fix:** none needed. Spine applies the full-size content view on `NSWindowDidChangeOcclusionStateNotification` as well as on key (#644). If you add your own NSWindow setup, do the same.

### Glass header buttons are dark over a translucent window

**Symptom:** with a home-made AppKit backdrop, the header bar's glass circles turn dark grey in light mode.

**Fix:** use `options.MacOS.Backdrop`, which tints UIKit's root view for the glass to read. Don't turn glass off (`options.Apple.GlassHeaderActions = false`): the buttons would lose the glass they show under the pointer and while pressed.

### Text fields in grouped rows get a double frame

**Symptom:** an `Entry` in a `SpineRow` has a square UIKit border with a rounded focus ring outside it.

**Fix:** per Apple's guidelines, a field in a grouped row has no frame of its own; the row is the frame. Use [`SpineEntryRow`](rows.md#spineentryrow), which has none. For an `Entry` of your own, remove the border and the focus effect:

```csharp
EntryHandler.Mapper.AppendToMapping("GroupedRowField", (handler, _) =>
{
    handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
    handler.PlatformView.BackgroundColor = UIKit.UIColor.Clear;
    handler.PlatformView.FocusEffect = null;
});
```

### A page scrolls although everything fits

**Symptom:** the mouse wheel scrolls a page by about the header bar's height, sometimes without a scroll bar.

**Cause:** `UIScrollView` stretches its content to its own height, and the header bar's inset comes on top, so there is always one inset's worth to scroll.

**Fix:** none needed for a `ScrollView` under Spine's header bar: on the Mac it scrolls only when its content is taller than the room under the bar, and shows its scroll bar only then. A `CollectionView` scrolls as UIKit does.

### Pages stop at the tab bar's top edge

**Symptom:** in a tabbed app the pages end in a straight line where the floating tab bar starts, with the window's background under it, also on a page that excludes `PageEdges.Bottom` to scroll on behind the bar.

**Cause:** MAUI offsets the page by the tab page's safe area, which on Mac Catalyst includes the tab bar, and Spine counteracted that offset only on iOS.

**Fix:** none needed from 2026-12-07: the tab page's bottom safe area is measured on the Mac too, the region counteracts it as on iOS, and a page gets it back as padding only when it keeps clear of the bottom.

### The page title from `[NavigableRegion(Title = …)]` overwrites a localized one

**Symptom:** a page sets `Title` from the string store, but the header shows the attribute's text after navigation.

**Cause:** Spine applies the attribute's metadata to the view model when it navigates to the page, after `OnAppearingAsync`.

**Fix:** none needed from 2026-12-09 (#918): write the key in the attribute, `[NavigableRegion(Title = "Settings.Title")]`, and Spine looks it up, also when the language changes; or leave `Title` out of the attribute and the view model's own title stays. See [Strings](strings.md#titles-in-attributes). A handler that sets the title again whenever it changes can go.

The same holds for a sheet: a `[NavigableSheet]` without a `Title` keeps the title its view model sets, also one built from a string with an argument ("About <app>"), which an attribute's key cannot express. `AboutSheet` of [the settings package](settings-package.md) is such a sheet; its title was seen to stay, in English and in Swedish after a language change (2026-12-10).

### A sheet page never raises `Loaded`

**Fix:** start work that needs the page's views from a view's `HandlerChanged`, for example a `WebView`'s, and stop it when the handler is null.

### Turning a header button's icon yourself

**Fix:** use [`PageAction.IsBusy`](page-actions.md#a-busy-action) with `SpinsWhenBusy = true`. Header buttons morph on macOS 26, and the glyph is then an `Image` over the glass rather than the button's image. The face is also reused for the next page's action, so a rotation started from outside keeps turning on Back.

### JavaScript in a `WebView` returns `null`

**Cause:** MAUI's `EvaluateJavaScriptAsync` on Apple wraps the script in `eval()`, which a page's Content-Security-Policy can forbid.

**Fix:** call `WKWebView.EvaluateJavaScriptAsync` on the handler's platform view.

### Strings: one document per culture, and "same as the system"

- `strings.xml` (neutral) and `strings.<culture>.xml` are one document per culture for the whole assembly. Spine embeds the ones in `Resources/Strings/`; a document embedded by hand needs `WithCulture="false"`, or `strings.sv.xml` ends up in a satellite assembly. See [Strings](strings.md).
- A chosen culture is stored as `Spine.Culture` and applied at the next launch. For a "same as the system" choice, set `ISpineStrings.Language` to `null`; [`LanguageRow`](settings-package.md#languagerow) is a settings row that does it.
- Text that providers or services build at runtime, such as quota names or "N requests this month", does not re-resolve. Rebuild it when `ISpineStrings.Changed` fires.

### AppKit and UIKit measure in different points

**Symptom:** something placed from an AppKit measurement (a window button's frame, the title bar's height) lands too high or too far left.

**Cause:** a Catalyst app that is scaled to match iPad lays UIKit out in larger points than AppKit: a window 798 points wide in AppKit is 1037 wide in UIKit (77 %).

**Fix:** convert with the ratio of `UIWindow.Bounds` to the `NSWindow` frame. UIKit's own safe area is already in UIKit points.

### Blurry on a screen without Retina: the Mac idiom

**Symptom:** on an external 1x display everything the app draws is soft, text and pictures alike, while the window buttons are sharp.

**Cause:** with the MAUI template's `UIDeviceFamily` 2 the app is scaled to match iPad: UIKit draws at the screen's scale and the window is then shrunk to 77 %. On a Retina screen there are pixels to spare; on a 1x screen there are not.

**Fix:** `UIDeviceFamily` 6 in `Platforms/MacCatalyst/Info.plist` (Xcode's "Optimize for Mac"), which draws 1:1, and controls take the Mac look. Spine then uses the Mac's own sizes (`PlatformValue.IsMacIdiom`): rows and sections as in System Settings (13- and 11-point text, 38-point rows, 22-point badges), a 32-point header bar row with 18-point glyphs, 13-point search fields, 14-point markdown and a 26-point large title. An app's own pages written in iOS sizes look 30 % too large there: give them Mac sizes too, for example `FontSize="{OnPlatform Default=17, MacCatalyst=13}"` in an app that always uses the Mac idiom. Spine handles both: the title bar's toolbar buttons are 28 points with the Mac idiom (34 UIKit points scaled to match iPad), and MAUI's `DeviceIdiom.Desktop`, which the Mac idiom reports, does not turn the region and tab defaults into the Windows ones (title in the system title bar, no header bar) on Mac Catalyst.

### Testing on the Mac

- Screenshots of a window in the background don't show CoreAnimation animations or the desktop behind a translucent window. Check those with the window in front, or by eye.
- `open -g` launches without focus, which is what a login item does.
