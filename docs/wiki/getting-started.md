# Getting Started with Plugin.Maui.Spine

This guide walks you through setting up a new .NET MAUI app with Spine from scratch.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) or later with the `maui` workload (`dotnet workload install maui`)
- Xcode for iOS and Mac Catalyst
- Any IDE
- A target platform: Android (API 21+), iOS 15+, Mac Catalyst 15+ or Windows 10 1809 (17763) or later

> **Mac Catalyst** is supported through the same code as iOS and is exercised less; **Windows** needs Windows 10 1809 (17763) or later, and the target framework is `net10.0-windows10.0.19041.0`.

---

## 1. Install the NuGet package

```bash
dotnet add package Plugin.Maui.Spine
```

---

## 2. Register Spine in `MauiProgram.cs`

Call `UseSpine` on the `MauiAppBuilder`:

```csharp
using Plugin.Maui.Spine.Extensions;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseSpine();

        return builder.Build();
    }
}
```

Spine finds the pages in the app's own assembly, and the title in the Windows title bar and in a tray icon's tooltip is the app's name (`ApplicationTitle` in the project file). Pass `options => …` to change a default: `options.AddAssembly(typeof(SomePage).Assembly)` adds a library with pages of its own, and `options.AppTitle` sets another title than the app's name.

`UseSpine` also registers every other Spine package the app references — Widgets, PushNotifications, AnimatedLabel and the rest — so they need no call of their own. Call a package's `UseXxx(o => …)` only to change its options; before or after `UseSpine` both work. See [Packages → Registration](packages.md#registration).

---

## 3. Set up the application class

Replace the standard MAUI `Application` with `SpineApplication<TRootPage>`, passing your first page as the type argument. The simplest way is to do this in XAML:

**`App.xaml`**
```xml
<SpineApplication
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:TypeArguments="MainPage"
    x:Class="MyApp.App">
    <SpineApplication.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="Resources/Styles/Colors.xaml" />
                <ResourceDictionary Source="Resources/Styles/Styles.xaml" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </SpineApplication.Resources>
</SpineApplication>
```

**`App.xaml.cs`**
```csharp
namespace MyApp;

public partial class App
{
    public App() => InitializeComponent();
}
```

---

## 4. Add global usings (optional but recommended)

Create a `GlobalUsings.cs` file in your app project:

```csharp
global using CommunityToolkit.Mvvm.ComponentModel;
global using CommunityToolkit.Mvvm.Input;
global using Plugin.Maui.Spine.Core;
global using Plugin.Maui.Spine.Presentation;
```

XAML needs no `xmlns:` prefixes and no file that lists namespaces: the build declares Spine's namespaces for every Spine package the app references, and the app's own from its `RootNamespace` and the folders that hold its XAML files ([Page pattern](page-pattern.md)).

---

## 5. Create your first page

Every Spine page is made up of three files. Create these in a `Pages/` folder:

**`Pages/MainPage.cs`** — code-behind with the navigation attribute
```csharp
namespace MyApp.Pages;

[NavigableRegion(Title = "Home")]
public partial class MainPage { public MainPage() => InitializeComponent(); }
```

**`Pages/MainPage.View.xaml`** — XAML layout
```xml
<SpinePage
    xmlns="http://schemas.microsoft.com/dotnet/maui/global"
    xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
    x:Class="MyApp.Pages.MainPage"
    x:TypeArguments="MainPageViewModel"
    x:DataType="MainPageViewModel">

    <VerticalStackLayout Padding="{x:Static HeaderBarConstants.PagePadding}">
        <Label Text="Welcome to Spine!" />
    </VerticalStackLayout>

</SpinePage>
```

**`Pages/MainPage.ViewModel.cs`** — ViewModel
```csharp
namespace MyApp.Pages;

public partial class MainPageViewModel(INavigationService _navigation) : ViewModelBase
{
}
```

---

## 6. Nothing to register

Spine finds the page by its attribute, and the page's three files need no entry in the project file: `MainPage.View.xaml`
and `MainPage.ViewModel.cs` are compiled as they are and shown under `MainPage.cs` in the IDE. Build and run.

---

## Next steps

| Topic | Guide |
|---|---|
| Pages to copy: a fetched list, a detail page, a form in a sheet, a settings page, tabs | [The reference app](reference-app.md) |
| Region (stack) navigation | [Regions](regions.md) |
| Bottom-sheet navigation | [Sheets](sheets.md) |
| Passing parameters between pages | [Navigation Parameters](navigation-parameters.md) |
| Returning results from pages | [Navigation Results](navigation-results.md) |
| Header bar & page actions | [Page Actions](page-actions.md) |
| The header title's font (the `HeaderBarTitle` style) | [Regions → The title's style](regions.md#the-titles-style) |
| Asking before a page or a command (unlock, sign-in) | [Guards](guards.md) |
| Face ID, fingerprint or Windows Hello before a page or a command | [Biometrics](biometrics.md) |
| App shortcuts & tray icon | [Shortcuts](shortcuts.md) |
| Spotlight and searchable items | [Searchable items](searchable-items.md) |
| Windows desktop options | [Windows Platform Options](windows-options.md) |
| macOS (Mac Catalyst) options and pitfalls | [macOS Platform Options](macos-options.md) |
| Custom page transitions | [Custom Transitions](custom-transitions.md) |
| Collapsing header collection view | [HeroCollectionView](hero-collection-view.md) |
| Marquee label control | [AnimatedLabel](animated-label.md) |
| Loading, error and empty states | [Loading states](loading-states.md) |
| Skeleton loading | [Shimmer and Skeleton](shimmer.md) |
| Mesh gradient backgrounds | [MeshBackground](mesh-background.md) |
| SVG image rendering and icon files | [SVG](svg.md) |
