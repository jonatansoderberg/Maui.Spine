# Control conventions

What a Spine control calls its properties, events and commands, and what every control does without being asked. New API follows this page. The controls that came before it do not all agree with it; each section lists them under **Today**, so nobody takes an exception for the rule. Renaming them, with the old names kept for a release, is a step of its own in `docs/plans/out-of-the-box.md` (E3).

When MAUI has a control for the same thing, take MAUI's name first (`IsRefreshing`, `Placeholder`, `ItemsSource`, `ReturnCommand`). This page is for what MAUI does not settle.

## Text

| Name | Is |
|---|---|
| `Text` | The content of a control that is its text: a label, a button, a text field, markdown |
| `Title` | The main line of something with more parts: a row, a segment, a tab, a page |
| `Detail` | The line under a title |
| `Value` | What a row or a chart shows for the thing its title names |
| `Header`, `Footer` | The text above and below a group: a section, a column |
| `Placeholder` | What an empty field shows |

A part of a control that has these gets the part's name first: `EmptyTitle`, `EmptyText` and `EmptyActionText` on `StateView`, `RefreshErrorText`.

A string property takes the text itself. Localized text comes from the binding or from `{String …}` ([Strings](strings.md)), never from a second `…Key` property.

## Icons

| Name | Type | Is |
|---|---|---|
| `Icon` | `string?` | The file name of an SVG among the app's embedded SVG files (`"gear.svg"`), drawn by `Plugin.Maui.Spine.Svg` ([SVG](svg.md)) |
| `IconSource` | `ImageSource?` | Any image instead, where a control takes one |
| `IconSize`, `IconColor`, `IconSpacing`, `IconBackground` | | What belongs to the icon starts with `Icon` |

A control with two icons names them by place: `MinimumIcon`, `MaximumIcon`.

**Today:** `Svg` on `[PageAction]`, `PageAction`, `MenuAction`, `SubMenu`, `Segment` and `TopTab` is the same thing as `Icon`. `DataGridSwipeAction` has `IconSvg` and `IconGlyph` (a glyph of an icon font).

## Colours

- A colour property ends in `Color` and takes one `Color?`: `TextColor`, `AccentColor`, `TrackColor`.
- `null` means "from the theme": the control then reads the app's accent (`SpineColors.Accent`) or the platform's colour for that part from `SpineColors` ([Design tokens](design-tokens.md)), and follows it as it changes. A control does not write a system grey, red or blue of its own.
- In XAML a colour for each theme is an `AppThemeBinding` on that one property. There is no second property for dark.
- Where a binding cannot be written (an attribute, an options class, a constant), the pair is `X` and `DarkX`: `Tint` and `DarkTint` on `[PageAction]`.

**Today:** `Foreground` and `IconBackground` have no `Color` suffix. `SvgImageSource` has `TintColor` with `LightTintColor` and `DarkTintColor`. `SpineSection` has `PageBackgroundLight` and `PageBackgroundDark`; `SpineThemeOptions` has `AccentLightKey` and `AccentDarkKey`.

## State

