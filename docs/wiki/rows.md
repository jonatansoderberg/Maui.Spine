# Rows and taps

Three pieces for list rows and tappable cards:

- **`Tap.Command`** (the main package, `Plugin.Maui.Spine`): an attached command on any view, with the platform's own press feedback.
- **`Semantic.Merge`** (the main package): a layout that reads as one element to VoiceOver, TalkBack and Narrator.
- **`SpineRow`**, **`SpineEntryRow`**, **`SpineSliderRow`**, **`SpineSection`** and **`SpineForm`** (package `Plugin.Maui.Spine.Controls.Rows`): a settings or key/value row built on both, a text field as a row, a slider as a row, the group that makes rows look like the platform's own Settings, from rows in markup or from a list, and the page that holds the groups.

A colour well, the system's colour picker and a time picker with its wheels in the page are in [Colour and time pickers](pickers.md).

## Platforms

iOS, Android, Mac Catalyst and Windows. Taps and rows are the same on each; what differs is what the screen reader is told by `Semantic.Merge` (`Semantic.IsSupported` is `false` on Windows):

- **iOS**: the merged view becomes the accessibility element (`IsAccessibilityElement`), with the button, toggle-button (iOS 17+) and not-enabled traits. Inside a `CollectionView` without selection MAUI clears the button trait when it binds a cell; Spine puts it back.
- **Android**: the merged view is screen-reader focusable with the children's text as its content description; the node reports `android.widget.Button` or `android.widget.Switch` (checkable, checked) and is disabled when the command cannot run.
- **Windows**: taps, hover and pressed fills are there; the merged description reaches Narrator through MAUI's `SemanticProperties.Description`, without a button role. Built in CI, not tried on a device.

## Setup

Nothing to register. `Tap` and `Semantic` attach themselves when the view gets its handler; `SpineRow` has no builder call. A detail that rolls (`DetailMarquee`, off by default) is drawn with [AnimatedLabel](animated-label.md), which `UseSpine()` registers (call `UseSpineAnimatedLabel()` in an app without `UseSpine`). Icons and the chevron are embedded SVGs, resolved by the [SVG pipeline](svg.md) that `UseSpine()` sets up.

