# The settings package

`Plugin.Maui.Spine.Settings` has the parts every settings page repeats, so an app writes its settings page from what is its own. It follows [Settings pages](settings-pages.md) and looks as the rows written by hand do.

| Part | Is |
|---|---|
| `ThemeRow` | The Appearance row: a menu with System, Light and Dark that sets the app's theme through `IThemeService` |
| `LanguageRow` | The Language row: a menu with "Same as the system" first, then each language under its own name |
| `AboutSection` | The About section: the row "About <app>" that opens the About sheet, the app's own rows, and the Version row |
| `AboutSheet` | The About sheet: the app's `about.md` as markdown |

## Platforms

iOS, Android, Mac Catalyst and Windows. The parts are [rows](rows.md) and a [sheet](sheets.md), and look as those do on each platform. Seen on iOS and Android; built for Mac Catalyst and Windows, not looked at there yet.

## Setup

Reference the package. `UseSpine()` registers it, and its XAML namespace is in the app's global one, so nothing is added to `MauiProgram` or to a page's `xmlns`. It brings the main package, `.Common`, `.Controls.Rows`, `.Controls.Markdown` and `.Versioning`.

```xml
<PackageReference Include="Plugin.Maui.Spine.Settings" Version="…" />
```

## The page

```xml
<SpineForm>
    <SpineSection Header="{String Settings.Display}">
        <ThemeRow />
        <LanguageRow Languages="en,sv" />
    </SpineSection>

    <AboutSection>
        <SpineRow Icon="Mail.svg" Title="{String Settings.Feedback}" Command="{Binding SendFeedbackCommand}" />
    </AboutSection>
</SpineForm>
```

The view model needs nothing for these rows: the theme service and the string store remember the choices, and the rows follow them, also when they change somewhere else.

### `ThemeRow`

A `SpineRow` with its icon, title ("Appearance") and menu filled in. The pick goes to `IThemeService.Current`, which stores it and applies it at the next start. Every other `SpineRow` property works; an `Icon` or `Title` the app sets wins.

### `LanguageRow`

| Property | Type | Is |
|---|---|---|
| `Languages` | `string?` | The languages the app has a strings document for, as language codes separated by commas: `"en,sv"` |

"Same as the system" is first and sets `ISpineStrings.Language` to `null`, which forgets the stored choice; a language sets it to that culture ([Strings](strings.md#language)). Each language is listed under its own name ("English", "Svenska"), which is not translated. An app with one language leaves the row out.

### `AboutSection`

The rows between its tags are the app's own, and go between the About row and the Version row: Send feedback, Rate the app. With none it has the two rows.

- **About <app>** opens `AboutSheet`. The name is the app's display name (`AppInfo.Current.Name`); `UseSpineSettings(o => o.AppName = "…")` gives another.
- **Version** shows the version and the build id as its value, `0.261031.412 (437245)`, and the day of the build as its detail, in the app's language. Both come from [`Plugin.Maui.Spine.Versioning`](versioning.md): the app references that package too for its build to set the version (the settings package only reads it).

### `AboutSheet`

The sheet reads `about.md` from the app package (`Resources/Raw/about.md`), or `about.<language>.md` when the app has one for the language in use (`about.sv.md`), and shows it with [`MarkdownView`](markdown.md) in a scrolling sheet at the `Expanded` and `FullScreen` detents, closed with the sheet's own close button. Its title is "About <app>" in the app's language. The file is read after the sheet is up, and again when the language changes.

`UseSpineSettings(o => o.AboutFile = "info")` reads `info.md` and `info.<language>.md` instead. An app can open the sheet from somewhere else: `navigation.NavigateToAsync<AboutSheet>()`.

## Text

The package's text is in English and Swedish under the keys `Spine.Settings.*` (`About`, `AboutApp`, `Version`, `Appearance`, `Theme.System`, `Theme.Light`, `Theme.Dark`, `Language`, `Language.System`). An app's own string with one of those keys wins, which is also how an app adds a language.

## Reference

### Options

`UseSpine()` has registered the package, so a call of the app's own is only for options, before or after `UseSpine()`:

```csharp
builder.UseSpine().UseSpineSettings(options => options.AppName = "My App");
```

| `SpineSettingsOptions` | Default | Is |
|---|---|---|
| `AppName` | `null`: the app's display name | The name in "About <app>" |
| `AboutFile` | `"about"` | The About text's file name without `.md` |

## Limits

### What stays the app's

The Display section's header, the accent row ([`ColorSwatches`](color-swatches.md)), a notifications row, an account section, Send feedback and the delete section: they differ between apps. [Settings pages](settings-pages.md) says how each is written.
