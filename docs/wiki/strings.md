# Strings

`ISpineStrings` is one store for the app's user-facing text and for the text Spine's own
controls show. The app and the framework read it the same way, and the app overrides any key a
control uses by defining that key itself.

## Platforms

iOS, Android, Mac Catalyst and Windows, the same on all four.

## Documents

The default source is XML, one document per culture, embedded in the app:

```xml
<!-- Resources/Strings/strings.sv.xml -->
<strings culture="sv">
  <s key="Home.Greeting">Hej {0}!</s>
  <s key="Events.Count.one">{0} tävling</s>
  <s key="Events.Count.other">{0} tävlingar</s>
  <s key="Spine.Header.Back">Tillbaka</s>   <!-- overrides Spine's own text for this key -->
</strings>
```

The documents in `Resources/Strings/` are embedded by Spine's package; the project file needs no entry for them.
Documents in another folder, or in a class library, are embedded by the project itself:

```xml
<ItemGroup>
  <EmbeddedResource Include="Texts\*.xml" WithCulture="false" />
</ItemGroup>
```

`WithCulture="false"` matters there: without it MSBuild reads the `.sv.` in `strings.sv.xml` as a culture
and moves the file into a satellite assembly, where Spine does not look. `<SpineEmbedStrings>false</SpineEmbedStrings>`
turns the automatic embedding off.

`strings.xml` is the neutral document, `strings.<culture>.xml` a culture's, anywhere in the
assembly's folders. An assembly may hold several documents of one culture, for example a `strings.xml` in each
feature's folder; they are read as one, and a key should be in one of them only. Spine finds them in every assembly
given to `options.AddAssembly`. Keys are
dotted: Spine's own keys start with `Spine.` (`Spine.Header.*`, `Spine.Calendar.*`); the app owns
the rest.

## Reading

In XAML, `{String}` resolves a key and re-resolves when the culture changes:

```xml
<Label Text="{String Home.Greeting, Args={Binding UserName}}" />
<Label Text="{String Events.Count, Count={Binding Total}}" />
<Button Text="{String Home.Refresh}" />
```

`Args`, `Arg1` and `Arg2` bind `{0}` to `{2}`; `Count` picks the plural form and is `{0}`.

In C#, inject `ISpineStrings` (`using Plugin.Maui.Spine.Common;`), or read `SpineStrings.Current` in a control that is built before
dependency injection is reachable:

```csharp
var title = _strings["Home.Title"];
var greeting = _strings.Get("Home.Greeting", user.Name);
var count = _strings.Get("Events.Count", events.Count);   // Events.Count.one / .zero / .other
```

The plural forms are `key.one` for one, `key.zero` for none when that key exists, otherwise
`key.other`. A single `int` argument always selects the plural form: pass a number that is not a count as
text (`_strings.Get("Battery.Level", level.ToString())`).

## Titles in attributes

An attribute's text is fixed when the app is compiled, so it cannot read the store. Give it the key instead: a text
that is a key in the store is looked up when it is shown, and again when the culture changes. A text that is not a
key is shown as written, so an app in one language writes its titles in the attributes as before.

```csharp
[NavigableRegion(Title = "Settings.Title")]
public partial class SettingsPage { … }

[NavigableTab(Title = "Home.Title", TabTitle = "Tabs.Home", Icon = "house.svg")]
public partial class HomePage { … }

[PageAction("Common.Save", Role = PageActionRole.Confirm)]
[RelayCommand]
private Task SaveAsync() { … }
```

| Attribute text | Looked up |
|---|---|
| `Title` of `[NavigableRegion]`, `[NavigableSheet]`, `[NavigableTab]`, `[NavigableLightbox]` | When Spine prepares the page, and on a culture change while the title is still the one the key gave |
| `TabTitle` of `[NavigableTab]` | When the tab bar is built, and on a culture change |
| The text of `[PageAction]` (and so its screen-reader description) | When the page's actions are created, and on a culture change |
| `Title` and `Description` of `[Searchable]` | When the search index is synchronised |
| `SpineShortcut.Title` | When the menu is built, and on a culture change |

