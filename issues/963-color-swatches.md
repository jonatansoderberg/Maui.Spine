# Issue #963 — ColorSwatches: a row of colour discs as the standard way to choose a colour

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/963
**Branch:** issue/963-color-swatches (stacked on issue/955-showcase-settings-page, PR #956)
**Status:** Completed

## Plan

Step D2 of `docs/plans/out-of-the-box.md` (#924). The owner decided (2026-12-09) that the colour discs one of the
apps has are nicer than the Showcase's and should be what Spine gives everyone. So the discs become a control in
`Plugin.Maui.Spine.Controls.Rows`, with that app's look and arrangement, and the Showcase uses it:

1. `ColorSwatches`, `ColorSwatch`, `ColorSwatchesStyleOptions` and the event arguments.
2. `SpineSection` tells the control where its rows' titles start.
3. The Showcase's Settings page uses the control.
4. The wiki: a page for the control, and the settings convention names it.

## Changes

- **`ColorSwatches`** (`Plugin.Maui.Spine.Controls`, package Rows): `ItemsSource` of `ColorSwatch`, `SelectedItem`
  and `SelectedColor` (both two-way), `SelectionChanged` (every change, with `IsUserInitiated`),
  `SelectionChangedCommand` (the user's pick only, the picked `ColorSwatch` as the parameter), `StyleOptions`.
- **`ColorSwatch`**: `Color`, `DarkColor`, `Name`, all bindable, and `ColorFor(theme)`. Not sealed.
- **`ColorSwatchesStyleOptions`**: `DiscSize` 32, `RingSize` 42, `RingThickness` 2, `TargetSize` 44 (48 on Android),
  `Spacing` and `LineSpacing` 4, `VerticalPadding` 10, `OutlineThickness` 0.5, `RingColor`, `OutlineColor`,
  `DisabledOpacity`; on the Mac idiom 20, 28, 1.5, 30, 2 and 6.
- **`ColorSelectionChangedEventArgs`**: `OldItem`, `NewItem`, `OldColor`, `NewColor`, `IsUserInitiated`.
- **`SpineSection`** gives a `ColorSwatches` among its rows the text inset of the nearest visible `SpineRow` (above
  first, then below, then a hidden one, then the row padding) and starts the separator above the discs there. It
  takes the inset away when the control leaves the section.
- A string, `Spine.ColorSwatches.Selected` ("{0}, selected", "{0}, vald").
- **Showcase, Settings:** the Accent row has the `ColorWell` where the system has a picker and the accent's name as
  its value elsewhere, then `ColorSwatches`. The "Any colour" row, the hand-made discs, `SwatchPadding` and the
  strings `Settings.AnyColour` and `Settings.Accent.Selected` are gone. `AccentSwatch` is now a `ColorSwatch` that
  carries its `SampleAccent`. A pick applies at once and the picker previews and restores on cancel, as in #955.
- **Wiki:** `color-swatches.md` (new), a row in the README's table, the accent row of the table in
  `settings-pages.md` and its Sample paragraph, the swatches section of `rows.md` (its example is now tags in a
  `WrapLayout`, followed by the control), a sentence in `pickers.md`, and the package's README.

## Follows when other PRs have merged

**Done in #981** (`issues/981-merged-pr-followups.md`), after the other PRs merged. The list is kept as it was written.

Left out here because the same lines are changed by another open PR:

- **The Colours example of the Showcase's Rows page** (`Pages/Rows/RowsPage.View.xaml`, `RowsPage.ViewModel.cs`),
  which #960 (grey row icons) also edits. After #960, in the view replace the `WrapLayout` and the "Any colour" row
  of the Colours example with

  ```xml
  <SpineRow Icon="palette.svg" Title="Colour" IsVisible="{Binding CanPickAnyColor}"
            Command="{Binding PickAnyColorCommand}">
      <SpineRow.Accessory>
          <ColorWell SelectedColor="{Binding Accent}" />
      </SpineRow.Accessory>
  </SpineRow>
  <ColorSwatches ItemsSource="{Binding Swatches}" SelectedColor="{Binding Accent}" />
  ```

  and the first line of `Example.Code` (`<WrapLayout …> … </WrapLayout>`) with the `ColorSwatches` line, after
  the row. In the view model `Swatches` becomes `IReadOnlyList<ColorSwatch>` filled with
  `new ColorSwatch(Color.FromArgb(s.Hex), s.Name)`, and `SwatchPadding`, `MarkSwatch`, `OnAccentChanged` and the
  `RowsSwatch` class go. This was built and run before it was taken out (see Verification). Then the Sample
  sentence of `pickers.md` says "a `ColorWell` row that opens the picker over `ColorSwatches`".
- **`rows.md`, the first paragraph of "Swatches and chips in a section"**, which #954 (control conventions) edits:
  drop "colour swatches, " from "(colour swatches, tags)" and write "48-point children" for "48-point swatches".
- **`SelectionCommandTrigger` on `ColorSwatches`**, after #950: the bindable property, and
  `byUser || SelectionCommandTrigger == SelectionCommandTrigger.AnyChange` where `Commit` runs the command.
- **The package description in `Plugin.Maui.Spine.Controls.Rows.csproj`**, which #935 edits: add `ColorSwatches`.

## Decisions

- **The look is the app's later variant:** a 32-point disc with a hairline round it, a 2-point ring of 42 points in
  the text colour (not the disc's own colour, as the Showcase had), in a 44-point tap target, 4 points between
  targets.
- **The disc's edge lines up with the titles, not the ring's.** The tap target is larger than the disc, so the
  control's padding is the title's inset minus half the difference. The ring of the first disc reaches 5 points
  left of the line when that disc is selected. The app's hard-coded 52 put the disc 2 points right of the title.
- **The section tells the control its inset**, the control does not go looking. The section already walks its rows
  for the separators and knows each row's `TextInset`, which follows the row's icon, badge and style. Nothing is
  hard-coded, and #960's change of the icon sizes moves the discs with the titles.
- **The separator above the discs starts where the discs do**, as a separator above a row starts at its text. A
  plain view in a section still gets a separator from the row padding.
- **Outside a section, no indent** and no negative margin: the first tap target starts at the control's edge, so
  the first disc is 6 points in.
- **Two selection properties, one selection.** `SelectedColor` is what an app that stores a colour binds;
  `SelectedItem` is for one that stores more than a colour. A colour matches a disc by its `Color` or its
  `DarkColor`, compared at 8 bits a channel, so a colour that went through a hex string or the picker still
  matches. A theme change does not rewrite `SelectedColor`: the ring stays where it is.
- **The command's parameter is the `ColorSwatch`**, not the colour: only a pick of a disc runs it, and the swatch
  carries both colours, the name and whatever a derived class adds. A view model that wants the colour binds
  `SelectedColor`.
- **A tap on the disc already selected raises nothing.** Nothing changes, and there is no page to open.
- **No `SelectionCommandTrigger` yet.** That enum comes with #949 (PR #950), which this branch does not have. The
  command runs for the user's pick only, which is that enum's default; the property joins when #950 is in.
- **The control writes its own properties with `IElementController.SetValueFromRenderer`**, and only when they
  differ. A plain `SetValue` removes a one-way binding from the property: the first version lost the Showcase's
  one-way `SelectedColor` binding before the page showed, and the ring was missing at load.
- **`ColorSwatch` is a `BindableObject`**, so a view model can rename its swatches when the language changes and
  keep its list, and the control repaints. The control listens to the list and the swatches through a weak
  listener.
- **The hairline is light in dark mode** (`#22FFFFFF`), dark in light mode (`#22000000`). The app uses the dark one
  in both, where it cannot be seen against a dark group.
- **The press feedback is `Tap`'s default**, a square highlight over the tap target, as in the app.
- **Its own wiki page**, not a section of `rows.md` or `pickers.md`: both are changed by several open PRs.

## Verification

- Rows built for net10.0-ios and net10.0-android; the Showcase for net11.0-ios and net11.0-android. The new files build without warnings.
- On the iPhone 17 Pro simulator (iOS 26.4), Settings page:
  - dark and light (the app's own Appearance setting, put back to Dark): the discs start at the title's line, the
    separator too, the ring is white in dark mode and near black in light, and it stays on the same disc when the
    theme changes while the colours change to the other theme's;
  - the ring shows on the accent in use when the page opens, also after a restart;
  - a tap on a disc moves the ring, sets the accent and the colour well;
  - a colour picked in the system's picker shows in the well and leaves no ring; a tap on a disc afterwards brings
    the ring back (the one-way binding survived the picks);
  - the accent was left on Blue.
- The Rows page's Colours example with the control and a two-way `SelectedColor` (the edit under "Follows", not
  in this PR): the ring was on the bound colour at load, and a tap on another disc moved the ring and the well.
- **Not run:** Android, Windows and the Mac (the Mac idiom's smaller sizes are untested); VoiceOver and the
  tooltip; the name row where there is no picker; a disabled control; closing the picker without a pick.
- No unit tests: the control is a MAUI view and the test projects have no MAUI reference.
