# The reference app

Four pages and a tab choice written the way an app writes them: a fetched list, a detail page, a form in a sheet and a
settings page. Nothing in them belongs to the Showcase. Copy a page, rename it, and change what it shows.

The files live in [`templates/spine-app`](../../templates/spine-app), and they are three things at once: the app that
`dotnet new spine-app -n MyApp` creates ([Getting started](getting-started.md)), pages the Showcase compiles as they
are and shows under **Reference app** on its start page, and every listing on this page (see
[How this page stays right](#how-this-page-stays-right)).

| Page | Shows |
|---|---|
| [`NotesPage`](#the-list) | A list fetched when the page appears: `Load` and `TaskState` in the view model, `StateView` around the list, rows inside the page margin, two page actions in the header |
| [`NotePage`](#the-detail-page) | A page opened with a parameter, the text styles, the button styles by role, a confirm dialog before a delete |
| [`EditNoteSheet`](#the-form-in-a-sheet) | A sheet that takes a parameter and returns a result, `SpineForm` / `SpineSection` / rows, Save and Cancel as page actions, a question before typed text is thrown away |
| [`SettingsPage`](#the-settings-page) | Appearance and language as menu rows, the version from the build |
| [Tabs](#tabs) | The same two root pages as tabs |
| [A custom transition](#a-custom-transition) | A fade in place of the slide, in two methods |

Each page is the three files of the [page pattern](page-pattern.md): the code-behind with the navigation attribute, the
view, and the view model. None of them needs an entry in the project file or a line in `MauiProgram`: Spine finds pages
by their attribute.

Every title a user reads is a key in the app's [strings document](strings.md): attribute titles
(`[NavigableRegion(Title = "Notes.Title")]`, `[PageAction("Notes.Add")]`) are looked up there, a view reads one with
`{String Notes.Empty}` and a view model with `strings["Note.Delete.Title"]`.

## The list

`NotesPage.cs`: the attribute makes the page navigable and gives it its title.

<!-- file: templates/spine-app/Pages/NotesPage.cs -->
```csharp
namespace MyApp.Pages;

[NavigableRegion(Title = "Notes.Title")]
public partial class NotesPage { public NotesPage() => InitializeComponent(); }
```
<!-- /file -->

`NotesPage.View.xaml`: `StateView` shows a spinner while the list loads, the error with a retry button if loading
fails, and `EmptyText` for an empty list ([Loading states](loading-states.md)). The `CollectionView` reaches the page's
sides and lays its rows out inside the page margin (`SafeArea.PageMargin`), so the header bar's scroll edge covers the
page's full width ([Regions](regions.md)). The colours are [design tokens](design-tokens.md), the text styles those of
[Typography](typography.md); both follow light and dark.

<!-- file: templates/spine-app/Pages/NotesPage.View.xaml -->
```xml
<SpinePage
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:Class="MyApp.Pages.NotesPage"
    x:TypeArguments="NotesPageViewModel"
    x:DataType="NotesPageViewModel"
    BackgroundColor="{DynamicResource GroupedBackground}">

    <!-- A spinner while the list loads, the error with Try again if it fails, the empty text for no notes. -->
    <StateView State="{Binding Notes}" EmptyText="{String Notes.Empty}">
        <!-- The list reaches the page's sides; its rows are laid out inside the page margin. -->
        <CollectionView ItemsSource="{Binding Notes.Value}" SafeArea.PageMargin="True">
            <CollectionView.ItemsLayout>
                <LinearItemsLayout Orientation="Vertical" ItemSpacing="8" />
            </CollectionView.ItemsLayout>
            <CollectionView.ItemTemplate>
                <DataTemplate x:DataType="Note">
                    <Border Tap.Command="{PageCommand Open}" Tap.CommandParameter="{Binding .}"
                            Semantic.Merge="True"
                            BackgroundColor="{DynamicResource RaisedSurface}"
                            StrokeThickness="0" StrokeShape="RoundRectangle 14" Padding="16,12">
                        <VerticalStackLayout Spacing="2">
                            <Label Text="{Binding Title}" Style="{StaticResource HeadlineLabel}"
                                   LineBreakMode="TailTruncation" />
                            <Label Text="{Binding Text}" Style="{StaticResource FootnoteLabel}"
                                   TextColor="{DynamicResource SecondaryText}" MaxLines="2"
                                   LineBreakMode="TailTruncation" />
                        </VerticalStackLayout>
                    </Border>
                </DataTemplate>
            </CollectionView.ItemTemplate>
        </CollectionView>
    </StateView>

</SpinePage>
```
<!-- /file -->

`NotesPage.ViewModel.cs`: `Load` starts when the page appears and is cancelled when it is left. The two
[page actions](page-actions.md) become buttons in the header bar.

<!-- file: templates/spine-app/Pages/NotesPage.ViewModel.cs -->
```csharp
using MyApp.Services;

namespace MyApp.Pages;

public partial class NotesPageViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;

    public NotesPageViewModel(INavigationService navigation, NoteStore store)
    {
        _navigation = navigation;

        // Runs when the page appears and is cancelled when the page is left. StateView shows where it is.
        Notes = Load(store.GetAllAsync, isEmpty: notes => notes.Count == 0);
    }

    public TaskState<IReadOnlyList<Note>> Notes { get; }

    // Back from a note: it may have been changed or deleted.
    public override Task OnAppearingAsync(NavigationDirection navigationDirection) =>
        navigationDirection == NavigationDirection.Back ? Notes.LoadAsync() : Task.CompletedTask;

    [RelayCommand]
    private Task Open(Note note) => _navigation.NavigateToAsync<NotePage, Note>(note);

    [PageAction("Notes.Add", Icon = "Plus.svg")]
    [RelayCommand]
    private async Task Add()
    {
        var result = await _navigation.NavigateToWithResultAsync<EditNoteSheet, Note>();

        if (result.IsSuccess)
            await Notes.LoadAsync();
    }

    [PageAction("Settings.Title", Icon = "Settings.svg", Order = -1)]
    [RelayCommand]
    private Task OpenSettings() => _navigation.NavigateToAsync<SettingsPage>();
}
```
<!-- /file -->

## The detail page

`NotePage.cs`: `INavigableWithParameter<Note>` is what lets `NavigateToAsync<NotePage, Note>(note)` compile
([Navigation parameters](navigation-parameters.md)).

<!-- file: templates/spine-app/Pages/NotePage.cs -->
```csharp
using MyApp.Services;

namespace MyApp.Pages;

// No title here: it is the note's, set by the view model.
[NavigableRegion]
public partial class NotePage : INavigableWithParameter<Note> { public NotePage() => InitializeComponent(); }
```
<!-- /file -->

`NotePage.View.xaml`: a `ScrollView` whose content has the page margin at the sides (`PagePadding`). The buttons take
their look from their role: `PrimaryButton` for the one thing the page is for, `DestructiveButton` for the delete
([Buttons](buttons.md)).

<!-- file: templates/spine-app/Pages/NotePage.View.xaml -->
```xml
<SpinePage
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:Class="MyApp.Pages.NotePage"
    x:TypeArguments="NotePageViewModel"
    x:DataType="NotePageViewModel">

    <ScrollView>
        <!-- The page margin at the sides and a top of the page's own. Spine keeps 24 points after the last line. -->
        <VerticalStackLayout Padding="{PagePadding Top=12}" Spacing="12">
            <Label Text="{Binding Changed}" Style="{StaticResource FootnoteLabel}"
                   TextColor="{DynamicResource SecondaryText}" />
            <Label Text="{Binding Note.Text}" Style="{StaticResource BodyLabel}" />

            <Button Text="{String Note.Edit}" Style="{StaticResource PrimaryButton}"
                    Command="{Binding EditCommand}" Margin="0,12,0,0" />
            <Button Text="{String Note.Delete}" Style="{StaticResource DestructiveButton}"
                    Command="{Binding DeleteCommand}" />
        </VerticalStackLayout>
    </ScrollView>

</SpinePage>
```
<!-- /file -->

`NotePage.ViewModel.cs`: dialogs are on `INavigationService` (`ShowAlertAsync`, `ShowConfirmAsync`,
`ShowPromptAsync`), and so is going back.

<!-- file: templates/spine-app/Pages/NotePage.ViewModel.cs -->
```csharp
using MyApp.Services;
using Plugin.Maui.Spine.Common;

namespace MyApp.Pages;

public partial class NotePageViewModel(INavigationService _navigation, NoteStore _store, ISpineStrings _strings)
    : ViewModelBase, IReceivesNavigationParameter<Note>
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Changed))]
    public partial Note? Note { get; set; }

    public string Changed => Note?.Changed.ToLocalTime().ToString("f", _strings.Culture) ?? "";

    // Before the page appears, with what the list handed over.
    public Task OnNavigationParameterAsync(Note note)
    {
        Note = note;
        Title = note.Title;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task Edit()
    {
        var result = await _navigation.NavigateToWithResultAsync<EditNoteSheet, Note, Note>(Note!);

        if (result is { IsSuccess: true, Value: { } saved })
            await OnNavigationParameterAsync(saved);
    }

    [RelayCommand]
    private async Task Delete()
    {
        var confirmed = await _navigation.ShowConfirmAsync(
            _strings["Note.Delete.Title"], _strings["Note.Delete.Message"],
            confirmText: _strings["Note.Delete"], isDestructive: true);

        if (!confirmed)
            return;

        await _store.DeleteAsync(Note!.Id);
        await _navigation.BackAsync();
    }
}
```
<!-- /file -->

## The form in a sheet

`EditNoteSheet.cs`: a sheet with a parameter and a result ([Sheets](sheets.md),
[Navigation results](navigation-results.md)). The list opens it without a note, the detail page with one.

<!-- file: templates/spine-app/Pages/EditNoteSheet.cs -->
```csharp
using MyApp.Services;

namespace MyApp.Pages;

// Opened with a note to edit it, without one to write a new one. Either way the saved note is the result.
[NavigableSheet(AllowedDetents = [SheetDetent.Expanded])]
public partial class EditNoteSheet : INavigableWithParameter<Note>, INavigableWithResult<Note>
{
    public EditNoteSheet() => InitializeComponent();
}
```
<!-- /file -->

`EditNoteSheet.View.xaml`: a form is `SpineForm` with sections of rows ([Rows](rows.md)). The form scrolls, keeps the
page margin and moves out of the keyboard's way by itself.

<!-- file: templates/spine-app/Pages/EditNoteSheet.View.xaml -->
```xml
<SpinePage
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:Class="MyApp.Pages.EditNoteSheet"
    x:TypeArguments="EditNoteSheetViewModel"
    x:DataType="EditNoteSheetViewModel">

    <!-- Save and Cancel are page actions in the sheet's header, declared on the view model's commands. -->
    <SpineForm>
        <SpineSection>
            <SpineEntryRow Text="{Binding NoteTitle}" Placeholder="{String EditNote.TitlePlaceholder}" />
            <SpineEntryRow Text="{Binding Text}" Placeholder="{String EditNote.TextPlaceholder}" />
        </SpineSection>

        <SpineSection Footer="{String EditNote.Pinned.Footer}">
            <SpineRow Icon="Pin.svg" Title="{String EditNote.Pinned}">
                <SpineRow.Accessory>
                    <Switch IsToggled="{Binding IsPinned}" />
                </SpineRow.Accessory>
            </SpineRow>
        </SpineSection>
    </SpineForm>

</SpinePage>
```
<!-- /file -->

`EditNoteSheet.ViewModel.cs`: the `Confirm` and `Cancel` roles place the two actions at the ends of the sheet's header
and give them their symbols. `OnCloseRequestedAsync` is asked before the sheet closes without a result, by Cancel or by
a swipe down.

<!-- file: templates/spine-app/Pages/EditNoteSheet.ViewModel.cs -->
```csharp
using MyApp.Services;
using Plugin.Maui.Spine.Common;

namespace MyApp.Pages;

public partial class EditNoteSheetViewModel : ViewModelBase, IReceivesNavigationParameter<Note>
{
    private readonly INavigationService _navigation;
    private readonly NoteStore _store;
    private readonly ISpineStrings _strings;
    private Note? _note;

    public EditNoteSheetViewModel(INavigationService navigation, NoteStore store, ISpineStrings strings)
    {
        _navigation = navigation;
        _store = store;
        _strings = strings;
        Title = strings["EditNote.New"];
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string NoteTitle { get; set; } = "";

    [ObservableProperty]
    public partial string Text { get; set; } = "";

    [ObservableProperty]
    public partial bool IsPinned { get; set; }

    public Task OnNavigationParameterAsync(Note note)
    {
        _note = note;
        Title = _strings["EditNote.Edit"];
        (NoteTitle, Text, IsPinned) = (note.Title, note.Text, note.IsPinned);
        return Task.CompletedTask;
    }

    private bool CanSave => !string.IsNullOrWhiteSpace(NoteTitle);

    private bool IsChanged =>
        (NoteTitle, Text, IsPinned) != (_note?.Title ?? "", _note?.Text ?? "", _note?.IsPinned ?? false);

    // A checkmark at the trailing end of the sheet's header; dimmed until there is a title.
    [PageAction("Common.Save", Role = PageActionRole.Confirm)]
    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task Save()
    {
        _note = new Note(_note?.Id ?? Guid.NewGuid(), NoteTitle.Trim(), Text.Trim(), IsPinned, DateTimeOffset.Now);
        (NoteTitle, Text) = (_note.Title, _note.Text);

        await _store.SaveAsync(_note);
        await _navigation.ReturnAsync(_note);
    }

    // An X at the leading end.
    [PageAction("Common.Cancel", Role = PageActionRole.Cancel)]
    [RelayCommand]
    private Task Cancel() => _navigation.BackAsync();

    // Asked before the sheet closes, by Cancel or by a swipe down: something typed is not thrown away unasked.
    public override async Task<bool> OnCloseRequestedAsync() =>
        !IsChanged || await _navigation.ShowConfirmAsync(
            _strings["EditNote.Discard.Title"], confirmText: _strings["EditNote.Discard"], isDestructive: true);
}
```
<!-- /file -->

## The settings page

The smallest page that follows [Settings pages](settings-pages.md): what the app looks like first, About last, grey
icons, a menu row for a choice among a few.

<!-- file: templates/spine-app/Pages/SettingsPage.cs -->
```csharp
namespace MyApp.Pages;

[NavigableRegion(Title = "Settings.Title")]
public partial class SettingsPage { public SettingsPage() => InitializeComponent(); }
```
<!-- /file -->

<!-- file: templates/spine-app/Pages/SettingsPage.View.xaml -->
```xml
<SpinePage
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:Class="MyApp.Pages.SettingsPage"
    x:TypeArguments="SettingsPageViewModel"
    x:DataType="SettingsPageViewModel">

    <SpineForm>
        <SpineSection Header="{String Settings.Display}">
            <SpineRow Icon="Theme.svg" Title="{String Settings.Appearance}" Menu="{Binding ThemeMenu}" />
            <SpineRow Icon="Globe.svg" Title="{String Settings.Language}" Menu="{Binding LanguageMenu}" />
        </SpineSection>

        <SpineSection Header="{String Settings.About}">
            <SpineRow Icon="Tag.svg" Title="{String Settings.Version}"
                      Value="{Binding Version}" Detail="{Binding BuildDate}" />
        </SpineSection>
    </SpineForm>

</SpinePage>
```
<!-- /file -->

`SettingsPage.ViewModel.cs`: the theme service and the string store remember the choice themselves; the page only
shows it. The version comes from [`Plugin.Maui.Spine.Versioning`](versioning.md).

<!-- file: templates/spine-app/Pages/SettingsPage.ViewModel.cs -->
```csharp
using System.Globalization;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Versioning;

namespace MyApp.Pages;

public partial class SettingsPageViewModel : ViewModelBase
{
    // The languages the app has a strings document for (Resources/Strings).
    private static readonly string[] Languages = ["en", "sv"];

    private readonly IThemeService _theme;
    private readonly ISpineStrings _strings;
    private readonly MenuPicker _themePicker;
    private readonly MenuPicker _languagePicker;

    public SettingsPageViewModel(IThemeService theme, ISpineStrings strings)
    {
        _theme = theme;
        _strings = strings;

        // The titles are set in Sync, so they follow the language.
        _themePicker = new MenuPicker(PickThemeCommand)
        {
            new MenuAction("", "Auto.svg") { CommandParameter = AppTheme.Unspecified },
            new MenuAction("", "Weather1.svg") { CommandParameter = AppTheme.Light },
            new MenuAction("", "Weather1n.svg") { CommandParameter = AppTheme.Dark },
        };
        ThemeMenu = [_themePicker];

        // "Same as the system" first, then each language under its own name, which is not translated.
        _languagePicker = new MenuPicker(PickLanguageCommand) { new MenuAction("") { CommandParameter = "" } };
        foreach (var language in Languages)
            _languagePicker.Add(new MenuAction(NativeName(language)) { CommandParameter = language });
        LanguageMenu = [_languagePicker];

        Sync();
    }

    public MenuItems ThemeMenu { get; }

    public MenuItems LanguageMenu { get; }

    // major.yyMMdd.revision and the build id, set by the build (Plugin.Maui.Spine.Versioning).
    public string Version => SpineAppInfo.Version;

    public string BuildDate => SpineAppInfo.BuildDateText(_strings.Culture);

    // The theme service remembers the choice and applies it at the next start.
    [RelayCommand]
    private void PickTheme(AppTheme theme)
    {
        _theme.Current = theme;
        Sync();
    }

    // So does the string store; no language (null) follows the system.
    [RelayCommand]
    private void PickLanguage(string language)
    {
        _strings.Language = language.Length == 0 ? null : CultureInfo.GetCultureInfo(language);
        Sync();
    }

    private void Sync()
    {
        foreach (var action in _themePicker.Items)
            action.Title = _strings[$"Settings.Theme.{(AppTheme)action.CommandParameter! switch { AppTheme.Light => "Light", AppTheme.Dark => "Dark", _ => "System" }}"];
        _themePicker.Selected = _themePicker.Items.First(a => Equals(a.CommandParameter, _theme.Current));

        _languagePicker.Items[0].Title = _strings["Settings.Language.System"];
        var chosen = _strings.Language?.TwoLetterISOLanguageName ?? "";
        _languagePicker.Selected = _languagePicker.Items.FirstOrDefault(a => Equals(a.CommandParameter, chosen))
            ?? _languagePicker.Items[0];

        OnPropertyChanged(nameof(BuildDate));
    }

    private static string NativeName(string language)
    {
        var culture = CultureInfo.GetCultureInfo(language);
        return culture.TextInfo.ToTitleCase(culture.NativeName);
    }
}
```
<!-- /file -->

## The data

The pages take their data from a service of the app's own, registered in `MauiProgram` like any other:
`builder.Services.AddSingleton<NoteStore>();`.

<!-- file: templates/spine-app/Services/Note.cs -->
```csharp
namespace MyApp.Services;

public sealed record Note(Guid Id, string Title, string Text, bool IsPinned, DateTimeOffset Changed);
```
<!-- /file -->

<!-- file: templates/spine-app/Services/NoteStore.cs -->
```csharp
namespace MyApp.Services;

/// <summary>The app's data. Kept in memory here; a real app reads a file, a database or a server.</summary>
public sealed class NoteStore
{
    private readonly List<Note> _notes =
    [
        new(Guid.NewGuid(), "Welcome", "This list is loaded by the page's view model. Tap a note to open it, or the plus to write one.", true, DateTimeOffset.Now),
        new(Guid.NewGuid(), "Shopping", "Coffee, bread, something green.", false, DateTimeOffset.Now.AddHours(-3)),
        new(Guid.NewGuid(), "Ideas", "A widget that shows the pinned note.", false, DateTimeOffset.Now.AddDays(-2)),
    ];

    public async Task<IReadOnlyList<Note>> GetAllAsync(CancellationToken cancellationToken)
    {
        // Stands in for the wait a real source has, so the loading state shows.
        await Task.Delay(400, cancellationToken);
        return [.. _notes.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.Changed)];
    }

    public Task SaveAsync(Note note)
    {
        _notes.RemoveAll(n => n.Id == note.Id);
        _notes.Add(note);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _notes.RemoveAll(n => n.Id == id);
        return Task.CompletedTask;
    }
}
```
<!-- /file -->

## The strings

`Resources/Strings/strings.xml` is the neutral document; `strings.sv.xml` beside it holds the same keys in Swedish.
Both are embedded by the build with no entry in the project file.

<!-- file: templates/spine-app/Resources/Strings/strings.xml -->
```xml
<?xml version="1.0" encoding="utf-8"?>
<strings>
  <s key="Common.Save">Save</s>
  <s key="Common.Cancel">Cancel</s>

  <s key="Notes.Title">Notes</s>
  <s key="Notes.Add">New note</s>
  <s key="Notes.Empty">No notes yet</s>

  <s key="Note.Edit">Edit</s>
  <s key="Note.Delete">Delete</s>
  <s key="Note.Delete.Title">Delete this note?</s>
  <s key="Note.Delete.Message">It cannot be brought back.</s>

  <s key="EditNote.New">New note</s>
  <s key="EditNote.Edit">Edit note</s>
  <s key="EditNote.TitlePlaceholder">Title</s>
  <s key="EditNote.TextPlaceholder">Text</s>
  <s key="EditNote.Pinned">Pinned</s>
  <s key="EditNote.Pinned.Footer">A pinned note stays at the top of the list.</s>
  <s key="EditNote.Discard.Title">Discard what you wrote?</s>
  <s key="EditNote.Discard">Discard</s>

  <s key="Settings.Title">Settings</s>
  <s key="Settings.Display">Display</s>
  <s key="Settings.Appearance">Appearance</s>
  <s key="Settings.Theme.System">System</s>
  <s key="Settings.Theme.Light">Light</s>
  <s key="Settings.Theme.Dark">Dark</s>
  <s key="Settings.Language">Language</s>
  <s key="Settings.Language.System">Same as the system</s>
  <s key="Settings.About">About</s>
  <s key="Settings.Version">Version</s>
</strings>
```
<!-- /file -->

## The app around the pages

Two files start the app. `App.xaml` names the first page and holds no styles: the colours, the text styles and the
button styles the pages use come from Spine.

<!-- file: templates/spine-app/App.xaml -->
```xml
<SpineApplication
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:TypeArguments="NotesPage"
    x:Class="MyApp.App">
    <SpineApplication.Resources>
        <!-- Spine brings the colours (GroupedBackground, SecondaryText, …), the text styles (TitleLabel, BodyLabel, …)
             and the button styles (PrimaryButton, …). The accent is the system blue until the app gives its own:
             <Color x:Key="Primary">#34C759</Color> for light and <Color x:Key="PrimaryDark">#30D158</Color> for dark.
             Styles of the app's own go here too. -->
        <ResourceDictionary />
    </SpineApplication.Resources>
</SpineApplication>
```
<!-- /file -->

`MauiProgram.cs` registers Spine and the one service. The pages, their view models and the strings are found by
`UseSpine`.

<!-- file: templates/spine-app/MauiProgram.cs -->
```csharp
using MyApp.Services;
using Plugin.Maui.Spine.Extensions;

namespace MyApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        // UseSpine finds the pages by their attributes and registers every Spine package the app references.
        builder
            .UseMauiApp<App>()
            .UseSpine();

        builder.Services.AddSingleton<NoteStore>();

        return builder.Build();
    }
}
```
<!-- /file -->

The project file, the platform folders and the icon are in [`templates/spine-app`](../../templates/spine-app);
[Getting started](getting-started.md#a-new-app) says what they hold and what they leave out.

## Tabs

An app has tabs or it has none: one page with `[NavigableTab]` puts the whole app in the
[tab host](tab-host.md), and the app's root page must then be a tab. With tabs, the two root pages carry
`[NavigableTab]` in place of `[NavigableRegion]`, and the list no longer needs its Settings action, since Settings is a
tab of its own. Nothing else changes: the note page and the sheet open from the Notes tab as before.

<!-- file: templates/spine-app/Pages/NotesPage.cs (tabs) -->
```csharp
namespace MyApp.Pages;

[NavigableTab(Title = "Notes.Title", Icon = "List.svg", Order = 0)]
public partial class NotesPage { public NotesPage() => InitializeComponent(); }
```
<!-- /file -->

<!-- file: templates/spine-app/Pages/SettingsPage.cs (tabs) -->
```csharp
namespace MyApp.Pages;

[NavigableTab(Title = "Settings.Title", Icon = "Settings.svg", Order = 1)]
public partial class SettingsPage { public SettingsPage() => InitializeComponent(); }
```
<!-- /file -->

`dotnet new spine-app -n MyApp --tabs` creates the app in this form. The Showcase cannot show it beside its catalogue,
which has no tabs. The files in `templates/spine-app` hold both forms between `#if (Tabs)` and `#else`, which the
template engine resolves; the listings above show one form at a time.

## A custom transition

A transition is one class for the whole app. `FadeTransitions` overrides two methods of `DefaultSpineTransitions` and
keeps the rest (sheets, tab switches, the header bar): pages fade in over the page below in place of sliding
([Custom transitions](custom-transitions.md)). In the Showcase a switch on the Reference app page turns it on and off.

<!-- file: samples/MauiSpineSampleApp/Pages/Reference/FadeTransitions.cs -->
```csharp
using Plugin.Maui.Spine.Extensions;

namespace MauiSpineSampleApp.Pages.Reference;

/// <summary>Pages fade in over the page below and fade out again, in place of the slide.</summary>
/// <remarks>
/// Registered after <c>UseSpine()</c>: <c>builder.Services.AddSingleton&lt;ISpineTransitions, FadeTransitions&gt;();</c>
/// </remarks>
public sealed class FadeTransitions : DefaultSpineTransitions
{
    // The arriving page fades in; the page below stays where it is.
    public override Task AnimatePushAsync(SpineTransitionContext transition)
    {
        transition.Front.Opacity = 0;
        return transition.Front.SpineFadeToAsync(1, Duration, Ease);
    }

    // The leaving page fades out and uncovers the page below.
    public override Task AnimatePopAsync(SpineTransitionContext transition) =>
        transition.Front.SpineFadeToAsync(0, Duration, Ease);
}
```
<!-- /file -->

Registered once, after `UseSpine()`:

```csharp
builder.Services.AddSingleton<ISpineTransitions, FadeTransitions>();
```

## How this page stays right

The listings are not typed here. Each sits between a `<!-- file: path -->` and a `<!-- /file -->` comment, and the test
`ReferenceAppDocsTests` in `tests/Plugin.Maui.Spine.Core.Tests` fails when a listing differs from its file or when a
file under `templates/spine-app/Pages` is missing from the page. After changing a reference page, rewrite the listings:

```bash
SPINE_UPDATE_DOCS=1 dotnet test tests/Plugin.Maui.Spine.Core.Tests --filter ReferenceAppDocsTests
```

The pages and the data cannot be wrong without the Showcase failing to build, since it compiles them. `App.xaml`,
`MauiProgram.cs`, the project file and the platform folders are not part of the Showcase: they are built when the
template is tried before a release ([Releasing](releasing.md#trying-the-templates)).

## See also

- [Page pattern](page-pattern.md), [Page actions](page-actions.md), [Loading states](loading-states.md)
- [Rows](rows.md), [Settings pages](settings-pages.md), [Sheets](sheets.md)
- [Tab host](tab-host.md), [Custom transitions](custom-transitions.md)
- [Getting started](getting-started.md)
