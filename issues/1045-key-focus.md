# Issue #1045 — Focus for a remote and a keyboard: ring, first focus, key hook, sections in view (D10)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1045
**Branch:** issue/1045-key-focus
**Status:** Completed

## Plan

Step D10 of `docs/plans/out-of-the-box.md`, the general core as decided: no tile control, a property on any view.

1. **`KeyFocus`**, an attached-property class beside `Tap`: `IsFocusable` makes the view a stop, the ring is drawn while it has the focus (`ShowRing`, `RingColor`, `RingThickness`), `Scale` for the television's grow. OK runs `Tap.Command`.
2. **First focus and restore** without code in the page: `SpinePage` tells `KeyFocus` when it appears and disappears; the page on top gets its last focused view back, else its `IsInitial` view, else its first stop.
3. **`SpinePage.OnKey(KeyPress)`**, offered every key before the window's own handling, through a wrapper round the window's callback (the activity's and each sheet's dialog).
4. **`KeyFocus.IsSection`**: the focus landing in a marked container scrolls the vertical `ScrollView` just far enough for the whole container.
5. Android first. `KeyFocus.IsSupported` is false elsewhere.

## Changes

- `Extensions/KeyFocus.cs`: the attached properties, the per-view state, the pages that are showing, the restore, the section scroll. `Platforms/Android/KeyFocus.Android.cs`: `Focusable` (never in touch mode), the ring as a `GradientDrawable` in the view's overlay with the `Border`'s corners or ellipse, `WindowCallbackWrapper` for the keys, touch mode as "not driven by keys".
- `Core/KeyPress.cs`: `SpineKey` and `KeyPress` (`Key`, `IsDown`, `RepeatCount`, `IsRepeat`, `PlatformKeyCode`).
- `SpinePage`: `protected virtual bool OnKey(KeyPress)`; the page reports its appearing and disappearing to `KeyFocus`.
- `SpineApplication.Android.cs` and `BottomSheetPageExtensions.Android.cs`: the key wrapper on the activity's window and on a sheet's dialog.
- Showcase: **Remote and keyboard** (`Pages/Remote/KeyFocusPage`): four sections of tiles, a tile that lets the page take Left and Right, a pushed page and a sheet to come back from, the ring's variants.
- Docs: `key-focus.md` (new), `tv-apps.md` (the navigation rules and the "what should move" table), `upgrading.md`, `getting-started.md`, the README, the plan.

## Decisions

- **MAUI's own focus members carry the state.** MAUI's Android handler already mirrors the platform focus into `IsFocused`, `Focused` and `Unfocused`, and `Focus()` requests it. So `KeyFocus` has no focused property or event of its own.
- **The ring is in the view's overlay, not its foreground.** `Tap` owns the foreground (the ripple). The overlay draws over the content and inside a `Border`'s clip.
- **Back is not offered to `OnKey`.** With the system's back handling on (Android 13 and later, when the app opts in) Back does not arrive as a key, so a page would get it on some devices only.
- **The page on top has the keys.** `SpinePage` cannot tell a sheet from a region; the last page that appeared is the one on top, and a page that disappears hands the keys and the focus back to the one before it, which covers a sheet closing over a page that is not told it appears again.
- **A focus the platform moves while a page is leaving is not remembered**: only the page on top records its last focused view.
- **Not built:** iOS, Mac Catalyst and Windows (UIKit's focus system needs a focusable proxy view per stop and could not be driven from the simulator tools here; left out rather than shipped unseen); a long-press command; a focus look for `SpineRow`; glow and pulse.

## Verified

Google TV emulator (Android 14, 1080p), the Showcase's page opened by link and driven with `adb shell input keyevent`:

- the first focus lands on the `IsInitial` tile, with the ring in the accent and the scale;
- Right and OK open a tile through `Tap.Command`; the page's `OnKey` sees every key;
- Down into the third and fourth section scrolls the whole section in, heading included; Up into a section already in view scrolls nothing;
- the volume tile takes Left and Right in `OnKey` while the focus stays on it;
- a pushed page and Back: the focus is back on the tile that opened it; a sheet and its Close button (a MAUI `Button`, focused with Down, OK): the focus is back on the tile that opened it;
- a touch on a tile shows no ring; light mode shows the ring in the accent.

Seen and left: while a sheet is open, the ring on the dimmed page under it sits on another tile than the one that opened the sheet (Android moves the focus when the sheet's window takes over); the right tile has it again when the sheet closes. After a touch, the first key lands where Android's focus search puts it.

Not checked: a television box, a keyboard on a phone or tablet, TalkBack, a tab host.
