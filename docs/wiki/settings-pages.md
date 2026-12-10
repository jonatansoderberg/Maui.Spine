# Settings pages

How a Spine app's settings page is laid out, so the settings of every app built on Spine read the same: the same order of sections, the same grey icons, the same marks for what works and what needs the user, and a page that opens at once. The pieces are [`SpineSection` and `SpineRow`](rows.md); this page is the convention for putting them together.

## The page

```xml
<SpinePage x:Class="MyApp.Pages.SettingsPage"
           x:TypeArguments="SettingsPageViewModel"
           x:DataType="SettingsPageViewModel">
    <SpineForm>
        <SpineSection Header="{String Settings.Display}" Footer="{String Settings.DisplayFooter}">
            ...
        </SpineSection>
    </SpineForm>
</SpinePage>
```

[`SpineForm`](rows.md#spineform) is the page's scroll view, and it gives every settings page the same frame:

- **The grouped background** (`SpineSection.PageBackgroundLight`/`Dark`) behind the sections. A Mac window with a translucent backdrop keeps its backdrop instead.
- **The page margin** (`HeaderBarConstants.PagePadding`) inside the scroll view, with 12 points above the first section and 24 below the last; the page still scrolls under the bottom bar.
- **28 points between sections.** No `Margin` on a section.
- **At most 640 points wide**, centred, so the rows don't stretch across a Mac window or an iPad in landscape.
- **The title "Settings"** from the app's strings: `[NavigableRegion(Title = "Settings.Title")]`, the key in the attribute (see [Strings](strings.md#titles-in-attributes)).

## Open at once, load after

A tap on the settings button shows the page at once. Nothing slow happens before it is on screen:

- **The view model's constructor and the start of `OnAppearingAsync`** (everything before its first `await`) read only what is already in memory or in `Preferences`. The keychain, `SecureStorage`, the network, a process (`/usr/bin/security`, a CLI), HealthKit's authorisation and a sign-in status come after an `await`, off the main thread where they block.
- **Region pages** run `OnAppearingAsync` without holding the navigation, but its synchronous start still runs before the transition. **Sheets wait for it**: Spine presents a sheet after its `OnAppearingAsync` has completed, so a sheet starts its loads without awaiting them (`_ = RefreshAsync()`, or [`Load`](loading-states.md) with a `TaskState`).
- **Show the last known state first.** Keep what the last check found (in the service, or a static per page) and fill the rows from it in the constructor; update them when the new check is done. A row that waits for its first answer shows its place with the last known or a neutral value (`Value="…"`), not an empty gap that fills in and pushes the rows below it down.
- **No spinner over the page.** A row that is being checked keeps its place; a failure says so in the section's footer or in a line above the first section, not in an alert.

```csharp
public SettingsPageViewModel(AccountService account)
{
    _account = account;
    Email = account.LastKnownEmail;            // in memory: shown with the page
}

public override Task OnAppearingAsync(NavigationDirection direction)
{
    _ = RefreshAsync();                        // keychain and network after the page is up
    return base.OnAppearingAsync(direction);
}

private async Task RefreshAsync()
{
    var (email, hasKey) = await Task.Run(() => (_account.ReadEmail(), _keys.Has("api")), PageLifetime);
    Email = email;
    KeyStatus = hasKey ? SpineRowStatus.Ok : SpineRowStatus.NeedsAttention;
}
```

## Order of sections

From what the app is about to what is about the app, as in the platform's own Settings:

1. **Account**: signing in, the signed-in account and its sign-in methods, signing out (a grey row at the end of the section).
2. **Purchases**, in an app that sells something: `<PurchasesSection />` from `Plugin.Maui.Spine.Purchases`. It has a row per active purchase with what gave it and until when, a row to get each purchase not bought yet, Manage subscription while one runs, and Restore purchases with its result in the footer (see [purchases](purchases.md)).
3. **What the app works with**: the sources, services, devices, people or the place the app's content comes from, one section each when there are several.
4. **Display**: theme, language, units, clock and the app's own display choices.
5. **The system**: notifications, launch at login, Apple Health, motion effects; only the ones the device has.
6. **More**: links to other apps and web pages.
7. **About**: About <app> (a sheet with the app's page), Send feedback and Version (see below).
8. **Delete**: deleting the account or all data, alone in the last section, with a footer that says what goes.

A section has a header when it has more than one row or when its row doesn't say what it is about on its own. A footer explains what a choice does or where something comes from, in one or two sentences; it is not a place for status that changes, except a section's own last-sync or error line.

## Rows

| A row that … | Use |
|---|---|
| opens a page or a sheet | `Command`; the chevron shows by itself |
| switches something on or off | `IsToggled="{Binding …}"`, no `Command`: a tap anywhere flips it |
| picks one of a few options (theme, unit, language) | `Menu` with a `MenuPicker`; the pick is the row's value |
| picks one of many options, or options with explanations | `Command` to a page of `IsSelected` rows |
| picks a colour (an accent) | a row that names the setting, then [`ColorSwatches`](color-swatches.md) under it: one tap to pick, a ring round the one in use. On iOS and the Mac the row has a [`ColorWell`](pickers.md) as its accessory and its command opens the system's picker for any colour (`ColorPicker.IsSupported`); a colour from the picker has no disc and no ring. Where there is no picker the row shows the colour's name as `Value`. A menu shows only names |
| sets a level (volume, brightness, sensitivity) | a [`SpineSliderRow`](rows.md#spinesliderrow) alone in a section whose header names it, its `Command` sending the value when the slider is let go |
| lists what the app found (devices, networks, places) | a section with `ItemsSource` and `ItemCommand` ([rows from a list](rows.md#rows-from-a-list)) |
| shows something that works (a saved key, a linked account) | `Status="Ok"`, `Command` to manage it, no chevron |
| shows something that needs the user (a missing key, an expired sign-in) | `Status="NeedsAttention"`, `Command` to fix it; `ShowChevron="True"` when the fix is a page |
| leaves the app (a web page, another app, mail) | `Command`, the `ExternalLink.svg` icon, or `Mail.svg` for mail |
| deletes, removes or signs out for good | `IsDestructive="True"`, the `Delete.svg` icon, a confirmation before it acts |
| states a fact (the version) | `Title` and `Value`, and a short `Detail` at most |

A long detail rolls rather than being cut, with nothing set. Keep details short enough that few of them do.

## Icons and their colours

Every row of a settings page has an icon, drawn as a plain grey glyph without a badge: the page reads calmer, and the
app's accent is left to its switches and selections. That is how a `SpineRow` draws an icon, so a settings page sets
nothing for it and its rows name no colour:

```xml
<SpineRow Icon="Theme.svg" Title="{String Settings.Theme}" Menu="{Binding ThemeMenu}" />
```

The glyph is the system grey (`#8E8E93`), which reads on both the light and the dark grouped background, a size above
a badge's glyph (32 points on iOS) and half as heavy again as drawn, so it holds its own beside the title. The chevron
has the same grey: the fainter tertiary grey beside a menu row's up-and-down chevron (drawn in the value's colour)
read as a different colour. Windows draws the glyph and the chevron in the text colour, as its Settings.
One of the apps was the first with this style (2026-11-23); it is Spine's default since #959, and an app that set it
itself with a `DefaultSpineRowStyleOptions` can take that resource out.

**A colour is the exception.** A row that names one (`IconBackground`) gets its glyph in white on a badge of that
colour. On a settings page that is for:

- **A named third-party service's own row**, in the service's own colour, with its logo or icon: Apple Health, a
  data source, an AI provider.
- Nothing else. A colour is never decoration, and it does not say what kind of setting a row is: until #959 every
  row named one of six colours by kind (grey, blue, purple, pink, indigo, teal), drawn only where an app had
  badges on.

Green, orange and red never mark a row's icon:

- **Green** and **orange** are the [`Status`](rows.md#status-menus-and-destructive-rows) marks: green works, orange needs the user.
- **Red** is the title of a row with `IsDestructive`, and only of those.

An app that wants badges on every row sets one colour for them, `IconBadgeColor`, on its
`DefaultSpineRowStyleOptions`; an app that wants none at all, not even on a row with a colour, sets
`ShowIconBadges="False"` there (see [Rows](rows.md#icons-and-badges)).

Glyphs come from `Plugin.Maui.Spine.Svg.Icons`: `Delete.svg` for deleting and removing (never `Trashcan.svg`), `SignOut.svg` for signing out, `ExternalLink.svg` for a web page, `Mail.svg` for feedback, `Info.svg` for About, `Tag.svg` for the version, `Theme.svg` for the theme, `Globe.svg` for the language, `Key.svg` for a key, `User.svg` for an account, `Reload.svg` for fetching now (`Refresh.svg` is a sync symbol).

## Language

An app with more than one language has a Language row in the Display section, under the theme: a `Menu` row with
"Same as the system" first, then each language under its own name ("English", "Svenska"), which is not translated.

[`LanguageRow`](settings-package.md#languagerow) of `Plugin.Maui.Spine.Settings` is that row, with nothing in the view model, and [`ThemeRow`](settings-package.md#themerow) is the theme row above it:

```xml
<ThemeRow />
<LanguageRow Languages="en,sv" />
```

Written by hand it is a `Menu` row and a picker:

```xml
<SpineRow Icon="Globe.svg" Title="{String Settings.Language}" Menu="{Binding LanguageMenu}" />
```

```csharp
_languagePicker = new MenuPicker(PickLanguageCommand) { new MenuAction("") { CommandParameter = "" } };
foreach (var language in new[] { "en", "sv" })
{
    var culture = CultureInfo.GetCultureInfo(language);
    _languagePicker.Add(new MenuAction(culture.TextInfo.ToTitleCase(culture.NativeName)) { CommandParameter = language });
}
LanguageMenu = [_languagePicker];

[RelayCommand]
private void PickLanguage(string language) =>
    _strings.Language = language.Length == 0 ? null : CultureInfo.GetCultureInfo(language);
```

`ISpineStrings.Language` is the choice, `null` for the system's language; Spine stores it and applies it at the next
start ([Strings](strings.md#language)), so the app keeps no preference of its own. The checked item is the one for
`_strings.Language`, the first when it is `null`; set the first item's title from the strings each time the page
shows, so that it follows the language.

## About

The last section but the delete section, with the header "About". It always has the same three rows, in this order. [`AboutSection`](settings-package.md#aboutsection) of `Plugin.Maui.Spine.Settings` draws the section with the About row, its sheet and the Version row, and takes the app's own rows between them:

```xml
<AboutSection>
    <SpineRow Icon="Mail.svg" Title="{String Settings.Feedback}" Command="{Binding SendFeedbackCommand}" />
</AboutSection>
```

Written by hand:

```xml
<SpineSection Header="{String Settings.About}">
    <SpineRow Icon="Info.svg" Title="{String Settings.AboutApp}"
              Command="{Binding OpenAboutCommand}" />
    <SpineRow Icon="Mail.svg" Title="{String Settings.Feedback}"
              Command="{Binding SendFeedbackCommand}" />
    <SpineRow Icon="Tag.svg" Title="{String Settings.Version}"
              Value="{Binding Version}" Detail="{Binding BuildDate}" />
</SpineSection>
```

- **About <app>** opens a sheet with the app's own page: what the app does, what is important to know (a medical or financial disclaimer, unofficial data sources), privacy, sources, licences and how to reach the developer. The text is a markdown file in the app (`Resources/Raw/about.md`, and `about.sv.md` beside it for each further language), drawn with [`MarkdownView`](markdown.md) in a scrolling sheet: `[NavigableSheet(AllowedDetents = [SheetDetent.Expanded, SheetDetent.FullScreen])]`, closed with the sheet's own close button and no Done action. The sheet loads the file after it is up (a sheet waits for `OnAppearingAsync`), and links in it open with `Launcher`. Licences and sources live there, not in footers.
- **Send feedback** opens a mail to the developer with the app's name and version as the subject, through `Email.Default.ComposeAsync`, or a `mailto:` link when Mail isn't set up.
- **Version** shows the version and the build id as the value, `0.261031.412 (437245)`, and the day of the build as the detail, `31 Oct 2026` (`31 okt 2026` in Swedish), in the app's language. Leave out the time: beside the version a time does not fit on a phone, and the detail is cut off or scrolls.

A footer under the section is only for what must be seen without opening the sheet, such as "not a medical device".

### Version and build number

The version is `major.yyMMdd.revision` with the build id beside it, set by the build from the date and git; [Versioning](versioning.md) has the scheme, which an app gets by referencing `Plugin.Maui.Spine.Versioning`. The build id, the minutes since 1 January 2026 UTC, is new for every build: it is the app's `ApplicationVersion` (`CFBundleVersion`, Android's `versionCode`), `AppInfo.Current.BuildString` at run time.

```csharp
using Plugin.Maui.Spine.Versioning;

public string Version => SpineAppInfo.Version;
```

The settings page turns the build id back into the day of the build, so no second value is stamped into the build:

```csharp
public string BuildDate => SpineAppInfo.BuildDateText(_strings.Culture);
```

A release build can pin the build id with `-p:BuildId=<n>`. The widget and notification service extensions carry the app's version and build id.

## Sample

[The reference app](reference-app.md#the-settings-page) has the smallest page that follows this convention, with its three files in full: appearance, language and the version. It is in the Showcase under **Reference app**.

The Showcase's own settings page (`ShowcaseSettingsPage`, the gear on its start page) has a Display section with the appearance and the language as menu rows (`ThemeRow` and `LanguageRow`), an `AboutSection`, an Accent section with an Accent row whose `ColorWell` opens the system's picker on iOS and the Mac (elsewhere the row shows the accent's name) over the accents as `ColorSwatches`, and the About section: an About sheet from `Resources/Raw/about.md` (`about.sv.md` in Swedish), feedback as an issue on GitHub (the Showcase is open source, so it has no mail address to write to) and the version with the day of its build. Its texts are `Settings.*` keys in `Resources/Strings/strings.xml` and `strings.sv.xml`, the page's title included. Its **Rows** page has a section of menu rows, status marks and a destructive row.