A page whose title is not fixed (a person's name, a document) leaves `Title` out of the attribute and sets it in the
view model: Spine applies an attribute's title only when it has one, so the view model's own title stays.

```csharp
[NavigableSheet]
public partial class PersonPage { … }

public partial class PersonPageViewModel : ViewModelBase
{
    public PersonPageViewModel(Person person) => Title = person.Name;
}
```

## Language

The store follows the system until the user chooses a language: `Culture` starts as
`CultureInfo.CurrentUICulture` and `Language` is `null`. Setting `Language` switches at runtime: every
`{String}` re-evaluates, `Changed` is raised, and views tracked through `SpineTheme.Track` repaint,
so a code-drawn control repaints for a language switch through the same path as for a theme switch.

```csharp
_strings.Language = CultureInfo.GetCultureInfo("sv");   // Swedish from now on, and at the next start
_strings.Language = null;                               // the system's language again
```

The choice is stored in `Preferences` and applied again at the next start, as the theme service does with the
theme; `null` removes it. Turn storing off with `options.Strings.Persist = false`.

| Member | Is |
|---|---|
| `Language` | What the user chose, or `null` while the app follows the system. What a settings row shows and sets |
| `Culture` | What text is resolved in: `Language`, or the system's. Setting it to another culture is the same as setting `Language` |

A Language row for a settings page is in [Settings pages](settings-pages.md#language).

## Other sources

- `ResxStringProvider(MyResources.ResourceManager)` reads an existing `.resx`, so an app keeps
  what it has: `options.Strings.AddProvider(new ResxStringProvider(AppResources.ResourceManager))`.
- `XmlStringProvider` takes documents from anywhere: `.Add("sv", () => File.OpenRead(path))`.
- `IStringProvider` is one method, `Load(CultureInfo)`, returning the key/value pairs for exactly
  that culture or `null`. A database or a remote file fits; call `SpineStrings.Current.Reload()`
  when its content changed.

## Spine's own text

Every key Spine ships starts with `Spine.`, followed by the package's area (`Spine.Header.Back`,
`Spine.Calendar.Today`, `Spine.DataGrid.Empty`), so an app's own keys never collide with them.

`Plugin.Maui.Spine` ships the `Spine.Header.*`, `Spine.Tray.*`, `Spine.State.*`, `Spine.Lightbox.*`, `Spine.Reorder.*`,
`Spine.ContextMenu.*` and `Spine.CodeField.*` keys in English and Swedish
(`src/Plugin.Maui.Spine/Resources/Strings/strings.xml` is the list to translate). `Spine.Header.Back`, `Close`, `Done` and
`Cancel` are read for the screen-reader descriptions of the back and close buttons and of a page action
with a `Confirm` or `Cancel` role and no text of its own; `Spine.Tray.Quit` is the last item of the menu-bar or tray
menu. A control package ships its defaults the same
way and registers them with `SpineStrings.Current.AddDefaults(...)` from the control's static constructor, the first time one is created (this does not raise `Changed`); the
app's own documents always win. Each package's keys are under [Keys by package](#keys-by-package).

## Background

### Resolution and fallback

Providers are asked in order: the ones added with `options.Strings.AddProvider`, then the embedded
documents of the registered assemblies, then each Spine package's defaults. For every provider the
culture chain is walked (`sv-SE`, then `sv`, then the neutral document) before the next provider is
asked, so an app's neutral text for a key still beats a package's translation of it. Resolved values
are cached per culture; a cached lookup allocates nothing.

A key no provider has resolves to the key itself, so it is visible on screen, and is reported once
through `Missing` and the debug output.

## Reference

### Keys by package

| Package | Keys |
|---|---|
| `Plugin.Maui.Spine` | `Spine.Header.*`, `Spine.Tray.*`, `Spine.State.*`, `Spine.Lightbox.*`, `Spine.Reorder.*`, `Spine.ContextMenu.*`, `Spine.CodeField.*` |
| `.Authentication` | `Spine.Authentication.*` |
| `.Biometrics`, `.Biometrics.Core` | `Spine.Biometrics.*` |
| `.Controls.Calendar` | `Spine.Calendar.*` |
| `.Controls.Charts` | `Spine.Charts.*` |
| `.Controls.Chat` | `Spine.Chat.*` |
| `.Controls.DataGrid` | `Spine.DataGrid.*` |
| `.Controls.Highlight` | `Spine.Highlight.*` |
| `.Controls.Markdown` | `Spine.Markdown.*` |
| `.Controls.Rows` | `Spine.Row.*` |
| `.Controls.Shimmer` | `Spine.Shimmer.*` |
| `.Purchases` | `Spine.Purchases.*` |
| `.Scanner` | `Spine.Scanner.*` |
