# Buttons

A `Button` style for each role a button has on a page, an `ImageButton` style for a button that is only an icon, and `Tap.Command` for every other view that is tapped. The styles are in `Plugin.Maui.Spine.Core` beside the [design tokens](design-tokens.md) and are application resources in every app that calls `UseSpine()`. Nothing to register.

```xml
<Button Text="Save"   Style="{StaticResource PrimaryButton}"     Command="{Binding SaveCommand}" />
<Button Text="Cancel" Style="{StaticResource SecondaryButton}"   Command="{Binding CancelCommand}" />
<Button Text="Delete" Style="{StaticResource DestructiveButton}" Command="{Binding DeleteCommand}" />
```

## Platforms

iOS, Android, Mac Catalyst and Windows. Each style takes the platform's own corners, heights and press feedback: the tables under [Roles](#roles), [States](#states) and [Icon buttons](#icon-buttons) have a column per platform. `Tap.Command` works on all four; `Semantic.Merge` on iOS, Mac Catalyst and Android (`Semantic.IsSupported`).

## Roles

| Key | `SpineButtonRole` | Use it for | Background | Text |
|---|---|---|---|---|
| `PrimaryButton` | `Primary` | The one thing the page is for. One per view | `Accent` | `OnAccent` |
| `SecondaryButton` | `Secondary` | Another thing to do | `ControlFill` | `PrimaryText` |
| `TonalButton` | `Tonal` | A next step that is not the main one | `AccentSubtle` | `Accent` |
| `DestructiveButton` | `Destructive` | What deletes or cannot be undone | `ControlFill` | `Destructive` |
| `PlainButton` | `Plain` | The least weight: a link-like action | none | `Accent` |

The colours are read as dynamic resources, so a button follows the theme and a change of accent while it is on screen. In C#, `SpineStyles.Button(SpineButtonRole.Primary)` is the same style.

## Size

Each style has the platform's size, from `SpineMetrics`:

| | iOS | Mac | Android | Windows |
|---|---|---|---|---|
| Least height and width (`ControlHeight`) | 44 | 32 | 48 | 40 |
| Corners (`ButtonCornerRadius`) | a capsule (12 before iOS 26) | a capsule (6 before macOS 26) | a capsule | 4 |
| Text (`ButtonFontSize`) | 17, the primary one bold | 13, the primary one bold | 14 | 14 |
| Side padding | 20 | 14 | 24 | 12 |

A button is never lower or narrower than the platform's least tap target. For a smaller button in a heading line, keep the style and set `HeightRequest`, `MinimumHeightRequest`, `Padding` and `FontSize` on the button, and give it a `Margin` of the missing points so that the tapped area stays at the least size.

A button is as wide as its text unless its layout stretches it: in a `VerticalStackLayout` it fills the width, in a `HorizontalStackLayout` it does not.

## States

| State | Look |
|---|---|
| Pressed | The whole button at 60 % on iOS, Mac and Windows. Android answers with its ripple |
| Disabled | The whole button at 40 %, as a disabled row |

A style of the app's own that is `BasedOn` one of these keeps the states.

## Icon buttons

An `ImageButton` that shows one SVG glyph has three styles, one per size. Each turns SVG on (`SvgImageSource.EnableSvg`), has a transparent background, draws the glyph in the text colour (`PrimaryText`, read as a dynamic resource, so it follows the theme) at the header bar's stroke weight, and has the states above.

```xml
<ImageButton Style="{StaticResource IconButton}" SvgImageSource.Svg="palette.svg"
             Command="{Binding PickColourCommand}" SemanticProperties.Description="Colours" />

<!-- inside a row -->
<SpineRow Icon="lamp.svg" Title="Blind" Detail="{Binding Position}">
    <SpineRow.Accessory>
        <HorizontalStackLayout>
            <ImageButton Style="{StaticResource RowIconButton}" SvgImageSource.Svg="arrowdown.svg"
                         Command="{Binding DownCommand}" SemanticProperties.Description="Down" />
            <ImageButton Style="{StaticResource RowIconButton}" SvgImageSource.Svg="arrowup.svg"
                         Command="{Binding UpCommand}" SemanticProperties.Description="Up" />
        </HorizontalStackLayout>
    </SpineRow.Accessory>
</SpineRow>
```

| Key | `SpineIconButtonSize` | Use it for | iOS | Mac | Android | Windows |
|---|---|---|---|---|---|---|
| `IconButton` | `Regular` | A button on its own: on a card, over a picture, in a bar the app draws. The header bar's button | 44, glyph 25 | 32, glyph 18 | 48, glyph 24 | 32, glyph 22 |
| `CompactIconButton` | `Compact` | A bar where buttons sit close: the header bar's compact button, a toolbar item | 34, glyph 20 | 28, glyph 18 | 34, glyph 20 | 32, glyph 20 |
| `RowIconButton` | `Row` | One or several buttons at the end of a row | 44, glyph 22 | 28, glyph 18 | 48, glyph 22 | 32, glyph 20 |

