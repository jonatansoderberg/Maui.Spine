# Issue #1061 — Template leftovers in the Showcase (H6)

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/1061
**Branch:** issue/1061-showcase-template-leftovers
**Status:** Completed

## Plan

Step H6 of `docs/plans/out-of-the-box.md`, after C5 (#1023), which left the Showcase's `Styles.xaml` and its
`ThumbColor` strip for this step.

1. Read what the Showcase's pages use of `Styles.xaml`, `Colors.xaml` and the fonts.
2. Take out what nothing uses, and replace the code that strips `ThumbColor` at start-up with XAML.
3. The Showcase looks the same: five pages (start, Rows, Buttons, Theming, Settings), light and dark, on the iPhone
   simulator and an Android emulator, before and after, compared pixel by pixel.
4. Say what a rename of the root namespace would touch, and do it only if it is mechanical.

## Changes

- **`Resources/Styles/Styles.xaml`, 434 lines to 290.** Gone: the implicit styles for six controls no page of the
  Showcase has (`IndicatorView`, `DatePicker`, `RadioButton`, `SearchHandler`, `SwipeItem`, `TimePicker`) and the
  commented-out template styles (`TitleBar`, `Page`, `Shell`, `NavigationPage`, `TabbedPage`).
- **`ThumbColor` in XAML.** The six `ThumbColor` setters of the `Switch` and `Slider` styles are
  `{OnPlatform Android=…, WinUI=…}` now: set where the platform draws a coloured thumb, absent on iOS and the Mac,
  where the thumb is white in every state.
- **`App.xaml.cs`:** `UsePlatformThumb`, which took those setters out of the merged styles at start-up on iOS and the
  Mac, is gone. The constructor only loads the XAML.
- **`Resources/Styles/Colors.xaml`, 52 lines to 27.** Gone: 22 keys nothing reads: `DarkSurface`, `AcrylicSurface`,
  `AcrylicFrameBackgroundColor`, `Secondary`, `SecondaryDarkText`, `Tertiary`, `Magenta`, `MidnightBlue`, `Gray100`
  and the thirteen brushes (`PrimaryBrush` … `Gray950Brush`).
- `docs/plans/out-of-the-box.md`: the H6 row and "Last updated".

## Decisions

- **The implicit styles the pages use stay.** Sixteen implicit styles are left (`ActivityIndicator`, `Border`,
  `BoxView`, `Button`, `CheckBox`, `Editor`, `Entry`, `ImageButton`, `Label`, `Picker`, `ProgressBar`, `RefreshView`,
  `SearchBar`, `Shadow`, `Slider`, `Switch`), with `ContentPage` and the keyed `HeaderBarTitle`. Each has pages that
  use the control with nothing set (92 XAML files have a `Label`, 55 a `Button`, 22 a `Switch`), so taking one out
  changes how those pages look: a label goes from 14 to 17 points on iOS, a button loses its fill. The step is to
  leave the Showcase looking the same. Moving its pages to Spine's named styles so that the file can go is a change
  of look and belongs to the design review, not here.
- **No font is unused.** The three registered fonts are all read: `BrandonGrotesqueBlack` by the header title, the
  start page and the Markdown sample, `BrandonGrotesqueLight` and `JosefinSansBold` by the Typography sample.
- **The root namespace stays `MauiSpineSampleApp`.** A rename is not mechanical. It touches 249 C# files, 102 XAML
  files (`x:Class` and `clr-namespace`), the project file and its folder, three projects that refer to it, the
  solution file, 77 pages under `docs/` that show the namespace or the path, and a widget layout file that names its
  model's type. It also changes names the system keeps: on Android the activity, the receivers and the widget
  providers get their Java names from the namespace, so widgets already placed on a home screen are dropped by the
  update and the documented `adb shell am start -n …/<activity>` changes. The application id
  (`se.cosmomedia.spineshowcase`) and the display name are already right, so the namespace is seen only in source.
- **`OnPlatform` rather than a second style file per platform.** One line per setter says where the thumb is
  coloured; the styles stay in one file, and nothing runs at start-up.

## Verification

- Builds: `net11.0-ios` (simulator), `net11.0-android` and `net11.0-maccatalyst`, Debug, 0 errors each.
- Pictures: five pages (start, Rows, Buttons, Theming, Settings) × light and dark × the iPhone simulator and a Pixel
  emulator, before and after: 40 pictures, compared pixel by pixel (a channel difference above 8 counts; the Android
  status bar with its clock is left out).
  - **Same, every pixel:** Buttons (both themes, both platforms), Theming dark on iOS.
  - **Differ only where the page moves or shows the build:** the start page (the descriptions roll), Rows (one row's
    long detail rolls), Theming (the activity indicator spins; 489 to 950 pixels inside it) and Settings (the version
    row shows the build id, which is the minute of the build: 494217 before, 494222 and 494223 after).
  - The switches (on, off, disabled), the check box and the slider on Rows and Theming are pixel for pixel the same on
    both platforms: the Android thumb colours come through `OnPlatform` as they did from the plain setters, and the
    iOS thumb is the platform's as it was after the strip.
- Not checked: the Mac's look (it builds; the same `OnPlatform` branch as iOS applies), Windows (not built here), and
  pages other than the five.
