# Remote and keyboard focus

`KeyFocus` lets a remote's D-pad or a keyboard drive a page: any view can be a stop for the focus and show a ring while it has it, a page gets its focus back when it returns, and a section scrolls into view as a whole. A page can also take the keys itself with `OnKey`, on the Mac and an iPad too. In `Plugin.Maui.Spine`; nothing to register.

## Platforms

| | Android | iOS, Mac Catalyst | Windows |
|---|---|---|---|
| The focus, its ring and sections (`KeyFocus.IsSupported`) | Supported: a television, and a phone or tablet with a keyboard | Not built; the properties do nothing | Not built; the properties do nothing |
| A page takes keys, `OnKey` (`KeyPress.IsSupported`) | Supported | Supported: the Mac's keyboard, and a keyboard connected to an iPad or iPhone | Not built; `OnKey` is never called |

[Limits](#limits) says what that leaves.

## A view the focus lands on

```xml
<Border KeyFocus.IsFocusable="True" KeyFocus.Scale="1.08"
        Tap.Command="{Binding OpenCommand}" Tap.CommandParameter="{Binding .}">
    ...
</Border>
```

The arrow keys and Tab move between the focusable views by Android's own focus search (the nearest one in the direction of the key). OK, Enter and Space run the view's [`Tap.Command`](buttons.md#any-view-as-a-button-tapcommand), with its ripple. Touch never gives the focus, so a phone shows no ring until a keyboard is used.

| Property | Default | |
|---|---|---|
| `KeyFocus.IsFocusable` | `False` | The view is a stop for a remote or a keyboard |
| `KeyFocus.ShowRing` | `True` | The ring while the view has the focus |
| `KeyFocus.RingColor` | the app's accent; white in dark mode and black in light mode when it has none | |
| `KeyFocus.RingThickness` | 3 | |
| `KeyFocus.Scale` | 1 | The scale while focused. The view grows from its middle and over its neighbours: leave room around it. No animation under Reduce Motion |
| `KeyFocus.IsInitial` | `False` | The view that gets the focus the first time its page appears |
| `KeyFocus.IsSection` | `False` | On a container: [kept in view as a whole](#sections-stay-in-view) |

The ring is drawn inside the view's bounds and follows a `Border`'s rounded corners or its ellipse. The properties go in a `Style`, so a page's tiles get them once:

```xml
<Style x:Key="Tile" TargetType="Border">
    <Setter Property="KeyFocus.IsFocusable" Value="True" />
    <Setter Property="KeyFocus.Scale" Value="1.08" />
    <Setter Property="KeyFocus.RingColor" Value="White" />
</Style>
```

**A look of the app's own.** The view's own `IsFocused`, `Focused` and `Unfocused` follow the focus, and `Focus()` moves it. A glow, a pulse or another frame hangs on those, with `KeyFocus.ShowRing="False"`:

```csharp
tile.Focused += (_, _) => tile.Shadow = Glow;
tile.Unfocused += (_, _) => tile.Shadow = null;
```

Set a `Shadow` on the view from the start (with opacity 0) and only change it on focus: a shadow given to a focused view for the first time re-wraps the Android view, and the focus is dropped.

## First focus and the focus coming back

Nothing to write. When a page appears, Spine puts the focus

1. where it was the last time the page was showing, if that view is still on the page, visible and enabled;
2. else on the view marked `KeyFocus.IsInitial="True"`;
3. else on the first focusable view of the page.

That holds for a page that is opened, come back to from a page that covered it, and for the page under a sheet when the sheet closes. It happens a moment (150 ms) after the page's appearing, when the views are attached, and only while the window is driven by keys: a page opened by touch gets no focus.

A list that is filled later has nothing to focus when the page appears; focus its first row when it arrives (`row.Focus()`).

## A page takes keys

A page sees every key first, before Android moves the focus or clicks the focused view:

```csharp
public partial class PlayerPage
{
    protected override bool OnKey(KeyPress key)
    {
        if (key.Key is not (SpineKey.Left or SpineKey.Right))
            return false;

        if (key.IsDown)
            ViewModel.Seek(key.Key == SpineKey.Right ? 10 : -10);

        return true;   // the press and the release: the focus stays where it is
    }
}
```

- `OnKey` is on the page (the view), as `OnAppearing(NavigationDirection)` is. The page on top gets the keys: a sheet while it is open, then the page under it again.
- `KeyPress` has `Key` (`Up`, `Down`, `Left`, `Right`, `Select`, `Space`, `Tab`, `Escape`, `PageUp`, `PageDown`, `Home`, `End`, `Menu`, `PlayPause`, `Rewind`, `FastForward`, `Other`), `IsDown`, `RepeatCount` and `IsRepeat` for a held key, and `PlatformKeyCode` (Android's `Keycode`, Apple's `UIKeyboardHidUsage`) for a key without a name.
- `Text` is what the key types with the keyboard's own layout, for a letter as a shortcut: `key is { IsDown: true, Text: "m" }`. It is `null` for a key that types nothing.
- Return `true` for both halves of a key, the press and the release. Android acts on the half it is left with.
- **Back is not offered.** With the system's back handling on, Android does not send it as a key. A page that must answer Back overrides its view model's `OnBackRequestedAsync`.
- No code in `MainActivity` or in a scene delegate: Spine puts itself in front of the window's key handling, and of every sheet's.

**On the Mac and an iPad** the keys go to a page that overrides `OnKey`, and only while it is on top. What the system needs the keyboard for goes first:

- A text field that is being edited keeps its keys. The page has them again when the field is left.
- A key held with Command or Control goes to the menus.
- A held key repeats after 0.4 seconds and then every 0.08.
- Return `false` for a key the page has no use for, and it goes on to whatever would have had it.
- A page or a sheet that closes hands the keyboard back when it has left the screen, so a key pressed in the middle of a page change is not seen.

## Sections stay in view

Android scrolls a focused view into sight by itself, and no further: the heading above a row of tiles stays outside. Mark the container that holds the heading and the row:

```xml
<ScrollView>
    <VerticalStackLayout>
        <VerticalStackLayout KeyFocus.IsSection="True">
            <Label Text="CONTINUE WATCHING" />
            <ScrollView Orientation="Horizontal"> ...tiles... </ScrollView>
        </VerticalStackLayout>
        ...
    </VerticalStackLayout>
</ScrollView>
```

When the focus lands on a view inside a section, the vertical `ScrollView` around it scrolls just far enough to show the whole section: to its bottom when it ends below the viewport, to its top when it starts above it or is taller than the viewport, and not at all when it is in view already. It follows Android's own scroll by a moment (320 ms) and is not animated under Reduce Motion.

## Limits

- **The focus on iOS, Mac Catalyst and Windows.** Not built. MAUI's own controls (`Button`, `Entry`, a `CollectionView`'s rows) keep the keyboard focus their platform gives them; a `Border` with `Tap.Command` is not a keyboard stop there.
- **A long press of OK.** `Tap` has no long-press command; a view that needs one takes it from the platform view (`LongClick`) for now.
- **Rows.** A `SpineRow` is not a stop by itself and shows no focus. `KeyFocus.IsFocusable="True"` on the row gives it the ring.
- **Looks.** A glow, a pulse and a glass pill stay the app's ([Spine on a television](tv-apps.md)).
- **After a touch**, the first key press lands where Android's focus search puts it, not on the last focused view: Android does not let a view take the focus while the window is in touch mode.

Seen on a Google TV emulator (Android 14), and `OnKey` on a Mac and in the iOS simulator with its keyboard. Not on a television box, and not with a keyboard connected to a phone or an iPad.

## Sample

The Showcase's **Remote and keyboard** page (`samples/MauiSpineSampleApp/Pages/Remote`) has all of it, with the last key the page saw at the top.