The first number is the side of the button's square, which is what a finger hits; the glyph is centred in it. The regular and compact sizes are the header bar's own numbers (`HeaderBarConstants.Height` and `GlyphSize`, `CompactButtonHeight` and `CompactGlyphSize`), so a button beside the bar matches the bar's. In C#: `SpineIconButtonStyles.Size(SpineIconButtonSize.Row)`, `SpineIconButtonStyles.GlyphSize(…)`, and the whole style from `SpineIconButtonStyles.Style(…)`.

- **The row size is the platform's touch target** (44 points on iOS, 48 dp on Android) around a smaller glyph than the header bar's, so several sit side by side without looking heavy. As a `SpineRow`'s accessory, alone or several in a layout, the buttons reach into the row's vertical padding, so the row is no taller for them: a row with a title and a detail is 54 points on iOS with or without buttons (it was 60 with them), and 72 dp on Android either way. The touch size is unchanged. An `ImageButton` taller than the row size, and any other accessory, stays inside the padding. A button that is the only way to do something important, or one that stands on its own, is an `IconButton`.
- **What differs goes on the button.** A property set on the button wins over the style: `SvgImageSource.TintColor="{DynamicResource Destructive}"` for another colour, `BackgroundColor` for a fill, which takes the header bar's shape (a circle; a rounded rectangle with a 4-point corner on Windows; `CornerRadius` for another), `WidthRequest` and `HeightRequest` with `SvgImageSource.Padding` for another size.
- **Not `BasedOn`.** The styles are merged into the application resources when the first window is created, after `App.xaml` and `Styles.xaml` have been read, so a style there cannot be based on one of them. An app that wants its own icon button writes the whole style, with the sizes above from `SpineIconButtonStyles` or `HeaderBarConstants`.
- **A name for the screen reader.** An icon says nothing to it: give every icon button a `SemanticProperties.Description`.
- **Glass.** `Glass.Style` on an icon button makes it a round glass button of that size on iOS 26 ([Glass buttons](glass-buttons.md)).

The styles are in the main package, `Plugin.Maui.Spine`, which has both the SVG attached properties and the theme service that merges them. The role styles above are in `Plugin.Maui.Spine.Core`, which does not know SVG.

## The app's own keys win

A key the app defines itself, in its resources or its token dictionaries, is left alone: an app with a `PrimaryButton` or an `IconButton` of its own keeps it, and removes it to get Spine's. The same holds for the colour keys `ControlFill`, `PrimaryText` and `AccentSubtle`. An app that defines `AccentSubtle` and no `TonalButton` gets Spine's tonal button on its own tint.

An implicit `Button` style in the app (the MAUI template has one) still applies to a button with one of these styles, for the properties the role style does not set, such as `FontFamily`.

## Any view as a button: `Tap.Command`

A card, a row of the app's own, an image: anything that is tapped and is not a `Button` gets `Tap.Command`, not a `TapGestureRecognizer`.

```xml
<Border Tap.Command="{Binding OpenCommand}" Tap.CommandParameter="{Binding .}"
        Semantic.Merge="True" StrokeShape="RoundRectangle 14">
    ...
</Border>
```

It gives what a gesture recognizer does not:

- **A pressed state on every platform**: a highlight on iOS and the Mac (and a lighter one under a pointer), the theme's ripple on Android, hover and pressed fills on Windows. It follows a `Border`'s rounded corners.
- **A button to the screen reader**, with `Semantic.Merge="True"` one element that reads the texts inside. Platforms: iOS, Mac Catalyst and Android (`Semantic.IsSupported`). On Windows the layout gets the joined description and its children leave the accessibility tree, through MAUI's own properties, but it is given no button or toggle trait and has not been tried with Narrator; the first merge writes one `[Spine]` line to the console.
- **`CanExecute`**: a command that cannot run takes no press and reads as dimmed.
- **The whole bounds as the target**, with no `BackgroundColor="Transparent"` to make a layout hit-testable.
- Controls inside keep their own touches, a drag still scrolls the list, and `Haptics.OnTap`, `ContextMenu.Items`, guards and `Unlock` work on it.

The details are in [Rows](rows.md#tapcommand).

## A press that finishes before the page

A page is built on the thread that draws an app's own animations. A button that springs back when it is let go therefore stands still half-way for as long as the page it opens takes to build. An app can let the press finish first:

```csharp
builder.UseSpine(options => options.Press.FinishBeforeNavigation = true);
```

It is **off** unless the app turns it on, as every page then comes a tenth of a second or two later. With it on, a navigation through `INavigationService` waits for the presses that are playing: the highlight of a `Tap.Command`, and what a control of the app's own tells of:

```csharp
PressMotion.Track(plate.ScaleToAsync(1, 160, Easing.SpringOut));
OpenCommand.Execute(null);
```

- Nothing playing, nothing waited for: a page opened by a key, a link or a push comes at once.
- `options.Press.MaximumDelay` is the longest a press holds up a page, a quarter of a second unless set.
- A second tap on the way does not open a second page. A control with a touch handling of its own asks `PressMotion.IsLeaving`.
- Under Reduce Motion nothing waits.

## Sample

`samples/MauiSpineSampleApp/Pages/Buttons` shows the five roles, buttons side by side, disabled buttons, the three icon button sizes (with their touch squares shaded, and in two rows) and a card with `Tap.Command`. `samples/MauiSpineSampleApp/Pages/Press` opens a page that is heavy to build, with the press finished first or not.
