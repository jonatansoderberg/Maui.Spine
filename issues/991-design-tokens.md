# Issue #991 — Colour tokens, a type scale and shared metrics in Plugin.Maui.Spine.Core

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/991
**Branch:** issue/991-design-tokens
**Status:** Completed

Steps C6 and C7 of `docs/plans/out-of-the-box.md` (#924).

## Plan

- `SpineColors`, `SpineTextStyle`, `SpineMetrics` and `SpineStyles` in `Plugin.Maui.Spine.Core`.
- XAML reaches them the way it reaches the accent: the main package's theme service writes them into the dictionary
  it already merges into the application resources (`Accent`, `OnAccent`), under the app's own keys.
- Spine's style option classes take their shared numbers and colours from them. A value changes only where the
  packages disagreed.

## Changes

- **`SpineColors`**: `Accent(theme)` (the app's accent or the system blue: the one fallback), `SecondaryText`,
  `Separator`, `Destructive`, `GroupedBackground`, `RaisedSurface`, each for a theme, and `Keys` with the resource
  names.
- **`SpineTextStyle`** (`Title`, `Headline`, `Body`, `Subheadline`, `Footnote`, `Caption`) with
  `SpineMetrics.FontSize` / `FontAttributes` and the `Label` styles `SpineStyles.Label(style)`, keys `TitleLabel` …
  `CaptionLabel`.
- **`SpineMetrics`**: `BodyFontSize`, `RowHeight`, `ControlHeight`, `SectionCornerRadius`, `CardCornerRadius`,
  `ControlCornerRadius`, `Spacing`.
- **`ThemeService`** adds the styles once and the colours on every theme change, for the keys the app has not
  defined in its resources or its token dictionaries.
- **Rows**: title, value and detail sizes, minimum height, spacing, detail colour, destructive colour, the accent
  fallback; the section's corner radius, separator and background; `SpineSection.PageBackgroundLight` / `Dark`. No
  value changed.
- **Markdown**: body size, code corner radius, link fallback, quote text, rule.
- **Chat**: body size, control height, accent fallback, secondary text, error.
- **DataGrid**: row height, accent fallback, muted text.
- **Calendar**: accent fallback, weekday names. **Charts**: the three muted label colours.
- **Main package**: `CodeField`'s accent fallback and error colour, the page actions' accent fallback.
- **Showcase**: the Typography page shows the type scale and the colours; 15 `FontSize="13"` + grey pairs became
  `FootnoteLabel` + `SecondaryText`; its own `SecondaryText` token is gone, so Spine's shows. A launch hook for
  checks from a script: `SPINE_SHOWCASE_PAGE` and `SPINE_SHOWCASE_THEME` (see `MainPage.ViewModel.cs`).
- **Docs**: `docs/wiki/design-tokens.md` (new), README, `control-conventions.md`, `theming.md`, `packages.md`,
  `upgrading.md`, the Core package's README and description.

## Visible changes

| Control | Was | Is |
|---|---|---|
| `DataGrid` row | 56 everywhere | 52 on iOS 26, 44 before it, 38 on the Mac; 56 on Android and Windows |
| `MarkdownView` text on the Mac | 14 | 13 |
| `ChatView` text on the Mac | 17 | 13 |
| `ChatView` composer and buttons on the Mac | 44 | 32 |
| Secondary text in `ChatView` and `DataGrid`, light | `#6C6C70` | `#8A8A8E` (Windows `#616161`, dark `#CFCFCF`) |
| Quote text in `MarkdownView` | `#6C6C70` / `#AEAEB2` | `#8A8A8E` / `#98989F` |
| Rule in `MarkdownView`, light | `#D1D1D6` | `#C6C6C8`, `#E8E8E8` on iPhone and iPad with iOS 26 |
| Weekday names in `Calendar` | `#8E8E93` | `#8A8A8E` / `#98989F` |
| Axis and column labels in the charts | `#86868B` or `#6D6D72` / `#8D8D93` | `#8A8A8E` / `#98989F` |
| Error text in `ChatView` | `#C62828` / `#FF6B6B` | `#FF3B30` / `#FF453A`, Material's on Android |
| Error in `CodeField` on Android | `#FF3B30` / `#FF453A` | `#B3261E` / `#F2B8B5` |

On Windows the secondary text of Chat, DataGrid, Markdown quotes, Calendar weekdays and chart labels becomes Windows'
own (`#616161` / `#CFCFCF`), as a row's detail already was.

## Decisions

- **The values are what Rows already had.** Rows had a value per platform for each of these; the other packages had
  one value for all. So "the platform's own" is Rows' table, and Rows did not change.
- **Opaque colours.** Apple's secondary label is translucent; the token is the colour it has on the raised surface,
  as Rows had it, so it also works where alpha is dropped (drawn text, tinted glyphs).
- **Spine's controls do not read the app's keys.** An app's own `SecondaryText` wins in the app's XAML, and Spine's
  rows keep the platform's grey. Otherwise an app with a light-only `SecondaryText` would get that colour in dark
  rows after an upgrade. A control's look is still changed through its style options.
- **`GroupedBackground` is transparent on Android and Windows**, as `SpineSection`'s page background was: such a page
  keeps the page's own background there.
- **`RaisedSurface` on Android is a neutral Material container (`#F4F4F4` / `#1F1F1F`, tones 96 and 12), and a
  section on Android stays transparent.** Material's lists are flat; a card is not. Not seen on a device.
- **`RowHeight` is 56 on Windows**, DataGrid's old value there. A `SpineRow` on Windows is a settings card and keeps
  its own 69. Windows' own list row is lower (40); changing a grid nobody could look at was left out.
- **`ControlHeight` is 32 on the Mac idiom**, so the chat composer shrinks there with its text. Seen on the Mac, see
  Checked.
- **`CardCornerRadius` equals the section's** on Apple's platforms and Windows, so a card beside a section has the
  same corners; 12 on Android, where a section is square.
- **Six text styles, with `Subheadline`.** iOS apps use 15 a lot. Android has no step between 16 and 14, so
  `Subheadline` and `Footnote` are both 14 there; Windows' `Footnote` and `Caption` are both 12.
- **Style keys end in `Label`** (`FootnoteLabel`), because the MAUI template already has `Headline` and
  `SubHeadline`, with other sizes. Button styles will end in `Button` (D3).
- **The styles set size and weight only.** The colour is a second attribute (`TextColor="{DynamicResource
  SecondaryText}"`), since a footnote is not always grey.
- **Styles cannot be `BasedOn` from `App.xaml`**: the dictionary is merged when the first window is created, as the
  accent's keys are. The wiki says so.
- **Left as they are:** the section header and footer grey (`#6D6D72` / `#8D8D93`: it sits on the page, not on the
  surface), the fill greys (`#F2F2F7` / `#2C2C2E` for code blocks, chips and fields: a fill, which has no token yet),
  `ScannerOverlay`'s blue (always over a camera picture), the badge red of page actions (a count, not a deletion),
  the charts' `DodgerBlue` (C8), and Widgets, which has its own colour model.
- **The Showcase has 315 font-size literals left** of 330, and its colour literals are untouched: most are part of a
  sample's own drawing.

## Checked

- **Built:** every project under `src/` for `net10.0-ios` (50 of 50, also on `master` before the change); Core, Rows, Markdown, Chat, DataGrid, Calendar and Charts for `net10.0-android` and `net10.0-maccatalyst`; the Showcase for `net11.0-ios` and `net11.0-maccatalyst`.
- **Tests:** all 21 test projects pass (the live voice tests have nothing to run without keys).
- **iPhone 17 Pro simulator, iOS 26.4, light and dark:** Rows, DataGrid, Markdown, Chat and Settings compared pixel by pixel with `master`. Rows, Markdown and Settings are unchanged (the only differences are a scrolling label and the version row). DataGrid rows are 4 points lower. Chat shows no difference on its empty state. The Typography page shows the six text styles and the colours in both themes.
- **The app's keys win:** a `Destructive` put in the Showcase's `Colors.xaml` and a `Separator` put in its token dictionaries both showed in place of Spine's (probe removed again).
- **Mac (Mac idiom), light:** Chat (13-point text, 32-point composer), Markdown, DataGrid (38-point rows, 54 with two lines) and Rows look right.
- **Not built or run:** Windows (cannot be built on a Mac; CI is off). Read instead: the Windows branches of `SpineColors.SecondaryText` and `RaisedSurface` are the values `SpineRowStyleOptions` and `SpineSectionStyleOptions` had, and `SpineRow`'s 69 is kept. Android was built, not run. The Mac in dark mode, the Calendar and the charts were not looked at after the change; quote text, the rule and error text were not brought on screen.
