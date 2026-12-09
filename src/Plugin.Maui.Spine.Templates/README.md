# Plugin.Maui.Spine.Templates

`dotnet new` templates for apps built on [Plugin.Maui.Spine](https://github.com/jonatansoderberg/Maui.Spine).

```bash
dotnet new install Plugin.Maui.Spine.Templates
```

## spine-app

```bash
dotnet new spine-app -n MyApp
```

A .NET MAUI app for iOS, Android, Mac Catalyst and Windows with four pages written the way an app writes them: a list
fetched when the page appears, a detail page, a form in a sheet, and a settings page with the appearance, the language
and the version. It references Spine at the version of this package, takes its version from
`Plugin.Maui.Spine.Versioning`, and carries no styles copied from the MAUI template.

| Option | |
|---|---|
| `--tabs` | The list and the settings page as two tabs in the platform's tab bar |
| `--framework net10.0` or `net11.0` | The .NET version; `net10.0` when left out |
| `--applicationId com.example.notes` | The bundle id and Android package name; `com.companyname.<name>` when left out |

## spine-page

```bash
cd Pages
dotnet new spine-page -n OrdersPage
```

The three files of a page: `OrdersPage.cs`, `OrdersPage.View.xaml` and `OrdersPage.ViewModel.cs`. Nothing to register
and no entry in the project file.

| Option | |
|---|---|
| `--kind region`, `sheet` or `tab` | A page in the stack, a bottom sheet, or the root page of a tab; `region` when left out |
| `--namespace MyApp.Pages.Orders` | The page's namespace; the project's root namespace and `.Pages` when left out (read from the project, which must have been restored once) |

The pages are described file by file in [The reference app](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/reference-app.md).
