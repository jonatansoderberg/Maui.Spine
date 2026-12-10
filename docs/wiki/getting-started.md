# Getting Started with Plugin.Maui.Spine

A new app comes from the template. An app that already exists gets Spine [by hand](#by-hand-in-an-app-that-exists), in six steps.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) or later with the `maui` workload (`dotnet workload install maui`)
- Xcode for iOS and Mac Catalyst
- Any IDE
- A target platform: Android (API 21+), iOS 15+, Mac Catalyst 15+ or Windows 10 1809 (17763) or later

> **Mac Catalyst** is supported through the same code as iOS and is exercised less; **Windows** needs Windows 10 1809 (17763) or later, and the target framework is `net10.0-windows10.0.19041.0`.

---

## A new app

Install the templates once:

```bash
dotnet new install Plugin.Maui.Spine.Templates
```

Then create the app and run it:

```bash
dotnet new spine-app -n MyApp
```

```bash
dotnet build MyApp -t:Run -f net10.0-ios
```

The app is a small notes app in four pages, each written the way an app writes them: a list fetched when the page appears, a detail page, a form in a sheet and a settings page with the appearance, the language and the version. [The reference app](reference-app.md) goes through every file. Change the pages into the app's own, or delete them and add new ones.

| Option | |
|---|---|
| `--tabs` | The list and the settings page as two tabs in the platform's tab bar ([Tab host](tab-host.md)) |
| `--framework net11.0` | .NET 11 in place of .NET 10 |
| `--applicationId com.example.notes` | The bundle id and Android package name; `com.companyname.<name>` when left out |

What the app has and what it leaves out:

- It references `Plugin.Maui.Spine`, `Plugin.Maui.Spine.Controls.Rows`, `Plugin.Maui.Spine.Svg.Icons` and `Plugin.Maui.Spine.Versioning`, all at the version of the template package. Its version is `major.yyMMdd.revision` from the build ([Versioning](versioning.md)).
- No `Styles.xaml` or `Colors.xaml` from the MAUI template, no fonts and no images: Spine brings the colours, the text styles and the button styles ([Design tokens](design-tokens.md), [Typography](typography.md), [Buttons](buttons.md)). `App.xaml` says where the app's accent goes.
- No entry in the project file per page, no `GlobalXmlns.cs`, no registration of pages.
- Of the platform files it keeps what an app needs: the scene delegate and scene manifest on iOS and the Mac, the privacy manifest (with the entry for preferences, where Spine keeps the theme and the language), the status bar key that lets Spine style it per page, and on Android the accent in `colors.xml` for the parts the theme colours.

### A new page

In the folder where the page goes:

```bash
dotnet new spine-page -n OrdersPage
```

This writes `OrdersPage.cs`, `OrdersPage.View.xaml` and `OrdersPage.ViewModel.cs` ([Page pattern](page-pattern.md)). Nothing else changes: open it with `NavigateToAsync<OrdersPage>()`.

| Option | |
|---|---|
| `--kind sheet` or `tab` | A bottom sheet or the root page of a tab, in place of a page in the stack |
| `--namespace MyApp.Pages.Orders` | The page's namespace; the project's root namespace and `.Pages` when left out. The root namespace is read from the project, which must have been restored or built once; before that the files say `MyApp.Pages` |

---

## By hand, in an app that exists

The same setup step by step, for an app made from the MAUI template or one that is being moved to Spine.

## 1. Install the NuGet package

```bash
dotnet add package Plugin.Maui.Spine
```

---

## 2. Register Spine in `MauiProgram.cs`

Call `UseSpine` on the `MauiAppBuilder`:

```csharp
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

`UseSpine` needs no `using`: the package adds it to the project's global usings ([Packages](packages.md#usings)). Spine finds the pages in the app's own assembly, and the title in the Windows title bar and in a tray icon's tooltip is the app's name (`ApplicationTitle` in the project file). Pass `options => …` to change a default: `options.AddAssembly(typeof(SomePage).Assembly)` adds a library with pages of its own, and `options.AppTitle` sets another title than the app's name.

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
        <!-- The app's accent and its own styles go here. Spine needs none. -->
        <ResourceDictionary />
    </SpineApplication.Resources>
</SpineApplication>
```

The MAUI template's `Styles.xaml` and `Colors.xaml` are not needed: Spine brings its colours and its text and button styles, and a plain MAUI control looks as the platform draws it ([Theming](theming.md#plain-maui-controls)). An app moved from the MAUI template can keep them or take them out.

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
| Links that open the app, a notification's route, a widget's link | [Links](links.md) |
| Windows desktop options | [Windows Platform Options](windows-options.md) |
| macOS (Mac Catalyst) options and pitfalls | [macOS Platform Options](macos-options.md) |
| Custom page transitions | [Custom Transitions](custom-transitions.md) |
| Collapsing header collection view | [HeroCollectionView](hero-collection-view.md) |
| Marquee label control | [AnimatedLabel](animated-label.md) |
| Loading, error and empty states | [Loading states](loading-states.md) |
| Skeleton loading | [Shimmer and Skeleton](shimmer.md) |
| Negation in XAML, "on a desktop", a clock label, a stored setting | [Small helpers](small-helpers.md) |
| A remote's D-pad or a keyboard: focus ring, first focus, keys to the page | [Remote and keyboard focus](key-focus.md) |
| Mesh gradient backgrounds | [MeshBackground](mesh-background.md) |
| SVG image rendering and icon files | [SVG](svg.md) |
