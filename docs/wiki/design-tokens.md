# Design tokens

The colours, text sizes and measures that Spine's own controls use, by name. An app that uses the names instead of its own literals looks like the platform on each device, follows the theme, and lines up with Spine's rows, sections and grids.

They live in `Plugin.Maui.Spine.Core`, which the main package brings. In XAML they are application resources; in C# they are three static classes in the namespace `Plugin.Maui.Spine.Core`.

```xml
<Border BackgroundColor="{DynamicResource RaisedSurface}">
    <VerticalStackLayout Spacing="4">
        <Label Text="Battery" Style="{StaticResource HeadlineLabel}" />
        <Label Text="Charged an hour ago"
               Style="{StaticResource FootnoteLabel}"
               TextColor="{DynamicResource SecondaryText}" />
    </VerticalStackLayout>
</Border>
```

## Platforms

iOS, Android, Mac Catalyst and Windows, each with values of its own: the tables under [Colours](#colours), [Text styles](#text-styles) and [Measures](#measures) have a column per platform.

## Colours

| Key | In C# | Is | iOS and the Mac (light, dark) | Android | Windows |
|---|---|---|---|---|---|
| `SecondaryText` | `SpineColors.SecondaryText(theme)` | Text that explains the main text: a row's detail and value, a caption, an axis label | `#8A8A8E`, `#98989F` | the same | `#616161`, `#CFCFCF` |
| `Separator` | `SpineColors.Separator(theme)` | A hairline between rows or blocks | `#C6C6C8` (`#E8E8E8` on iPhone and iPad with iOS 26), `#38383A` | the same | the same |
| `Destructive` | `SpineColors.Destructive(theme)` | What deletes or cannot be undone, and an error | `#FF3B30`, `#FF453A` | `#B3261E`, `#F2B8B5` | as iOS |
| `GroupedBackground` | `SpineColors.GroupedBackground(theme)` | The page behind sections or cards | `#F2F2F7`, `#000000` | transparent: the page's own | transparent |
| `RaisedSurface` | `SpineColors.RaisedSurface(theme)` | A card, a section, a panel on the page | `#FFFFFF`, `#1C1C1E` | `#F4F4F4`, `#1F1F1F` | `#B3FFFFFF`, `#0DFFFFFF` |
| `PrimaryText` | `SpineColors.PrimaryText(theme)` | The main text | black, white | the same | the same |
| `ControlFill` | `SpineColors.ControlFill(theme)` | The neutral fill of a control that is not the main one: a secondary button, a chip, a field | `#767680` at 12 %, at 24 % | the same | the same |
| `AccentSubtle` | `SpineColors.AccentSubtle(theme)` | The accent as a background under text in the accent: a tonal button, a selected chip | the accent at 15 %, at 24 % | the same | the same |

The accent has its own keys, `Accent` and `OnAccent` ([Theming](theming.md#the-accent)). In C# `SpineColors.Accent(theme)` is the app's accent, or the system blue when the app declares none.

Use `{DynamicResource}`: the theme service writes the colours of the theme in effect and writes them again when the theme changes. A `{StaticResource}` keeps the colour it read when the page was built.

A control that paints itself reads them inside its `SpineTheme.Track` callback:

```csharp
SpineTheme.Track(this, Invalidate);
…
canvas.FontColor = SpineColors.SecondaryText(Application.Current!.RequestedTheme);
```

## Text styles

Six steps, named by what the text is. Each is a `Label` style that sets the size and the weight and nothing else, so the font family and the ink stay those of the app's own `Label` style.

| Key | `SpineTextStyle` | iOS | Mac | Android | Windows |
|---|---|---|---|---|---|
| `TitleLabel` | `Title` | 22 bold | 17 bold | 22 | 20 bold |
| `HeadlineLabel` | `Headline` | 17 bold | 13 bold | 16 bold | 14 bold |
| `BodyLabel` | `Body` | 17 | 13 | 16 | 14 |
| `SubheadlineLabel` | `Subheadline` | 15 | 12 | 14 | 13 |
| `FootnoteLabel` | `Footnote` | 13 | 11 | 14 | 12 |
| `CaptionLabel` | `Caption` | 12 | 10 | 12 | 12 |

`Body` is the size of a row's title and of markdown and chat text; `Footnote` is the size of a row's detail line. "Mac" is the Mac idiom, which draws 1:1 ([macOS options](macos-options.md)); a Mac Catalyst app in the iPad idiom has the iOS sizes.

In C#: `SpineMetrics.FontSize(SpineTextStyle.Footnote)`, `SpineMetrics.FontAttributes(SpineTextStyle.Headline)`, or the whole style from `SpineStyles.Label(SpineTextStyle.Footnote)`.

Use the styles from pages and views. They are merged into the application resources when the first window is created, so a style in `App.xaml` or `Styles.xaml` cannot be `BasedOn` one of them: those files are read before that.

The other styles Spine adds the same way are the five button roles (`PrimaryButton` … `PlainButton`) and the three icon button sizes (`IconButton`, `CompactIconButton`, `RowIconButton`), both in [Buttons](buttons.md).

## Measures

`SpineMetrics` holds the numbers Spine's style options start from.

| Member | Is | iOS | Mac | Android | Windows |
|---|---|---|---|---|---|
| `BodyFontSize` | `FontSize(SpineTextStyle.Body)` | 17 | 13 | 16 | 14 |
| `RowHeight` | The least height of a row in a list or a table | 52 (44 before iOS 26) | 38 | 56 | 56 |
| `ControlHeight` | The height of a button or a field, and the least size of anything tapped | 44 | 32 | 48 | 40 |
| `SectionCornerRadius` | The corners of a section of rows | 26 (10 before iOS 26) | 14 | 0 | 4 |
| `CardCornerRadius` | The corners of a card | as the section | as the section | 12 | 4 |
| `ControlCornerRadius` | The corners of a small block: a code block, a field, a thumbnail | 10 | 10 | 10 | 10 |
| `ButtonCornerRadius` | The corners of a button ([Buttons](buttons.md)) | 22, a capsule (12 before iOS 26) | 16, a capsule (6 before macOS 26) | 24, a capsule | 4 |
| `ButtonFontSize` | The size of a button's text | 17 | 13 | 14 | 14 |
| `Spacing` | The gap between the parts of a row and between neighbours in a line | 12 | 9 | 16 | 12 |

The page's side margin is not among them, since it depends on the window's width: `HeaderBarConstants.PageMargin` and `{PagePadding}` in the main package ([Regions](regions.md)).

In XAML a number is `{x:Static SpineMetrics.RowHeight}`.

## The app's own keys win

Spine adds a key only when the app has none by that name, in its application resources or in its token dictionaries ([Theming](theming.md#token-dictionaries)). An app that already has a `SecondaryText` or a `BodyLabel` keeps its own, on its own pages; Spine's controls do not read it.

To change how Spine's controls look, set their style options ([Theming](theming.md#style-options)). The tokens are what those options start from, not a way to restyle them.

## Without `UseSpine()`

The three classes work in an app that only uses a control package. The resources are added by the main package's theme service, so without it there are no keys in XAML; take the values in C#.

## Sample

The Showcase's **Typography** page shows the six text styles and the colours on a grouped card, in both themes.
