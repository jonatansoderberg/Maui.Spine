# Three-File Page Pattern

Every page in a Spine application is made up of exactly three files. This document describes each file's role and how to wire them together in the project file.

`dotnet new spine-page -n OrdersPage` writes the three files ([Getting started](getting-started.md#a-new-page)). Whole pages to copy, each with its three files in full, are in [the reference app](reference-app.md).

## Platforms

iOS, Android, Mac Catalyst and Windows. The three files, and what the build does for them, are the same on all four.

## File layout

```
Pages/
  MyPage.cs                ← code-behind: navigation attribute + partial class
  MyPage.View.xaml         ← XAML layout: SpinePage root element
  MyPage.ViewModel.cs      ← ViewModel: ViewModelBase subclass
```

Pages in a subdirectory follow the same pattern:

```
Pages/
  Settings/
    SettingsPage.cs
    SettingsPage.View.xaml
    SettingsPage.ViewModel.cs
```

## `MyPage.cs` — code-behind

The minimal code-behind holds the navigation attribute and the `InitializeComponent()` call. Nothing else belongs here unless you need platform-specific code-behind logic.

**Region page:**
```csharp
namespace MyApp.Pages;

[NavigableRegion(Title = "My Page")]
public partial class MyPage { public MyPage() => InitializeComponent(); }
```

**Sheet page:**
```csharp
namespace MyApp.Pages;

[NavigableSheet(
    Title = "My Sheet",
    BackgroundPageOverlay = BackgroundPageOverlay.Dimmed,
    AllowedDetents = [SheetDetent.Medium, SheetDetent.FullScreen])]
public partial class MyPage { public MyPage() => InitializeComponent(); }
```

## `MyPage.View.xaml` — XAML

The root element must always be `<SpinePage>`. Bind the ViewModel via `x:TypeArguments` and `x:DataType`:

```xml
<SpinePage
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:Class="MyApp.Pages.MyPage"
    x:TypeArguments="MyPageViewModel"
    x:DataType="MyPageViewModel">

    <VerticalStackLayout Padding="{x:Static HeaderBarConstants.PagePadding}">
        <Label Text="{Binding Title}" />
        <Button Text="Do Something" Command="{Binding DoSomethingCommand}" />
    </VerticalStackLayout>

</SpinePage>
```

## `MyPage.ViewModel.cs` — ViewModel

Inherits `ViewModelBase`. Use primary-constructor injection for services:

```csharp
namespace MyApp.Pages;

public partial class MyPageViewModel(INavigationService _navigation) : ViewModelBase
{
    [ObservableProperty]
    public partial string? Message { get; set; }

    [RelayCommand]
    private async Task DoSomething() => await _navigation.NavigateToAsync<OtherPage>();

    // A header-bar button, created by Spine before the page first appears: a checkmark that saves
    [PageAction("Save", Role = PageActionRole.Confirm)]
    [RelayCommand]
    private async Task Save() { /* ... */ }
}
```

### The view's own appearing and disappearing

What happens when a page is shown is nearly always the view model's business: load, poll, follow a service. A few things belong to the view: starting an animation, giving a control the focus, nudging a platform view. For those the page class has its own pair, so nothing has to go through the view model and no `Loaded` handler has to guess whether the page is the one shown:

```csharp
public partial class MapPage
{
    public MapPage() => InitializeComponent();

    protected override void OnAppearing(NavigationDirection navigationDirection) =>
        _ = Compass.FadeToAsync(1, 400);

    protected override void OnDisappearing(NavigationDirection navigationDirection) =>
        Compass.CancelAnimations();
}
```

They follow the view model's `OnAppearingAsync` and `OnDisappearingAsync` exactly, and run right before them: once per appearance, on a push and a pop, a tab switch, a sheet that opens and closes, and for the root page. They are synchronous and run on the UI thread; start anything long with a discard, as above. Not called when the app goes to the background and comes back (that is the view model's `OnResumedAsync`).

The lifecycle hooks a ViewModel can override (`OnAppearingAsync`, `OnDisappearingAsync`, `OnResumedAsync`, and the back and close guards) are described in [Regions](regions.md#lifecycle-hooks). Work that should run, pause and stop with the page (`Poll`, `WhileVisible`, `PageLifetime`) is described in [Work that lives with the page](regions.md#work-that-lives-with-the-page). A load with a loading, error and empty state (`Load`, `TaskState`, `StateView`) is described in [Loading states](loading-states.md).

## Binding to the page from a template

Inside a `DataTemplate` the `BindingContext` is the item, so a row that needs a command or a value from the page's view model has to reach up to it. Spine provides two markup extensions for that, so no page has to name an ancestor type:

```xml
<CollectionView ItemsSource="{Binding Rows}">
    <CollectionView.ItemTemplate>
        <DataTemplate x:DataType="Row">
            <Grid ColumnDefinitions="*,Auto">
                <Label Text="{Binding Name}" />
                <Label Text="{PageBinding Picked, StringFormat='Picked: {0}'}" />
                <Button Grid.Column="1" Text="Pick" Command="{PageCommand Pick}" CommandParameter="{Binding .}" />
            </Grid>
        </DataTemplate>
    </CollectionView.ItemTemplate>
</CollectionView>
```

- `{PageCommand Pick}` binds `PickCommand` on the page's view model (the `Command` suffix is added when missing).
- `{PageBinding Path}` binds any member of the page's view model, with the usual `Mode`, `Converter`, `ConverterParameter` and `StringFormat`.

Both resolve through the owning `SpinePage`, at any nesting depth, and work in sheet pages and tab pages alike. They replace `{Binding Source={RelativeSource AncestorType={x:Type ScrollView}}, Path=BindingContext.PickCommand}`, which breaks as soon as the container type changes.

## Project file entries

None. The three files of a page need no entry in the project file: MAUI compiles every `.xaml` and `.cs` file in the
project, and Spine's package nests `MyPage.View.xaml` and `MyPage.ViewModel.cs` under `MyPage.cs` in the IDE, in any
folder.

A file with a `DependentUpon` of its own keeps it, so a project that still lists its pages builds as before; the
entries can be deleted, together with the `<Compile Remove="**\*.ViewModel.cs" />` that was only there for them.
`<SpinePageNesting>false</SpinePageNesting>` turns the nesting off.

A view is nested only when the code-behind of its name is beside it. A second page declared in another page's file
(`KeyboardSheetPage` in `KeyboardPage.cs`) is left alone, since MAUI names a XAML file after the class in the file it
depends on and stops the build when that file is missing; give it its own file, or say where it belongs:

```xml
<MauiXaml Update="Pages\Keyboard\KeyboardSheetPage.View.xaml" DependentUpon="KeyboardPage.cs" />
```

> A project that references Spine's projects instead of its packages imports
> `src/Plugin.Maui.Spine/build/Plugin.Maui.Spine.targets` itself, as `samples/Directory.Build.targets` does.

## Global XAML namespaces

Pages are written in MAUI's global XAML namespace (`xmlns="http://schemas.microsoft.com/dotnet/maui/global"`), so no type needs an `xmlns:` prefix. A type is found there when its CLR namespace is declared for it with an `XmlnsDefinition` attribute in the project.

**Spine's namespaces are declared by the build.** Every Spine package with types for XAML names its namespace in its build files, and `Plugin.Maui.Spine.targets` writes one attribute per referenced package into `obj/…/SpineXmlns.g.cs`. Adding a package is enough to use its controls in XAML; removing it removes the line.

**Your own namespaces are declared by the build too.** The same file gets a line for the project's `RootNamespace` and one for every folder that holds a XAML file: `Pages/Settings/SettingsPage.View.xaml` in `MyApp` declares `MyApp.Pages.Settings`, where the page and its view model are. A page in a new folder needs nothing added. Folders under `Platforms` and `Resources` are left out.

A namespace that no folder with XAML gives is added in the project file: a folder of controls written in C#, or a namespace that is not named after its folder.

```xml
<ItemGroup>
	<SpineAppXmlns Include="MyApp.Controls" />
</ItemGroup>
```

- An app that still has a `GlobalXmlns.cs` can delete it; a line there that the build also writes does no harm.
- `<SpineGenerateAppXmlns>false</SpineGenerateAppXmlns>` in the project file leaves the project's own namespaces to a file of your own. Use it when two of your types have the same name in different folders and XAML must reach one of them without a prefix.
- Two Spine types with the same name in different namespaces cannot both be reached without a prefix. Turn Spine's lines off with `<SpineGenerateXmlns>false</SpineGenerateXmlns>` in the project file and list the namespaces you want yourself; that turns the project's own lines off as well.
- A class library with XAML that references `Plugin.Maui.Spine` gets its own lines the same way, for its own assembly.
- A project that references Spine's projects instead of its packages imports the packages' `build/*.props` itself, as `samples/Directory.Build.props` does.

## Reference

### Naming conventions

| Item | Convention | Example |
|---|---|---|
| Page class | `PascalCase` + `Page` suffix | `SettingsPage` |
| ViewModel class | same name + `ViewModel` suffix | `SettingsPageViewModel` |
| XAML file | `[PageName].View.xaml` | `SettingsPage.View.xaml` |
| Code-behind | `[PageName].cs` | `SettingsPage.cs` |
| Namespace (root pages) | `MyApp.Pages` | — |
| Namespace (subdir pages) | `MyApp.Pages.[FolderName]` | `MyApp.Pages.Settings` |
