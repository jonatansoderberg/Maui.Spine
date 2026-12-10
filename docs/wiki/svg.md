# SVG

`Plugin.Maui.Spine.Svg` does two things with SVG files embedded in an app, or in any assembly it is told about:

- **`SvgImageSource`** renders them as bitmaps for MAUI `Image` and `ImageButton` controls, with tinting, padding, and automatic light/dark theme switching.
- **`ISvgIconService`** turns them into icon files — a multi-size `.ico` for Windows, a template PDF for the Mac's menu bar, and PNGs at any size — for tray and window icons.

Both are powered by **SkiaSharp** + **Svg.Skia** and share one resource cache, so a short filename like `"settings.svg"` means the same thing to either.

## Platforms

| Platform | Images | Icon files |
|---|---|---|
| Android | ✅ Supported | — |
| Windows (WinUI 3) | ✅ Supported | `.ico` (multi-size): 16, 20, 24, 32, 40, 48, 64, 128, 256 |
| iOS | ✅ Supported | — |
| Mac Catalyst | ✅ Supported | PDF, 18 points (`SvgIconOptions.MacOsPdfSize`) |

Windows renders an image at 1×, the other three for the screen's scale ([Density](#density)).

## Setup

```bash
dotnet add package Plugin.Maui.Spine.Svg
```

With `UseSpine()` nothing is needed: it calls `UseSpineEmbeddedSvgImages()` with the assemblies given to `AddAssembly`, and `UseSpineSvgIcon()`. Call them yourself only to pass options or more assemblies, or in an app that does not call `UseSpine()`:

```csharp
using Plugin.Maui.Spine.Svg;

builder
    .UseMauiApp<App>()
    .UseSpineEmbeddedSvgImages();
```

This registers the `ResourceNameCache` singleton that resolves short SVG filenames to full embedded resource names. The whole file name must match, case-insensitively: `lock.svg` finds `App.Images.Lock.svg` and never `Clock.svg` or `Unlock.svg`. A name found in more than one assembly or folder resolves to the shortest resource name and is reported in the debug output.

`UseSpineSvgIcon()` registers `ISvgIconService` on top of that, optionally with render defaults:

```csharp
builder
    .UseMauiApp<App>()
    .UseSpineSvgIcon(options =>
    {
        options.PaddingPercent = -0.08f;
        options.LineWidthScale = 1.4f;
    });
```

With Spine, call `UseSpineSvgIcon(o => …)` only to change the options — before or after `UseSpine()`, every call configures the same `SvgIconOptions`. `UseSpineEmbeddedSvgImages(...)` is additive: a later call scans only assemblies not seen before.

## Adding SVG assets

Put the app's own SVG files in `Resources\Svg` (or a folder under it): the package embeds them when the app is built. A file the project embeds itself is left as the project has it, and `<SpineEmbedSvg>false</SpineEmbedSvg>` turns the default off. SVG files anywhere else need an entry of their own:

```xml
<!-- MyApp.csproj -->
<EmbeddedResource Include="Assets\Logos\*.svg" />
```

