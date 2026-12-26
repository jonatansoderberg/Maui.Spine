# Issue #1085 — Keys on the Mac and iPad, continuous corners, text that fits, fading lists, a press that finishes

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1085
**Branch:** issue/1085-keys-corners-fit-fade-press
**Status:** Completed

## Plan

Five things an app built on Spine had written for itself and that others have a use for, and four faults it worked
around:

1. `OnKey` on iOS and Mac Catalyst.
2. The corners iOS draws, as the shape of a `Border`.
3. A label whose text finds room for itself.
4. A list that fades out at its edges.
5. A press that is played out before the page it leads to is built, off unless the app turns it on.

Nothing that exists changes for an app that does not use them, except that a page which already overrides `OnKey` gets
keys on two more platforms.

## Changes

- **Keys** (`KeyCatcher.Apple.cs`, `KeyFocus.cs`, `KeyPress.cs`, `SpinePage.cs`): a view that becomes first responder
  while a page that overrides `OnKey` is on top. New names in `SpineKey` (`PageUp`, `PageDown`, `Home`, `End`),
  `KeyPress.Text` and `KeyPress.IsSupported`. Android fills them in too.
- **`ContinuousRoundRectangle`** and `{ContinuousCorners 22}`. `Corners.Of` reads the corners of MAUI's rounded rectangle
  and Spine's, for what is drawn over a view: tap, reorder, skeleton, highlight, glass and the shared element's flight.
- **`FitLabel`**, its arithmetic in `TextFit`.
- **`ScrollFade.Length`**: a mask on Apple's lists, the system's fading edge on Android's.
- **`SpineOptions.Press`** and **`PressMotion`**; `NavigationService` waits for what plays.
- **Pages with a base page of the app's own** were not registered: the view model was looked for in the nearest base
  class only (`ViewModelTypeOf`).
- **A `ScrollView` with its scroll bar hidden** showed it on the Mac once its content had been measured (`ScrollFit`).
- **A shared element** whose page builds itself when it knows its size was not found, and the page came without the
  flight. `SharedElementFlight` waits for the arriving page's first layout.
- **A blur or glass part of the way, made while the device is being turned**, became clear when the turn ended. It is
  made once more after it.
- **The Showcase**: Continuous corners, Text that finds room, Fading edges, A press that finishes (with a page that is
  heavy to build, on a base page of its own); Remote and keyboard shows the last key.
- **Docs**: `continuous-corners.md`, `fit-label.md`, `scroll-fade.md`, a section in `buttons.md`, `key-focus.md` for the
  Mac and the iPad, the README's table, feature availability, `upgrading.md`.

## Decisions

- **The corner is a `VisualElement` that is an `IShape`, not a `Shape`.** A border in MAUI 11 asks a `Shape` for its path
  without telling how large it is, and got an empty one: the border and all that was in it could not be seen. MAUI 10
  passes the size. This way it works in both, and the border still hears when the radius changes.
- **Command and Control stay the menus'**, and a text field that is being edited keeps its keys: a page that takes keys
  must not take Copy away.
- **Only a page that overrides `OnKey` gets the keyboard** on Apple. The others are left as they were.
- **The press is told of, not guessed**: Spine knows its own highlight, and an app's spring is announced with
  `PressMotion.Track`. Nothing playing, nothing waited for.
- **`FitLabel` never breaks a word** to win a line; the ellipsis comes first.

## Checked

- `ci/test-all.sh`'s projects: 2083 passed, none failed. New: `TextFitTests`, `ContinuousRoundRectangleTests`.
- The four new pages and the keyboard page by pictures on the Mac, in the iOS 26 simulator and in the Android emulator.
- Keys on the Mac: arrows and letters, again after another page and after a sheet. In the simulator with its keyboard:
  an arrow. In the emulator: End and a letter; the first key after a touch goes to leaving touch mode, as before.
- The flight into a page that builds itself, frame by frame in the simulator with the option off and on: with it on the
  tile is back at its full size before the page starts.
- A blur on a page that is built anew at each turn: turned over and back in the simulator, it stays.
- `SPINE_SHOWCASE_LEAKS` with the six new or changed pages: none left on the Mac and in the simulator. On Android the
  page that was closed last stays until the next one opens, whichever page it is; it does not add up.
- **Not run**: Windows (built by the release), an iPad or a phone with a keyboard connected, and the hidden scroll bar on
  the Mac by eye.

A page that sets new content in `OnSizeAllocated` shows nothing on Android, with or without this change: Android takes no
new content in the middle of a layout. The sample builds in `MeasureOverride`.

A sixth fault, found while checking the blur that is made during a turn: a blur part of the way (`BlurThin`, or any
strength under 1) was stronger the first time its page was shown than after the app had been in the background or the
device turned. A pushed page is put in place with UIKit's animations off, and an animation made then cannot be paused:
the effect goes all the way. It is made with animations on now. In the simulator the first picture and the ones after
the background and after a turn there and back are the same to the pixel; on the Mac the Materials page is as before.
**An app that has got used to the stronger first blur sees a lighter one**, the strength it asked for.