XAML namespaces: `Tap` and `Semantic` are in `Plugin.Maui.Spine.Extensions` (assembly `Plugin.Maui.Spine`), `SpineRow` in `Plugin.Maui.Spine.Controls` (assembly `Plugin.Maui.Spine.Controls.Rows`). Neither needs a prefix; the build declares both (see [Page pattern](page-pattern.md#global-xaml-namespaces)).

## SpineRow

`[icon] [title / detail] [value] [accessory] [status] [check] [chevron]`; everything but the title is optional.

```xml
<!-- A navigation row: a command shows the chevron -->
<SpineRow Icon="lamp.svg" Title="Appearance" Value="{Binding Theme}"
          Command="{Binding PickThemeCommand}" />

<!-- A switch row: tapping anywhere on the row flips the switch -->
<SpineRow Icon="bell.svg" Title="Notifications" Detail="Goals and match start"
          IsToggled="{Binding Notify}" />

<!-- Key/value: a title and a value, nothing else -->
<SpineRow Title="Version" Value="1.0 (1)" />

<!-- An icon on a coloured square, as in iOS Settings (a circle on Android) -->
<SpineRow Icon="wireless.svg" Title="Wi-Fi" Value="Home"
          Command="{Binding WiFiCommand}" />

<!-- One choice of a list: a check mark instead of a chevron -->
<SpineRow Title="Name" IsSelected="{Binding ByName}" Command="{Binding SortCommand}" CommandParameter="Name" />
```

| Property | |
|---|---|
| `Icon` | Short name of an embedded SVG, drawn as a grey glyph (`IconColor`; the text colour on Windows) |
| `IconSource` | A picture in the icon's place, drawn as it is: no tint and no badge, at the icon's size (`IconSize`). For a club's crest, a person's photo or a service's logo. Wins over `Icon` while set; the row keeps its icon column, so its text and the separator above it line up with the rows around it |
| `IconBackground` | A fill behind the icon, which turns white: a 30-point rounded square on iOS (22 points with the Mac idiom), a 40 dp circle on Android. Windows draws no badge (`ShowIconBadges`): a 20-point glyph in the text colour, as its Settings. `null`, the default, is no badge: the row's icon is a grey glyph. A colour is for the few rows that have one of their own ([Settings pages](settings-pages.md#icons-and-their-colours)) |
| `Title`, `Detail` | Two lines; the detail is smaller and secondary |
| `DetailMarquee` | Whether a detail longer than two lines rolls on one line instead of being cut after its second line. `null` (default) = what `DetailMarquee` in `SpineRowStyleOptions` says, which is not to roll. See [Long details](#long-details) |
| `IsToggled` | Makes the row a switch row: a `Switch` at its end, on when this is `true`, flipped by a tap anywhere on the row. Binds two-way. `null` (default) = not a switch row |
| `Value` | Secondary text: the current choice, or the value of a key/value row |
| `ValuePlacement` | `Auto` (default) = under the title on Android (a preference's summary), at the end elsewhere, and under the title there too when title and value do not fit on one line; `Trailing`, `Below` |
| `IsSelected` | `null` (default) = not a choice; `true` shows a check mark in the accent colour, `false` leaves its place empty |
| `Accessory` | Any view at the end: a button, a badge, a colour well, or a `Switch` of the app's own (see [Switch rows](#switch-rows)) |
| `Menu` | A `MenuItems` the row opens on a tap with the platform's pop-up menu; the row shows its picker's choice as the value and ends in an up-and-down chevron |
| `Status` | `None` (default), `Ok` (a white check on green) or `NeedsAttention` (a white "!" on orange), at the end of the row. On the Mac and Windows a row with a `Detail` shows it as a dot before the detail instead ("● Connected"), and keeps its chevron |
| `IsDestructive` | The title in red, no chevron: a row that deletes or removes |
| `IsToggled` on Windows | The switch gets "On" or "Off" before it, as in Windows Settings (`ShowSwitchState` in `SpineRowStyleOptions`); so does a `Switch` accessory |
| `Menu` on Windows | The choice shows in a combo box, as in Windows Settings (`MenuAsDropDown`) |
| `ShowChevron` | `null` (default) = shown when the row has a `Command`, no switch or `Accessory`, `IsSelected`, `Status` or `IsDestructive`; never on Android |
| `Command`, `CommandParameter` | Run on a tap anywhere on the row (through `Tap.Command`) |
| `StyleOptions` | `SpineRowStyleOptions`: fonts, sizes, padding, colours |

`IsEnabled="False"` dims the row and takes away its press and command.

### Switch rows

`IsToggled` makes a row a switch row in one attribute. It binds two-way, so the view model's property follows the user's flip and the switch follows the property. A tap anywhere on the row flips the switch, which is also what a screen reader's activation does: the row reads as one toggle, "Notifications, on".

```xml
<SpineRow Icon="bell.svg" Title="Notifications" IsToggled="{Binding Notify}" />
```

A `Switch` as the row's `Accessory` is the same row the long way, and wins when both are set. Use it for a switch that needs more than its value: a colour of its own, `IsEnabled` apart from the row's, a `Toggled` handler in the view.

```xml
<SpineRow Icon="bell.svg" Title="Notifications">
    <SpineRow.Accessory>
        <Switch IsToggled="{Binding Notify}" OnColor="{DynamicResource Destructive}" />
    </SpineRow.Accessory>
</SpineRow>
```

A switch row with a `Command` of its own runs the command on a tap of the row and leaves the flip to the switch.

### Long details

A long title or `Detail` wraps to a second line and is cut with an ellipsis after it, so it reads in a still picture and at every text size. The row grows for the second line.

A value or a text field at the end of the row never takes the title's room. When the title, the value and the field do not fit on one line, the value moves under the title (where Android puts it anyway), and a text field (`Entry`, `Editor`) in `Accessory` moves under it too if the title still has no room, at the field's own width. Rotate the phone or make the text smaller and they move back. A switch, a button or a picker keeps its place.

```xml
<!-- iPhone, large text: "Version" on its own line, "0.261210.142 (494268)" under it -->
<SpineRow Title="Version" Value="{Binding Version}" />
```

A detail can roll on one line instead (to its end, a pause, back, a pause), as rows did by default before 2026-12-10:

```xml
<!-- this row -->
<SpineRow Title="Calendars" Detail="{Binding CalendarNames}" DetailMarquee="True" />

<!-- every row of the app, in App.xaml -->
<SpineRowStyleOptions x:Key="DefaultSpineRowStyleOptions" DetailMarquee="True" />
```

The three levels, first that speaks: the row's own `DetailMarquee`, `DetailMarquee` of the row's style options (its own `StyleOptions`, else the app's `DefaultSpineRowStyleOptions`), and not rolling. A rolling detail is a plain label until its text overflows, and a Skia canvas from then on.

- **Reduce Motion** (Remove animations on Android; `ReducedMotion.IsOn`) stops every rolling detail, whatever the row or the options say.
- **In a still picture** a rolling detail is text cut at both ends, and it keeps its size when the text size grows. That is why it is off by default.

The chevron is the header bar's back glyph (`HeaderBarConstants.BackGlyph`) turned around, so both arrows in an app are the same shape, drawn with a heavier stroke like the system's `chevron.forward` (`GlyphLineWidthScale`); in a right-to-left layout it points left. A `Menu` row's up-and-down chevron is drawn a quarter heavier, as it is smaller, unless `MenuGlyphLineWidthScale` gives it a weight of its own, and an icon without a badge has `IconLineWidthScale`.

The defaults follow the platform, so the same markup reads as native on both: on Android the value moves under the title and there is no chevron, as in Android's own settings. `ValuePlacement="Trailing"` and `ShowChevron="True"` keep the iOS layout on Android.

The row has no background and no separator of its own: group rows in a `SpineSection`, or in whatever card or list the app draws.

### Status, menus and destructive rows

What a settings page needs beyond a plain row, so an app doesn't draw its own marks and menu buttons. The convention for when to use which, and the colours that go with them, is in [Settings pages](settings-pages.md).

```xml
<!-- A pop-up menu: the picked row's title is the value -->
<SpineRow Icon="theme.svg" Title="Appearance" Menu="{Binding AppearanceMenu}" />

<!-- What works, and what needs the user -->
<SpineRow Icon="key.svg" Title="API key" Value="Saved"
          Status="Ok" Command="{Binding ManageKeyCommand}" />
<SpineRow Icon="key.svg" Title="Add an API key" Value="Missing"
          Status="NeedsAttention" ShowChevron="True" Command="{Binding AddKeyCommand}" />

<!-- What cannot be undone -->
<SpineRow Icon="delete.svg" Title="Delete account" IsDestructive="True"
          Command="{Binding DeleteAccountCommand}" />
```

```csharp
public MenuItems AppearanceMenu => field ??=
[
    new MenuPicker(SetThemeCommand)
    {
        new MenuAction("System") { IsChecked = true, CommandParameter = "system" },
        new MenuAction("Light") { CommandParameter = "light" },
        new MenuAction("Dark") { CommandParameter = "dark" },
    },
];
```

- **`Menu`** lays a menu button (`MenuButton.Items`) over the whole row: `UIButton.Menu` on iOS and Mac Catalyst, a `PopupMenu` on Android, a `MenuFlyout` on Windows. Without a `Value` of its own the row shows the title of the first `MenuPicker`'s `Selected`, and follows it while the row is on screen, also when the titles change with the language. The menu is the row's action: give it no `Command`. The row ends in `chevron.up.chevron.down` in the value's colour; Android has none and puts the value under the title, as a list preference. A screen reader reads the row through the button: "Appearance, System", a pop-up button.
- **`Status`** is read with the row: "API key, Saved, OK". The fills are `StatusOkColor` and `StatusAttentionColor` in `SpineRowStyleOptions` (the system green and orange), the size `StatusSize` (22 points, 24 dp on Android). A row with a status shows no chevron by default, so a row that works is managed with a tap; set `ShowChevron="True"` when the fix is a page of its own.
- **`IsDestructive`** colours the title with `DestructiveColor` (the system red; the Material error colour on Android) and leaves out the chevron. Ask before the command does what it says.

## SpineEntryRow

A text field as a row of a `SpineSection`, for a sign-in, an account or a name. It has no frame of its own, since the section's group is the frame: no UIKit border or Mac focus ring, no Android underline, no Windows box. It takes the rows' side insets, minimum height and title font, the placeholder is in the detail colour, and the section draws separators between it and the rows round it.

```xml
<SpineSection Header="Account">
    <SpineEntryRow Text="{Binding Email}" Placeholder="Email" Keyboard="Email"
                   ReturnType="Next" Completed="OnEmailCompleted" />
    <SpineEntryRow x:Name="PasswordRow" Text="{Binding Password}" Placeholder="Password"
                   IsPassword="True" ReturnType="Go" ReturnCommand="{Binding SignInCommand}" />
</SpineSection>
```

```csharp
void OnEmailCompleted(object? sender, EventArgs e) => PasswordRow.FocusField();
```

`IsPassword="True"` hides what is typed and puts an eye button at the end of the row that shows it. The button's screen-reader name is Spine's Show password or Hide password (`Spine.Row.ShowPassword`, `Spine.Row.HidePassword` in the [string store](strings.md)). `IsPasswordShown` is the eye's state and binds two-way: set it back to `false` to hide the password again.

| Property | Default | Description |
|---|---|---|
| `Text` | `null` | What is typed; binds two-way |
| `Placeholder` | `null` | Shown while the field is empty, and what a screen reader names the field by |
| `Keyboard` | `Default` | `Email`, `Numeric`, `Telephone`, … |
| `IsPassword` | `false` | Hides what is typed, with an eye button that shows it |
| `IsPasswordShown` | `false` | Whether the password is shown; the eye flips it |
| `IsSpellCheckEnabled` | `true`; `false` with the `Email` or `Url` keyboard and with `IsPassword` | Marks misspelt words. A value the app sets wins; turn it off for user names and codes |
| `IsTextPredictionEnabled` | `true`; `false` with the `Email` or `Url` keyboard and with `IsPassword` | Suggestions and autocorrection. A value the app sets wins; turn it off for user names and codes |
| `MaxLength` | `int.MaxValue` | The most characters the field takes |
| `ReturnType` | `Default` | What the return key says: `Next`, `Go`, `Done`, … |
| `ReturnCommand`, `ReturnCommandParameter` | `null` | Run by the return key |
| `StyleOptions` | `null` | The same `SpineRowStyleOptions` as `SpineRow`: font, size, padding, minimum height, title and detail colours |

`Completed` is raised when the return key is pressed, and `FocusField()` puts the cursor in the field, for moving from one field to the next. `IsEnabled="False"` dims the row like a `SpineRow`.

The field fills the row from its leading inset to the eye button, so a tap anywhere on the row lands in it. The row has no title of its own: the placeholder names the field, as in iOS's own sign-in forms.

## SpineSliderRow

A slider as a row, laid out the way each platform's own settings show brightness and volume:

- **iOS and the Mac** (Display, Sound): an icon or a word at each end and the slider between. No title or value: the section's header names it, and `Title` is what VoiceOver says for the slider.
- **Android**: the title and the value on a line, then the icon and the slider, as Material's settings slider.
- **Windows**: one card row with the icon and the title, then a 200-point slider with the value at its end.

```xml
<SpineSection Header="Volume">
    <SpineSliderRow Title="Volume" ValueText="{Binding VolumeText}" Value="{Binding Volume}"
                    MinimumIcon="volume0.svg" MaximumIcon="volume3.svg"
                    Command="{Binding SendVolumeCommand}" />
</SpineSection>

<!-- Words at the ends, for a scale an icon cannot say -->
<SpineSliderRow Title="Sensitivity" ValueText="{Binding SensitivityText}" Value="{Binding Sensitivity}"
                MinimumText="Harder" MaximumText="Easier" MaximumIcon="microphone.svg" />
```

| Property | |
|---|---|
| `Value` | Where the thumb is; binds two-way and follows the thumb while it moves |
| `Minimum`, `Maximum` | The ends, 0 and 1 by default |
| `Command`, `CommandParameter` | Run once when the slider is let go: for a value sent to a device or a server, not on every step |
| `Title` | Shown on Android and Windows; on iOS and the Mac only the slider's screen-reader name |
| `ValueText` | The value as text ("40 %"), shown on Android and Windows |
| `MinimumIcon`, `MaximumIcon` | SVGs at the ends on iOS and the Mac, in the detail colour; on Android and Windows the row's one icon is `MaximumIcon` (or `MinimumIcon`) |
| `MinimumText`, `MaximumText` | A word at an end instead of its icon (iOS, Mac) |
| `StyleOptions` | The same `SpineRowStyleOptions` as `SpineRow`: insets, height, fonts, colours, icon size |

`IsEnabled="False"` dims the row like a `SpineRow`. The slider is MAUI's own, so its colours follow the platform; set `MinimumTrackColor` in a `Slider` style to change them.

## SpineSection

A group of rows with an optional header and footer, drawn the way the platform's Settings are:

- **iOS and Mac Catalyst**: a filled group with 26-point corners (10 before iOS 26, 14 with the Mac idiom), no outline, separators from the row's text (after its icon) to 16 points before the group's edge (12 on the Mac), grey header and footer text. On iOS 26 the separators are 1 point thick and light (`#E8E8E8` on white), as UIKit's inset grouped lists and the Settings app draw them; before iOS 26 and on the Mac they are hairlines, one physical pixel.
- **Android**: no group and no separators (Material 3 lists use spacing), a header in the accent colour.
- **Windows**: each row a card of its own (`SeparateRows`), 4 points apart (`RowSpacing`), with 4-point corners and a 1-point stroke (`BorderColor`), under a bold header in the text colour lined up with the cards, as in Windows Settings.

```xml
<SpinePage x:Class="MyApp.Pages.ConnectionsPage" x:TypeArguments="ConnectionsPageViewModel">
    <SpineForm>
        <SpineSection Header="Connections" Footer="Wi-Fi turns on again tomorrow.">
            <SpineRow Icon="wireless.svg" Title="Wi-Fi" Value="Home"
                      Command="{Binding WiFiCommand}" />
            <SpineRow Icon="bell.svg" Title="Notifications" IsToggled="{Binding Notify}" />
        </SpineSection>
    </SpineForm>
</SpinePage>
```

The section puts a separator between visible rows, never after the last; a row that hides takes its separator with it. Rows can be any view: a separator before a view that is not a `SpineRow` starts at the row padding.

Rows and separators are laid out on whole physical pixels from the top of the group, so every separator covers the same pixel rows whatever the heights of the rows between them (a 52.4-point row would otherwise put the next separator part of a pixel down, where it can be drawn lighter over two pixel rows than the others). A separator carries its colour as its `BackgroundColor` too, so an app's implicit `BoxView` style (the MAUI template's paints every `BoxView` near-black) does not show through. The 16-point trailing inset is iOS's own: iOS 26's Settings and an inset grouped `UITableView` both end their separators 16 points before the group's edge.

On iOS the groups belong on `systemGroupedBackground`, which the section cannot paint. [`SpineForm`](#spineform) paints it; a page that lays its sections out itself binds its `BackgroundColor` to `SpineSection.PageBackgroundLight` and `PageBackgroundDark`, which are that colour on Apple and transparent elsewhere.

### Rows from a list

A section is not a layout, so `BindableLayout` does not work on it. `ItemsSource` and `ItemTemplate` make its rows from a list instead:

```xml
<SpineSection Header="Networks" ItemsSource="{Binding Networks}" ItemCommand="{Binding JoinCommand}">
    <SpineSection.ItemTemplate>
        <DataTemplate x:DataType="Network">
            <SpineRow Icon="wireless.svg" Title="{Binding Name}" Value="{Binding Signal}" />
        </DataTemplate>
    </SpineSection.ItemTemplate>
</SpineSection>
```

```csharp
public ObservableCollection<Network> Networks { get; } = [];

[RelayCommand]
private Task Join(Network network) => ...;
```

- **One row per item**, with the item as its binding context. A `DataTemplateSelector` picks a template per item; a template may give any view, not only a `SpineRow`.
- **The list's changes** move the rows: an `ObservableCollection` (any `INotifyCollectionChanged`) adds, removes, replaces and moves rows one by one, and a reset makes them again. A change raised off the main thread is shown on it. The section listens weakly, so a list that lives longer than the page (in a service) does not keep the page alive.
- **`ItemCommand`** runs with the item when its row is tapped: it becomes the `Command` and `CommandParameter` of a `SpineRow` whose template gives it no command of its own, and `Tap.Command` on any other view. The template then needs no binding back to the page.
- While `ItemsSource` is set the rows are the items': rows written inside the section are replaced. Keep fixed rows in a section of their own.

### Swatches and chips in a section

Content that wraps onto lines (tags) goes in a [`WrapLayout`](layouts.md#wraplayout) (the main package, `Plugin.Maui.Spine.Layouts`), which can be one of a section's rows. Its children keep their own size, side by side, onto a new line when the next one does not fit, and the layout is as tall as its lines. A wrapping `FlexLayout` measures taller than its lines in a section (or any `VerticalStackLayout`) and leaves an empty band under them: 102 points for two lines of 48-point children on an iPhone, where `WrapLayout` is 96.

```xml
<SpineSection Header="Tags">
    <WrapLayout BindableLayout.ItemsSource="{Binding Tags}" Padding="16,10" HorizontalSpacing="6" VerticalSpacing="6">
        <BindableLayout.ItemTemplate>
            <DataTemplate x:DataType="x:String">
                <Border Padding="10,4" StrokeShape="RoundRectangle 12">
                    <Label Text="{Binding .}" />
                </Border>
            </DataTemplate>
        </BindableLayout.ItemTemplate>
    </WrapLayout>
</SpineSection>
```

A choice of colour has a control of its own, [`ColorSwatches`](color-swatches.md): discs that wrap the same way, a ring round the one in use, starting where the rows' titles start.

```xml
<SpineSection Header="Accent">
    <SpineRow Icon="palette.svg" Title="Colour" Command="{Binding PickAnyColorCommand}">
        <SpineRow.Accessory>
            <ColorWell SelectedColor="{Binding Accent}" />
        </SpineRow.Accessory>
    </SpineRow>
    <ColorSwatches ItemsSource="{Binding Swatches}" SelectedColor="{Binding Accent}" />
</SpineSection>
```

`HorizontalSpacing` and `VerticalSpacing` (0 by default) set the gaps; a child's own `Margin` counts as part of its size.

`SpineSectionStyleOptions` (app-wide key `DefaultSpineSectionStyleOptions`) sets the corner radius, `ShowSeparators`, `SeparatorTrailingInset`, `SeparatorThickness` (points, rounded up to whole pixels; `null` = the platform's), the group, separator, header and footer colours and fonts.

| Property | Default | What it sets |
|---|---|---|
| `FontFamily` | The app's default font | Font of the header and the footer |
| `HeaderFontSize`, `HeaderFontAttributes` | 17 bold on iOS 26, 13 regular before (Android and Windows 14 bold; Mac 13, bold from macOS 26) | The header |
| `FooterFontSize` | 13 (Android 14, Windows 12, Mac 11) | The footer |
| `CornerRadius` | 26 on iOS 26, 10 before (Android 0, Windows 4, Mac 14) | Corners of the group, or of each row's card with `SeparateRows` |
| `SeparateRows`, `RowSpacing` | `false`, 4 (Windows `true`) | Each row as a card of its own, `RowSpacing` apart, without separators |
| `ShowSeparators` | `true` (Android `false`) | Separators between the rows |
| `SeparatorTrailingInset` | 16 (Mac 12) | Space between a separator's end and the group's trailing edge |
| `SeparatorThickness` | `null`: 1 point on iOS 26, a hairline elsewhere | Thickness of the separators |
| `TextInset` | 16 (Windows 1, Mac 12) | Space before the header and footer text, from the group's edge. `SpineSection.TextInset="True"` gives it to a view [between sections](#text-between-sections) |
| `BackgroundColor` | The grouped-list fill, `Transparent` on Android | Fill of the group |
| `BorderColor` | `null`, none (a faint stroke on Windows) | A 1-point stroke around the group or each card |
| `SeparatorColor`, `HeaderColor`, `FooterColor` | The platform's separator and secondary label colours; the header in the accent on Android and in the text colour on Windows | Separators, header and footer |

Not yet: hiding the separators next to a pressed row, as UIKit does.

### Text between sections

Text that stands between sections (a page's intro, an "empty" line, a note under a section) starts where the sections' header and footer text starts with `SpineSection.TextInset="True"`:

```xml
<SpineForm>
    <Label Text="{String Sync.Intro}" SpineSection.TextInset="True" />
    <SpineSection Header="{String Sync.Accounts}">
        ...
    </SpineSection>
    <Label Text="{Binding LastSynced}" FontSize="13" TextColor="{DynamicResource SecondaryText}" SpineSection.TextInset="True" />
</SpineForm>
```

It sets the view's left and right margin to the section's text inset: 16 points, 12 on the Mac and 1 on Windows, or the `TextInset` of an app-wide `DefaultSpineSectionStyleOptions`. A hand-written `Margin="16,0"` is the iPhone's number on every platform. The view keeps its own top and bottom margin (`Margin="0,8"` beside the property is fine), and its colour, size and font are its own: the property works on any view, a label with the app's own style included.

In code the number is `SpineSection.DefaultTextInset`. A section that has `StyleOptions` of its own with another `TextInset` is not followed; give such a neighbour the margin by hand.

### Icons and badges

A row's icon is a grey glyph without a badge: the system grey (`#8E8E93`, `IconColor`), 32 points (25 with the Mac idiom, `IconSize`) and half as heavy again as drawn (`IconLineWidthScale`). The chevron has the same grey. Windows draws both in the text colour. A row that names a colour of its own (`IconBackground`) gets the glyph in white on a badge of that colour instead; that is for the few rows that have one, as a named service ([Settings pages](settings-pages.md#icons-and-their-colours)).

App-wide:

| On `DefaultSpineRowStyleOptions` | |
|---|---|
| nothing (the default) | A grey glyph on every row; a badge on a row with an `IconBackground` |
| `IconBadgeColor="#8E8E93"` | A badge in that colour on every row with an icon, Spine's own rows (the purchases section) too; a row's own `IconBackground` still wins |
| `ShowIconBadges="False"` | No badge anywhere, a row's `IconBackground` is not drawn |

The look before #959 (an icon in the accent at 28 points, a fainter and lighter chevron): `IconColor` set to the accent, `IconSize="28"` (24 on Android, 22 on the Mac), `IconLineWidthScale="1" GlyphLineWidthScale="1.6" MenuGlyphLineWidthScale="2"` and `ChevronColor` `#C4C4C7` in light, `#5A5A5F` in dark.

### Styling

Sizes default to each platform's list rows: 52-point rows on iOS 26 as in Settings (44 before) with 17-point titles; the Material 3 list item on Android, 56 dp for one line and 72 dp for two, 16 sp titles; on Windows the Settings card: 69 points, 14 and 12-point text, a 20-point glyph 20 points before the text, secondary text and chevron in Windows' text colours, and the success and caution colours for the status dot. Colours follow the theme: title in the label colour, detail and value in the secondary label colour, icon and chevron in the system grey (the text colour on Windows), as [above](#icons-and-badges). Override on one row or app-wide; colours left unset stay themed (see [Theming](theming.md) for the style-options chain):

```xml
<!-- App.xaml -->
<SpineRowStyleOptions x:Key="DefaultSpineRowStyleOptions" FontFamily="OpenSans-Regular"
                      IconColor="Transparent" MinimumHeight="48" />

<SpineRow Title="Danger zone">
    <SpineRow.StyleOptions>
        <SpineRowStyleOptions TitleColor="#FF3B30" />
    </SpineRow.StyleOptions>
</SpineRow>
```

The row above has the red title and everything else of the app's options: its font, its 48-point height and no icons. A row's own `StyleOptions` says only what is different; every property it leaves at the default comes from the app-wide options, and what those leave comes from the platform's defaults. The one thing a row cannot say is "back to the default" for a property the app-wide options changed: a value equal to the default counts as not set (see [Theming](theming.md#style-options)).

Every property of the two options classes is listed under [Style options](#style-options).

`IconColor="Transparent"` keeps an SVG's own colours.

## SpineForm

The page around the sections: a settings page, a detail page, a form. `SpineForm` is the page's scroll view with what such a page always has:

- **The grouped background** on iOS and Mac Catalyst, in light and dark (`SpineSection.PageBackgroundLight` / `PageBackgroundDark`); nothing on Android and Windows, whose sections sit on the page's own background. A Mac window with a translucent backdrop (`options.Desktop.Backdrop`) keeps its backdrop.
- **The page margin** (`HeaderBarConstants.PagePadding`) inside the scroll view, so the form itself reaches the page's sides and the header bar's scroll edge effect covers the whole width.
- **12 points above the first section and 24 under the last** (`SpineForm.TopSpace`, `BottomSpace`).
- **28 points between sections** (`Spacing`).
- **At most 640 points wide**, centred (`MaximumContentWidth`), so rows do not stretch across a Mac window or an iPad in landscape.

```xml
<SpinePage x:Class="MyApp.Pages.SettingsPage" x:TypeArguments="SettingsPageViewModel">
    <SpineForm>
        <SpineSection Header="{String Settings.Display}">
            ...
        </SpineSection>
        <SpineSection Header="{String Settings.About}">
            ...
        </SpineSection>
    </SpineForm>
</SpinePage>
```

| Property | Default | Description |
|---|---|---|
| `Sections` | | The content property: the sections from the top, and any other view between them (a note, a button). `SpineSection.TextInset="True"` lines a note up with the sections' [header text](#text-between-sections). |
| `Spacing` | `28` | The space between sections. |
| `MaximumContentWidth` | `640` | The widest the content gets; `Infinity` for no limit. |
| `BackgroundColor` | the grouped background | Set it for a colour of your own. |

`SpineForm` is a `ScrollView`: the header bar follows it, it scrolls under the bottom bar and ends 24 points above it (`SafeArea.BottomSpace`, which the form sets itself and keeps above a footer too), and `ScrollToAsync` and `Scrolled` work as on any scroll view. It replaces `ScrollView` + `VerticalStackLayout` with `Padding`, `Margin`, `Spacing` and `MaximumWidthRequest` and the `BackgroundColor` binding on the page.

## Tap.Command

Any view becomes a tap target, the whole of it, with the press feedback of the platform:

```xml
<Border Tap.Command="{Binding OpenCommand}" Tap.CommandParameter="{Binding .}"
        Semantic.Merge="True" StrokeShape="RoundRectangle 14">
    ...
</Border>
```

| Platform | Feedback |
|---|---|
| iOS, Mac Catalyst | A `systemFill` highlight over the view after a short delay (so a scroll does not flash the rows it starts on), flashed on a quick tap; a lighter fill under a hovering pointer |
| Android | The theme's ripple as the view's foreground, bounded to the view |
| Windows | Hover and pressed fills drawn over the view |

The highlight follows a `Border`'s `RoundRectangle` corners. `Tap.HighlightColor` replaces the platform colour; give it some transparency, it is drawn over the content.

- The command runs only while the view is enabled and `CanExecute` is true; `CanExecuteChanged` takes the press away (no ripple, no highlight) and makes a merged element read as dimmed.
- Controls inside the view keep their own touches: tapping a switch in a tappable row flips the switch and does not run the row's command. An inner tap target wins over an outer one.
- A drag that starts on the view scrolls the surrounding `ScrollView` or `CollectionView` as usual.
- The replacement for a `TapGestureRecognizer` on a layout plus `BackgroundColor="Transparent"` to make it hit-testable: the whole bounds are the target.
- `Tap.Executed` is raised, with the view as the sender, after a tap ran the command. Code that has to notice taps on a view with `Tap.Command`, such as a [highlight](highlight.md) that ends when its view is tapped, listens to it instead of adding a gesture recognizer: on Android a second tap handler takes the tap from Tap.

## Semantic.Merge

A merged layout is one element: its children leave the accessibility tree and their texts join, in layout order, into the layout's description.

```xml
<Grid ColumnDefinitions="Auto,*,Auto" Semantic.Merge="True">  <!-- reads "Battery, 82 %" -->
    <Image SvgImageSource.Svg="energy.svg" />
    <Label Grid.Column="1" Text="Battery" />
    <Label Grid.Column="2" Text="82 %" />
</Grid>
```

- The text of each visible child is its own `SemanticProperties.Description` when it has one, else a `Label`'s text. Views without either (images, canvases) are skipped; give them a description to have them read. Text changes, visibility changes and added or removed children update it.
- A `SemanticProperties.Description` set on the layout itself wins over the merged text.
- With `Tap.Command` the element is a button; a `Switch` or `CheckBox` inside makes it a toggle that reports its state (VoiceOver's toggle button, "on"/"off" in the user's language; TalkBack's switch, checked or not).
- Anything else tappable on its own belongs outside a merged layout: its children are not reachable one by one.

`SpineRow` is always merged. The name is `Semantic`, not `Semantics`: `Microsoft.Maui.Semantics` already exists and would make the attached property ambiguous in C# files that import both namespaces.

## Reference

### Style options

`SpineRowStyleOptions`, with the default on iOS first:

| Property | Default | What it sets |
|---|---|---|
| `FontFamily` | The app's default font | Font of the row's text |
| `TitleFontSize`, `ValueFontSize` | 17 (Android 16, Windows 14, Mac 13) | Size of the title and the value |
| `DetailFontSize` | 13 (Android 14, Windows 12, Mac 11) | Size of the detail line |
| `TitleFontAttributes` | `None` | Weight of the title |
| `MinimumHeight` | 52 on iOS 26, 44 before (Android 56, Windows 69, Mac 38) | Height of a row with one line of text |
| `TwoLineMinimumHeight` | 52 on iOS 26, 44 before (Android 72, Windows 69, Mac 44) | Height of a row with a second line |
| `Padding` | `16,8` (Mac `12,6`) | Padding inside the row |
| `Spacing` | 12 (Android 16, Mac 9) | Space before the value, the accessory, the check mark and the chevron |
| `IconSize` | 28 (Android 24, Windows 26, Mac 22) | Size of the icon without a badge |
| `IconPadding` | `null`, the SVG's own margin (Windows 1) | Margin of the SVG inside the icon's square, without a badge |
| `IconLineWidthScale` | `null`, as drawn (Windows 1.25) | Stroke of the icon without a badge |
| `IconSpacing` | 12 (Android 16, Windows 15, Mac 9) | Space between the icon and the text |
| `ShowIconBadges` | `true` (Windows `false`) | Whether `IconBackground` draws a badge behind the icon |
| `IconBadgeSize`, `IconBadgeGlyphSize`, `IconBadgeCornerRadius` | 30, 34, 7 (Android 40, 32, 20; Mac 22, 25, 5) | The badge, the icon on it and the badge's corners |
| `StatusSize` | 22 (Android 24, Mac 17) | Diameter of the `Status` mark |
| `StatusAsDot`, `StatusDotSize` | `false`, 8 (Windows `true`, 7; Mac Catalyst `true`, 8) | The status as a small dot before the detail instead of a mark at the end |
| `ShowSwitchState` | `false` (Windows `true`) | "On" or "Off" before a row's switch |
| `DetailMarquee` | `true` | A detail that does not fit rolls; `false` cuts every row's detail with an ellipsis. A row's own `DetailMarquee` wins |
| `MenuAsDropDown` | `false` (Windows `true`) | A `Menu` row's choice in a combo box |
| `GlyphLineWidthScale` | 1.6 (Windows 2) | Stroke of the chevron and the check mark |
| `MenuGlyphLineWidthScale` | `null`, a quarter heavier than `GlyphLineWidthScale` | Stroke of a `Menu` row's up-and-down chevron |
| `DisabledOpacity` | 0.4 | Opacity of a disabled row's content |
| `TitleColor` | Black, white in dark mode | The title |
| `DetailColor`, `ValueColor` | The secondary label grey | The detail and the value |
| `ChevronColor` | The tertiary label grey (Windows: the title's colour) | The chevron |
| `IconColor` | The accent (Windows: the title's colour) | Tint of the icon; `Transparent` keeps the SVG's own colours |
| `IconBadgeGlyphColor` | White | Tint of the icon on its badge |
| `CheckColor` | The accent | The check mark of a selected row |
| `DestructiveColor` | The system red, the error colour on Android | Title of an `IsDestructive` row |
| `StatusOkColor`, `StatusAttentionColor`, `StatusGlyphColor` | Green, orange, white (Windows: its success and caution colours) | The status mark's fills and the glyph on it |
| `DropDownColor`, `DropDownBorderColor` | Windows' control fill and stroke | The combo box of `MenuAsDropDown` |

## Sample

`samples/MauiSpineSampleApp/Pages/Rows` shows two `SpineSection`s of settings rows (badge icons, detail, value, a switch row and a `Switch` accessory, chevrons, a disabled row, a detail that rolls) on the grouped background, a section of long details (three that roll, one that fits, one cut), menu rows, status marks and a destructive row, a pick-one list, a section made from a list (its options add, remove and move places), slider rows with icons and with words at the ends, colour swatches in a `WrapLayout` with a `ColorWell` row that opens the system's picker, a `WheelTimePicker`, key/value rows, an email and a password `SpineEntryRow`, a card with `Tap.Command` and a merged custom row. Its options switch the badges off, move the value, and turn the rows' `CanExecute` off. The sample's main list (`ContextItem`) is built on `Tap.Command` and `Semantic.Merge`.