Pass the assembly to `UseSpineEmbeddedSvgImages` (or to `UseSpine`'s `AddAssembly`, which does the same).

After that an icon is available by short name (e.g. `"myicon.svg"`) — no other registration is needed, and both the image source and the icon service can find it. The name is matched against the end of the manifest resource name, so the folder it sits in does not matter.

### Figma exports: conic gradients and alpha masks

Svg.Skia draws standard SVG. Two things that Figma exports, and browsers draw, are outside it, so Spine rewrites them before parsing:

- **An angular gradient.** Figma writes it as a `foreignObject` whose content is a CSS `conic-gradient(…)`. Spine replaces it with an image of the same box, drawn with Skia's sweep gradient. It reads `from`, `at`, and colour stops in `rgb()`/`rgba()`/hex, placed in `deg`, `turn`, `rad`, `grad` or `%`, or without a position. Google's G in its Sign in with Google assets is drawn this way.
- **`mask-type: alpha`.** Svg.Skia reads every mask by luminance. In an alpha mask Spine turns the colours white and keeps their alpha, so the luminance equals the alpha.

The file itself stays as it was exported.

### The built-in icon set

`Plugin.Maui.Spine.Svg.Icons` carries 261 ready-made icons — UI glyphs, status and content symbols, rooms and appliances, media controls, weather symbols and status badges:

```bash
dotnet add package Plugin.Maui.Spine.Svg.Icons
```

**Trend arrows** — `ArrowUp`, `ArrowUpRight`, `ArrowRight`, `ArrowDownRight`, `ArrowDown` — are drawn in the same 2-unit line as the rest of the set. Beside a large number that is too thin: give the arrow its weight where it is drawn, `LineWidthScale="3"` and `RoundLineEnds="True"` on the `SvgImageSource` in the app, `W.Icon(SpineIcons.ArrowUpRight).LineWidthScale(3).RoundLineEnds()` in a widget or Live Activity (see [Line width](#line-width)).

**Delete and remove** use `Delete.svg` (`SpineIcons.Delete`), in menus, action sheets, swipe actions and header buttons alike. `Trashcan.svg` is the trash can as an object, not the action.

Referencing it is all it takes: `Plugin.Maui.Spine.Svg` loads the assembly by name at startup and its files resolve like the app's own. `SpineIcons` lists every file name as a constant (`SpineIcons.Bell` is `"Bell.svg"`); plain strings work just as well. `SpineIcons.All` holds every name, for a picker or a gallery. The package is `net10.0` and holds nothing but the SVG files and those constants; for a trimmed build its targets root the assembly so it is kept.

## XAML usage

The build declares `Plugin.Maui.Spine.Svg` in MAUI's global XAML namespace, so no `xmlns` alias is needed (see [Page pattern](page-pattern.md#global-xaml-namespaces)).

### ImageButton with style

```xml
<ImageButton
    SvgImageSource.Svg="settings.svg"
    Style="{StaticResource IconButton}"
    Command="{Binding OpenSettingsCommand}"
    SemanticProperties.Description="Settings" />
```

`IconButton` is one of three icon button styles Spine adds to the app's resources (`CompactIconButton` and `RowIconButton` are the others): SVG on, no background, the glyph in the text colour of the theme, and the header bar's touch size and glyph size. See [Buttons](buttons.md#icon-buttons). They come from the main package (`UseSpine()`); an app with only `Plugin.Maui.Spine.Svg` sets `SvgImageSource.EnableSvg="True"` and a size on the button, as under "Manual tint".

### Manual tint

```xml
<ImageButton
    SvgImageSource.EnableSvg="True"
    SvgImageSource.Svg="settings.svg"
    SvgImageSource.LightTintColor="Blue"
    SvgImageSource.DarkTintColor="LightBlue"
    WidthRequest="48"
    HeightRequest="48" />
```

### Image control

```xml
<Image
    SvgImageSource.Svg="logo.svg"
    WidthRequest="64"
    HeightRequest="64" />
```

The image is tinted black in the light theme and white in the dark one, which suits a monochrome
icon.

### Tint and the SVG's own colours

An SVG that paints with `currentColor` takes the tint only there; every other colour in it stays.
The weather symbols in `Plugin.Maui.Spine.Svg.Icons` work this way: the outline follows the theme
(or `TintColor`) and the sun stays yellow.

```xml
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 50 50">
  <circle cx="18" cy="18" r="8" stroke="currentColor" stroke-width="2" fill="#fcff00" />
  <path d="M20 38h18a7 7 0 0 0 0-14" stroke="currentColor" stroke-width="2" fill="none" />
</svg>
```

An SVG with no `currentColor` is tinted whole, as above. Without a tint (`Transparent`),
`currentColor` is black.

### Full-colour SVG

A logo, a flag or any SVG that should keep its own colours needs both tints set to `Transparent`.
Any colour with an alpha of 0 counts as no tint:

```xml
<Image
    SvgImageSource.Svg="club-logo.svg"
    SvgImageSource.LightTintColor="Transparent"
    SvgImageSource.DarkTintColor="Transparent"
    SvgImageSource.Padding="0"
    WidthRequest="64"
    HeightRequest="64" />
```

### Dark tones for the SVG's own colours

An SVG's own colours are usually chosen for a light background. In the dark theme,
`AdjustColorsForDark` gives them dark tones; the tint is never changed.

- **Your own pairs first.** `DarkColors` maps a light colour to the exact dark tone you want, the way
  `SpineAccent` pairs a light and a dark accent. Colours match on red, green and blue; the SVG's alpha
  is kept.
- **The automatic rule for the rest.** Dark neutrals flip to light, so black ink becomes white.
  Dark colours lift to a mid lightness with their hue kept, so navy becomes a clear blue rather than a
  pastel. Every colour also loses `DarkColorMuting` of its chroma (default `0.15`), so a vivid red turns
  more matte.

Set the app-wide default and the pairs in `MauiProgram`, after `UseSpine()`:

```csharp
builder.UseSpineEmbeddedSvgImages(options =>
{
    options.AdjustColorsForDark = true;
    options.DarkColors[Color.FromArgb("#D32F2F")] = Color.FromArgb("#C0605C");
    options.DarkColorMuting = 0.15;
});
```

Then turn it on or off per image, which overrides the app-wide default:

```xml
<Image SvgImageSource.Svg="crest.svg" SvgImageSource.AdjustColorsForDark="True" />
```

Only colours the SVG sets itself change (`fill`, `stroke`, `color`, gradient `stop-color`, from
attributes or styles), plus the default black of an unfilled shape. An SVG with no `currentColor` is
tinted whole, so it has no own colours to adjust. Tray and window icons take the same option through
`SvgIconOptions.AdjustColorsForDark`.

### Line width

The strokes scale with the image, so an icon drawn with 2-unit lines in a 50-unit view box has
hairlines at 16 points and heavy lines at 96. `LineWidthScale` multiplies every stroke width: above
`1` for a small icon, below for a large one.

```xml
<Image SvgImageSource.Svg="Settings.svg" WidthRequest="20" HeightRequest="20" SvgImageSource.LineWidthScale="1.5" />
<Image SvgImageSource.Svg="Settings.svg" WidthRequest="96" HeightRequest="96" SvgImageSource.LineWidthScale="0.6" />
```

It covers widths set in attributes and styles and the default width of 1. `SvgIconOptions.LineWidthScale`
does the same for tray and window icons.

`RoundLineEnds` ends every stroke in a half circle and rounds its corners, as SF Symbols and Material
icons do. The Spine set leaves the SVG default, square ends and sharp corners, which look cut off once
the lines are made heavier; the header bar turns it on together with its `LineWidthScale`.

```xml
<Image SvgImageSource.Svg="chevronleft.svg" SvgImageSource.LineWidthScale="1.5" SvgImageSource.RoundLineEnds="True" />
```

## Programmatic rendering (C#)

Use `SvgBitmapLoader` directly when you need an `ImageSource` outside of XAML:

```csharp
var registry = IPlatformApplication.Current.Services.GetRequiredService<ResourceNameCache>();
var resourceName = registry.Resolve("settings.svg") ?? "settings.svg";

// Render at explicit size (points) with optional tint and padding
ImageSource? source = SvgBitmapLoader.LoadFromEmbedded(
    resourceName, width: 48, height: 48, tint: Colors.Black);

// With padding
ImageSource? padded = SvgBitmapLoader.LoadFromEmbedded(
    resourceName, 48, 48, Colors.Black, new Thickness(4));
```

## Theme awareness

The `SvgImageSourceBehavior` automatically re-renders when the app theme changes between light and dark. Set both `LightTintColor` and `DarkTintColor` for seamless theme transitions.

## Icon files

`ISvgIconService` creates an `SvgIcon` from an SVG, and the `SvgIcon` renders the files that the platforms' window, tray and menu APIs take. A render is kept in memory, and a file is written once.

```csharp
var icons = services.GetRequiredService<ISvgIconService>();
SvgIcon icon = icons.FromEmbeddedSvg("settings.svg");

string icoPath = icon.GetWindowsIconFilePath(SvgTheme.Dark); // multi-size .ico (SvgIconOptions.IcoSizes)
string pngPath = icon.GetPngFilePath(32);                    // one PNG, 32 × 32 pixels
byte[] pdf = icon.GetMacOsPdf();                             // PDF for the Mac's menu bar (SvgIconOptions.MacOsPdfSize points)
```

`FromEmbeddedSvg` finds the file by its short name, as `SvgImageSource.Svg` does, and throws `FileNotFoundException` when there is none. `FromSvg` takes the SVG itself, as a string or a stream.

| Method | Returns |
|---|---|
| `GetWindowsIcon(theme)` / `GetWindowsIconFilePath(theme)` | An `.ico` with every size in `IcoSizes`: the bytes, or the path of the file |
| `GetPng(size, theme)` / `GetPngFilePath(size, theme)` | A square PNG of `size` pixels |
| `GetMacOsPdf(theme)` / `GetMacOsPdfFilePath(theme)` | A PDF of `MacOsPdfSize` points, drawn without a tint: the Mac shows it as a template image |

`theme` is `SvgTheme.Light` unless given. It picks `LightTintColor` or `DarkTintColor` for the `.ico` and the PNG. A returned path is absolute and safe to pass directly to platform window or tray APIs.

### Disk cache

The `…FilePath` methods write to `SvgIconOptions.CacheDirectory`, which by default is:

```
%LOCALAPPDATA%/SvgIconCache/
```

(or the platform's equivalent of the local application data folder.)

The file name follows `FileNameTemplate`: the icon's name (the SVG's file name without extension, or `icon` for `FromSvg`, unless a name is passed) and the first 16 characters of a SHA-256 hash of the SVG file's bytes. The dark render adds `_dark` and a PNG adds its size, as in `settings_<hash>_dark_32px.png`. If the file already exists at that path, it is returned without being written again.

## Do not

- Do **not** use a returned icon path as a MAUI `ImageSource` — it is a raw file path for platform-native icon APIs.
- Do **not** use `ISvgIconService` for inline MAUI view images — use the `SvgImageSource` attached properties instead.

## Background

### Density

Sizes are points (dp on Android). `SvgBitmapLoader` renders the bitmap for the screen it will be shown on and returns a `SvgBitmapImageSource` that carries the scale: a 44-point icon on a 3× iPhone is a 132-pixel PNG decoded back to 44 points, so every pixel is its own. `UseSpineEmbeddedSvgImages()` registers the image source service that does the decoding on iOS, Mac Catalyst and Android. Windows renders at 1×, because a WinUI `BitmapImage` decoded from a stream shows its own pixels.

## Reference

### Attached properties reference

| Property | Type | Default | Description |
|---|---|---|---|
| `SvgImageSource.Svg` | `string` | `null` | Short SVG filename (e.g. `"fish.svg"`) |
| `SvgImageSource.EnableSvg` | `bool` | `false` | Not needed: setting `Svg` turns rendering on. Kept for styles that set it |
| `SvgImageSource.LightTintColor` | `Color` | `Black` | Tint applied in light theme; `Transparent` keeps the SVG's own colours |
| `SvgImageSource.DarkTintColor` | `Color` | `White` | Tint applied in dark theme; `Transparent` keeps the SVG's own colours |
| `SvgImageSource.TintColor` | `Color` | `null` | One tint for both themes; overrides `LightTintColor` and `DarkTintColor` |
| `SvgImageSource.Padding` | `Thickness` | `5` | Padding inside the rendered bitmap |
| `SvgImageSource.AdjustColorsForDark` | `bool?` | `null` | Dark tones for the SVG's own colours in the dark theme; `null` follows `SvgImageOptions.AdjustColorsForDark` |
| `SvgImageSource.LineWidthScale` | `double` | `1` | Multiplies every stroke width |
| `SvgImageSource.RoundLineEnds` | `bool` | `false` | Round ends and corners on every stroke |

Setting `Svg` or any other of these properties renders the image again.

### `SvgIconOptions` reference

Set them in `UseSpineSvgIcon(options => …)`.

| Property | Type | Default | Description |
|---|---|---|---|
| `IcoSizes` | `int[]` | `[16, 20, 24, 32, 40, 48, 64, 128, 256]` | Pixel sizes in the `.ico` file |
| `CacheDirectory` | `string` | `SvgIconCache` in the local application data folder | Where the icon files are written |
| `FileNameTemplate` | `string` | `"{name}_{hash}"` | File name without extension: `{name}` is the icon's name, `{hash}` a hash of the SVG |
| `PaddingPercent` | `float` | `0` | Padding on each side, as a fraction of the icon's size |
| `LineWidthScale` | `float` | `1` | Multiplies every stroke width |
| `LightTintColor` | `Color` | `Colors.Black` | Tint for `SvgTheme.Light`; `Transparent` keeps the SVG's own colours |
| `DarkTintColor` | `Color` | `Colors.White` | Tint for `SvgTheme.Dark`; `Transparent` keeps the SVG's own colours |
| `AdjustColorsForDark` | `bool` | `false` | Dark tones for the SVG's own colours in the `SvgTheme.Dark` render |
| `PngQuality` | `int` | `100` | PNG encoding quality (0–100) |
| `MacOsPdfSize` | `int` | `18` | Page size of the Mac's PDF, in points |

### Key classes

| Class | Role |
|---|---|
| `SvgImageSource` | Static class with attached bindable properties for XAML |
| `SvgImageSourceBehavior` | `Behavior<View>` — hooks into `Image`/`ImageButton`, renders SVG at view size |
| `SvgBitmapLoader` | Static renderer; SVG → PNG via SkiaSharp with in-memory cache |
| `SvgImageOptions` | App-wide options: `AdjustColorsForDark`, `DarkColors`, `DarkColorMuting` |
| `ResourceNameCache` | Singleton; scans embedded resources and resolves short filenames |
| `ISvgIconService` | Creates an `SvgIcon` from an SVG: embedded, a string or a stream |
| `SvgIcon` | Renders `.ico`, PNG and PDF, in memory or as a file in the cache folder |
| `SvgIconOptions` | Options for icon files: sizes, cache folder, file names, padding, tints, quality |
