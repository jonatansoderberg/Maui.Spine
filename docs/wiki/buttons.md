# Buttons

A `Button` style for each role a button has on a page, and `Tap.Command` for every other view that is tapped. The styles are in `Plugin.Maui.Spine.Core` beside the [design tokens](design-tokens.md) and are application resources in every app that calls `UseSpine()`. Nothing to register.

```xml
<Button Text="Save"   Style="{StaticResource PrimaryButton}"     Command="{Binding SaveCommand}" />
<Button Text="Cancel" Style="{StaticResource SecondaryButton}"   Command="{Binding CancelCommand}" />
<Button Text="Delete" Style="{StaticResource DestructiveButton}" Command="{Binding DeleteCommand}" />
```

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

## The app's own keys win

A key the app defines itself, in its resources or its token dictionaries, is left alone: an app with a `PrimaryButton` of its own keeps it, and removes it to get Spine's. The same holds for the colour keys `ControlFill`, `PrimaryText` and `AccentSubtle`. An app that defines `AccentSubtle` and no `TonalButton` gets Spine's tonal button on its own tint.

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
- **A button to the screen reader**, with `Semantic.Merge="True"` one element that reads the texts inside.
- **`CanExecute`**: a command that cannot run takes no press and reads as dimmed.
- **The whole bounds as the target**, with no `BackgroundColor="Transparent"` to make a layout hit-testable.
- Controls inside keep their own touches, a drag still scrolls the list, and `Haptics.OnTap`, `ContextMenu.Items`, guards and `Unlock` work on it.

The details are in [Rows](rows.md#tapcommand).

## Sample

`samples/MauiSpineSampleApp/Pages/Buttons` shows the five roles, buttons side by side, disabled buttons and a card with `Tap.Command`.
