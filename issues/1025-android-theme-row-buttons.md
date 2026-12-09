# Issue #1025 — Android: plain controls keep the old theme's colours after a theme change; a row with icon buttons grows on iOS

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1025
**Branch:** issue/1025-android-theme-row-buttons
**Status:** Completed

## Plan

Two faults left over from C5 (#1023) and C9 (#1019, #1021) of `docs/plans/out-of-the-box.md`.

1. **Android theme change.** Find why a plain `Label`, `Picker`, `DatePicker`, an entry's underline and a
   `RadioButton`'s box keep the old theme's colours while the app is open, and fix it in Spine in the smallest
   general way, for a system change and for the app's own theme choice, with an open sheet. Prefer the platform's own
   mechanism; if that is recreating the activity, prove that page state, an open sheet and text being typed survive,
   or do not choose it.
2. **Row height.** A row with `RowIconButton`s is 60 points on iOS since the button grew to its 44-point touch
   target. Keep the touch size and let the row be as tall as without the buttons, without changing rows with other
   tall accessories.

## Changes

- `Platforms/Android/PlainControlTheme.Android.cs` (new): after a theme change, walks the visual tree from the
  window's page, the root region and the sheet region. A control whose colour the app has not set gets what a new
  control of its kind reads from the theme now: text and hint colours (`Label`, `Picker`, `DatePicker`,
  `TimePicker`, `RadioButton`, entries), a text field's underline and the search bar's, the radio button's ring and
  the fill behind it, the drawables of `Switch` (AppCompat) and the tint lists of Material 3's, and the tracks of
  `Slider` and `ProgressBar`.
- `SpineApplication.Android.cs`: runs the refresh from `RequestedThemeChanged`, dispatched, so it comes after
  MAUI's own handlers and after the activity's theme has taken the new mode.
- `BottomSheetPageExtensions.Android.cs`: an open sheet's surface is painted again at a theme change.
- `SpineHostPage`, `SpineTabbedHostPage`: the sheet's region is a logical child of the host page, so a theme change
  (`AppThemeBinding`, `DynamicResource`) reaches an open sheet.
- `SpineRow`: an accessory made only of `ImageButton`s no taller than the row icon button reaches into the row's
  vertical padding (a negative margin on the accessory's holder, not on the buttons, so the touch area stays
  inside the row).
- Docs: `theming.md` (the workaround note is replaced by what Spine does, what it costs and where it stops),
  `buttons.md`, `upgrading.md`, the plan.
- `issues/1025-maui-android-theme-report-draft.md`: draft report for dotnet/maui. Not posted.

## Decisions

- **Cause.** MAUI's activity declares `uiMode` in `configChanges`, so a theme change recreates nothing. MAUI
  re-raises `TextColor` for `InputView` and `SearchBar` only. `TextViewExtensions.UpdateTextColor` keeps the
  colours a `TextView` had when first mapped and puts those back for "no colour", so a `Label` cannot follow;
  `Picker` and `DatePicker` are not mapped again at all. A radio button's `BorderDrawable` takes
  `android:windowBackground` once as its fill. AppCompat keeps tint lists per context and does not drop them at a
  configuration change, which is why underlines and switches keep the old tint.
- **Recreating the activity was not chosen.** It is the platform's own mechanism, and it would make every native
  view right. It was tried with a configuration change MAUI does not handle (font scale) and a page open in the
  Showcase: the app came back on its start page. A recreated activity starts a Spine app's navigation over, so
  page state and an open sheet do not survive.
- **A walk instead, driven by a fresh view, not by a list of attributes per control.** The walk is one pass over the
  tree per theme change. What a control should look like is asked of a new platform view of the same kind, so
  Spine does not repeat which theme attribute each widget reads. The per-control part that remains is where MAUI
  or AppCompat holds the stale thing: the radio button's fill, the switch's and slider's drawables.
- **The fresh view needs resources of its own.** AndroidX caches tints per context and colour lists per resources
  object, and neither is emptied when the activity's resources change mode in place (the app's own theme choice).
  A plain `ContextWrapper` was right for system changes and stale on the third in-app change; a copy of the theme
  into new resources lost attributes (magenta rings). What holds in both cases: a configuration context fixed at
  the current configuration, with the activity's own theme object.
- **Only where the app set nothing.** `TextColor`, `PlaceholderColor`, `Background`, `TrackColor`, `ThumbColor`
  set by the app are left alone. Material 3's switch gets new tint lists and nothing is mapped again, because MAUI
  keeps the first list as its "no colour" value.
- **A button is left out.** Its text sits on the accent in both themes.
- **The sheet.** With the controls right, an open sheet showed two older faults: its surface is painted once, and
  its region had no parent, so a colour bound to the theme stayed. Both are fixed here, since "right with an open
  sheet" needs them. This is part of plan step D11.
- **Row height: in the row, not in the button style.** A negative margin on the button would shrink its parent,
  and a touch outside a parent's bounds is not delivered, so the touch size would have dropped to 28. The margin
  is on the row's accessory holder, whose parent is the row's grid. The rule is by content (only `ImageButton`s,
  none taller than `SpineIconButtonStyles.Size(Row)`), so a row with a taller button or any other accessory is as
  before.

## Verified

- Pixel 10 Pro emulator, template app with a page of plain controls built against the local packages: system
  change light to dark and back twice, the app's own choice four times, an open sheet with typed text through
  both kinds of change. Text, underlines, radio buttons, switches, slider and progress bar match a start in that
  theme; the typed text and the sheet stay.
- Same emulator, Showcase (Material 3): start page, AI client, Rows, Calendar and an open sample sheet through
  system changes both ways; the AI client page through the app's own Dark and Light.
- Row height, measured as the distance between the buttons of two rows: iPhone 17 Pro simulator 61.3 points before,
  54.3 after; a tap 20 points above a button's centre, inside the row's padding, presses it. Emulator 72.3 dp
  before and after (a two-line row's minimum is already taller than the button).
- Not checked: Windows; a page that is in memory but not in the window at the change; a tabbed host's sheet.