| Name | Means |
|---|---|
| `IsLoading` | The control's data is not there yet, and it shows its loading look in place of it |
| `IsLoadingMore`, `IsRefreshing` | More is being fetched while what is there stays (`IsRefreshing` is MAUI's pull-to-refresh) |
| `IsBusy` | Work is going on and the content stays: a chat waiting for its answer |
| `IsActive` | A mode or an effect is on: a highlight plays, a search field is open |
| `IsEnabled`, `IsVisible` | MAUI's, with MAUI's meaning |
| `IsToggled` | On or off, where the control is or holds a switch: MAUI's name from `Switch`. Two-way by default (`SpineRow.IsToggled`) |

Other booleans:

- `Is<State>` for a state (`IsDestructive`, `IsDragging`).
- `Show<Part>` for a part that can be left out (`ShowChevron`, `ShowWeekNumbers`, `ShowAxes`).
- `Can<Verb>` for what the user may do.
- No `Enable…`, `Use…` or `Disable…`, and no negative names: a property that is `true` adds something.
- A behaviour an app may want everywhere and one control may want otherwise has the same name in both places: a `bool` in the `…StyleOptions`, with the default, and a `bool?` on the control, where `null` means what the options say (`DetailMarquee` on `SpineRowStyleOptions` and `SpineRow`).
- A default that depends on the control's other properties is not a second property. The app's value wins when there is one: `SpineEntryRow.IsSpellCheckEnabled` is off for an email keyboard until the app sets it.

**Today:** `Skeleton.IsActive` means loading. `AnimatedLabel` has `EnableScrolling` and `EnableFadeOnTextChange`, and `HeroCollectionView` `EnableAdaptiveOverlay`. `MenuButton.ShowsSelection`, `HidesTabBar` and `PageAction.HideDisabled` are in the third person or negative.

## Selection

A control the user picks something in has three things, with the same value in each:

| | Name | |
|---|---|---|
| Property | `Selected<What>`: `SelectedIndex`, `SelectedDate`, `SelectedColor` | Two-way by default |
| Event | `SelectionChanged` | With the old and the new value, and `IsUserInitiated` |
| Command | `SelectionChangedCommand` | With the new value as its parameter |
| Property | `SelectionCommandTrigger` | `UserOnly` (default) or `AnyChange` |

The event is raised for every change of the value, and `IsUserInitiated` says whether the user picked in the control or a binding or code set the value. The command runs for the user's picks only, so a view model that sets the value when its page loads does not get its own change back; `SelectionCommandTrigger="AnyChange"` makes it run for every change.

**Today:** `Calendar` has `DateSelected` and `DateSelectedCommand`, after MAUI's `DatePicker.DateSelected`. `LineChart.Selection` is the selected point. Only `SegmentedControl`, `TopTabs` and `Calendar` have `SelectionCommandTrigger` and `IsUserInitiated` so far.

## Commands and events

- A control that does one thing has `Command` and `CommandParameter`: a row, a tap, a button.
- A part of a control that is tapped and is not a `Button` gets `Tap.Command`, not a `TapGestureRecognizer`: it has the pressed state, the screen-reader role and the `CanExecute` handling of every platform. A `Button` a control or a sample shows takes its look from the role styles ([Buttons](buttons.md)).
- Everything else a view model may want has an event in the past tense and a command named after it: `Completed` and `CompletedCommand`, `LinkTapped` and `LinkCommand`. The command's parameter is what the event's arguments carry.
- An event without a command is for the view only (layout, drawing). If an app would handle it in a view model, it gets a command.
- A command's `CanExecute` disables the control it belongs to, as MAUI's `Button` does.

**Today:** `LinkCommand`, `ItemCommand` and `CellCommand` leave the verb out.

## Sizes and times

- Lengths are `double` in device-independent units, with no unit in the name: `IconSize`, `Spacing`.
- Times are `TimeSpan`, named `…Duration`, `…Delay` or `…Interval`: `WaveDuration`, `LongPressDuration`.
- A margin that should line up with the page is `HeaderBarConstants.PageMargin`, never a number of the control's own.
- Text that should line up with a section's header and footer is `SpineSection.TextInset="True"` on the view (`SpineSection.DefaultTextInset` in code), never `Margin="16,0"`: the inset is another number on the Mac and on Windows.
- A size the platform decides (the body font, a row's height, a control's height, a section's or a card's corners) is the default from `SpineMetrics` ([Design tokens](design-tokens.md)), not a number per control.

**Today:** `AnimatedLabel` counts in `…Ms` and `…Dp` (`FadeDurationMs`, `FadeEdgeWidthDp`).

## Options types

| Suffix | For |
|---|---|
| `…Options` | What an app sets once, in `UseSpine…(options => …)`, or passes to a call |
| `…StyleOptions` | The look of a family of controls, set app-wide, as a resource or on one instance: `SpineRowStyleOptions`, `DataGridStyleOptions` |

**Today:** `RegionDefaultsConfig`, `SheetDefaultsConfig`, `TabDefaultsConfig`, `SearchConfig`, `ShortcutsConfig`, `AIConfiguration` and `SpineTabBarStyle`.

## What every control does

- **Theme and accent.** It repaints through `SpineTheme.Track(this, …)`, which runs after a theme, accent or language change and holds the view weakly. It does not subscribe to `RequestedThemeChanged` itself.
- **Reduce Motion.** It checks `ReducedMotion.IsOn` before it animates, and has a still state that says the same thing.
- **Accessibility.** One screen-reader element per thing the user acts on, with a description; `Semantic.Merge` for a row made of several views.
- **Platform support.** A feature a platform does not have is a static `IsSupported` on the type that offers it (`ColorPicker.IsSupported`, `BarcodeScannerView.IsSupported`, `Glass.IsSupported`, `Transition.IsSupported`, `Semantic.IsSupported`), and the call returns at once there. It does not throw. When only one use of the type is missing, the member names the use (`Reorder.IsSupportedOnLayouts`). An attached property set where it cannot act writes one `[Spine]` console line the first time, through `Unsupported.Say(feature, why)`: once per feature for the app, never per element. The page of the control has a Platforms line or table that says what happens on each platform, also where the answer is "nothing".
- **Out of the box.** With no property set it looks like the platform's own control of that kind, in both themes. An app sets properties to differ from the platform, not to reach it.
- **XAML.** It goes in a namespace its package already has, which the app's global XAML namespaces cover ([Page pattern](page-pattern.md#global-xaml-namespaces)), so a page writes `<SpineRow …>` with no prefix. A control does not bring a namespace of its own.

## What comes with a new control

- A page under `docs/wiki/` with the same parts in the same order: what it is, setup, a first example, a table of properties, platform notes, where it is in the Showcase. A row in the README's documentation table.
- A page in the Showcase (`samples/MauiSpineSampleApp/Pages/<Name>`) that shows it by design, with options for what a reader would want to try.
- XML comments on every public member.
- Its own package when it brings a dependency the main package does not have ([Packages](packages.md)).
