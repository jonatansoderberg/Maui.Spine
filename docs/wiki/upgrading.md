# Upgrading: what an app can delete

Spine takes over things apps first wrote themselves. The app's own version keeps working after an upgrade, so nothing says it can go, and it stays: a second way to do the same thing, which the next page copies. This page lists, per release, what an app can delete once it is on that version.

Release notes say what was added. This page says what the addition replaces.

## How it is kept

- A pull request that makes app code unnecessary adds a line under **Next release**: what to delete, and what does the work now.
- At a release, the **Next release** heading takes the version (`## 0.261209.1650`) and a new, empty one goes above it ([Releasing](releasing.md)).
- A recipe in [macOS options](macos-options.md) or [Windows options](windows-options.md) that became the default is removed from that page in the same pull request and gets a line here.

## Next release

| Delete in the app | Spine does it |
|---|---|
| `DetailMarquee="True"` on rows | A `SpineRow` detail that does not fit rolls by default. `DetailMarquee="False"` cuts one row's detail; `<SpineRowStyleOptions x:Key="DefaultSpineRowStyleOptions" DetailMarquee="False" />` cuts every row's ([Rows](rows.md#long-details)). C# that reads `SpineRow.DetailMarquee` gets a `bool?` now (`null` = what the options say) |
| `<SpineRow.Accessory><Switch IsToggled="{Binding X}" /></SpineRow.Accessory>` where the switch has nothing but its binding | `IsToggled="{Binding X}"` on the row, two-way ([Rows](rows.md#switch-rows)). The accessory form keeps working, for a switch with a colour, a handler or an `IsEnabled` of its own |
| `IsSpellCheckEnabled="False" IsTextPredictionEnabled="False"` on a `SpineEntryRow` with `Keyboard="Email"`, `Keyboard="Url"` or `IsPassword="True"` | Such a row turns both off itself; a value the app sets wins. Keep the attributes on rows for user names and codes, which have a plain keyboard |
| On sheets: a `SheetPage` style with `BackgroundColor="Transparent"` and its `Style="{StaticResource SheetPage}"` on every sheet page; `BackgroundPageOverlay = BackgroundPageOverlay.Dimmed`; the same `AllowedDetents` list repeated on most sheets; `"45%"`, `"30%"` and other percentages tuned by hand so a short sheet ends under its content; a top padding on the content, and a bottom padding on content that scrolls | A sheet page shows the sheet's surface unless it sets `BackgroundColor` itself, and `options.SheetDefaults.BackgroundColor` / `DarkBackgroundColor` colour every sheet. `Dimmed` is the default overlay. `options.SheetDefaults.AllowedDetents` and `InitialDetent` hold the app's usual detents. `AllowedDetents = [SheetDetent.FitContent]` makes a sheet as tall as its content and keeps it so (iOS 16+, Android; `Medium` on Windows). Content takes `PagePadding` at the sides; the top and the 24 points after a scrolling sheet's last row are Spine's ([Sheets](sheets.md#layout-inside-a-sheet)) |
| The space under a scrolling page's last row: a bottom `Padding` or `Margin` on the content (`Padding="16,12,16,24"`, `{PagePadding Top=12, Bottom=24}`), a `ListBottomSpacer`-style view or a `CollectionView.Footer` that is only a `BoxView` with a height, and view-model properties that add the tab bar's height to a spacer. Also `SafeAreaEdges` without `Bottom` and `ScrollInset = PageEdges.Bottom` written on pages or in `RegionDefaults` / `TabDefaults` only to get a list under the bar | A page that scrolls under the bottom bar ends 24 points (`HeaderBarConstants.PageBottomSpace`) above it: Spine gives the scroll view the bar's inset and that space, on `ScrollView`, `CollectionView` lists and grids, in regions, tabs and sheets. The default now stays on when only the bottom edge is removed, so those attributes can go and need not. A spacer that is kept adds to Spine's 24: delete it, or set `SafeArea.BottomSpace` on the scroll view for another distance (`0` to end flush). A floating button or fixed footer reads the bar's inset from `ViewModelBase.SafeAreaInsets.Bottom` ([Regions](regions.md#scrolling-under-a-bar)) |
| `Margin="16,0"` on a label between sections: a page's intro, an "empty" line, a note or a warning under a section. A label that got another number (`4,0`, a negative margin) because a parent has padding of its own first moves out to stand beside the sections | `SpineSection.TextInset="True"` on the view gives it the sections' text inset on its left and right, per platform; its top and bottom margin, colour and size stay its own ([Rows](rows.md#text-between-sections)) |
| The app's own `LaunchScreen.storyboard`, its colour set and image set in `Platforms/iOS/Assets.xcassets`, `UILaunchStoryboardName` in `Platforms/iOS/Info.plist`, `maui_splash_color` in the app's `Resources/values-night`, and a platform condition on the `MauiSplashScreen` item that kept it off iOS | Nothing of Spine's: on .NET 11, `DarkColor` on the `MauiSplashScreen` item gives the launch screen its dark background on iOS and Android ([Theming](theming.md#the-launch-screen)). Give the item a mark with a transparent background, and delete `bin` and `obj` once after adding it |
| `SpinePushNotifications.Install()` in `Platforms/iOS/Program.cs` (and the Mac's), with its `using` | The module initializer Spine generates in the app adds the remote-notification delegate methods before `Main`. `SpinePushNotificationsAppDelegate` names a delegate class that is not called `AppDelegate` ([Push notifications](push-notifications.md#the-delegate-methods-on-apple-platforms)) |
| `<SpinePushNotificationsEnvironment>` in the project file, a condition that sets it per configuration, and `-p:SpinePushNotificationsEnvironment=…` in build scripts | The build takes `aps-environment` from the provisioning profile the app is signed with, and the app reports the environment of its embedded profile ([Push notifications](push-notifications.md#apple)). Keep the property only where the signing happens out of the build's sight |

## 0.261209.1836

| Delete in the app | Spine does it |
|---|---|
| Code that sets a page's `Title` again after navigation (`MainThread.BeginInvokeOnMainThread(() => Title = …)`, a `PropertyChanged` handler that puts the localized title back) and an empty `Title = ""` in an attribute to keep Spine from overwriting it | An attribute's title, tab title and action text may be a key of the string store: `[NavigableRegion(Title = "Settings.Title")]`. It follows a change of language, and an empty attribute title no longer clears the view model's `Title` ([Strings](strings.md#titles-in-attributes)) |
| The `MauiXaml` and `Compile` items per page in the project file, `<Compile Remove="**\*.ViewModel.cs" />`, and the `EmbeddedResource` item for `Resources\Strings\*.xml` | The build nests `*.View.xaml` and `*.ViewModel.cs` under the page's `.cs` file and embeds the strings documents ([Page pattern](page-pattern.md#project-file-entries)) |
| `options.AddAssembly(typeof(MauiProgram).Assembly)` and an `AppTitle` that repeats the app's name | Spine scans the app's own assembly, and the title is the app's name ([Getting started](getting-started.md#2-register-spine-in-mauiprogramcs)). `AddAssembly` is for pages in another assembly |
| `<EmbeddedResource Include="Resources\Svg\*.svg" />` | Files under `Resources\Svg` are embedded by the Svg package ([SVG](svg.md#adding-svg-assets)) |
| The page wrapper of a settings or form page (a `ScrollView` with the page padding, a stack with the section spacing, a maximum width and the grouped background), and a `DefaultSpineRowStyleOptions` resource that turns the icon badges off and makes the icons grey | `SpineForm` round the sections ([Rows](rows.md#spineform)); grey icons without a badge are the default, and a row that names an `IconBackground` still gets its badge ([Settings pages](settings-pages.md)) |
| `AlertAsync` / `ConfirmAsync` helpers of the app's own and `Application.Current.Windows[0].Page.DisplayAlert(…)` | `INavigationService.ShowAlertAsync`, `ShowConfirmAsync` and `ShowPromptAsync`, callable from any thread ([Menus](menus.md#alerts-confirmations-and-prompts)) |
| A title style, alignment and font size set per platform to get the platform's own look; `MacOS.UnifiedTitleBar = true`, `Windows.PersistWindowPosition = true`, `Windows.IsMaximizable = true`; `HeaderBarGlass.Transient` set on the Mac's pages | These are the defaults ([Regions](regions.md), [macOS options](macos-options.md), [Windows options](windows-options.md)). An app's `HeaderBarTitle` style still wins |
| A `WrapLayout` of hand-made colour discs with a selection ring | `ColorSwatches` ([Colour swatches](color-swatches.md)) |
| A `SelectionChanged` handler beside a command only to tell the user's pick from a value set by code | Selection commands run on the user's pick only (`SelectionCommandTrigger` for the old behaviour); `Calendar.DayTapped` for a tap on the day that is already selected ([Control conventions](control-conventions.md)) |
| A `Scrolled` handler that scales the photo at the top of a page while `ScrollY` is negative, or a plain colour put behind the list to hide the gap above the photo | `PullStretch.Mode` on the photo ([Regions](regions.md#overlay-header)) |
| `NavigateToWithResultAsync<BarcodeScannerPage, BarcodeScanOptions, BarcodeScanResult>(…)` followed by `if (scan is { IsSuccess: true, Value: { } code })`, at every place the app scans | `IBarcodeScanner.ScanAsync(options)` returns the code, or `null` when the sheet was closed ([Barcodes](barcodes.md#the-scan-sheet)) |
| `Plugin.Maui.Spine.Core.SafeAreaEdges.Top` written out in full, or a `using SafeAreaEdges = Plugin.Maui.Spine.Core.SafeAreaEdges;` alias, to tell Spine's type from MAUI's | The type is `PageEdges`: `[NavigableRegion(SafeAreaEdges = PageEdges.Top)]` ([Regions](regions.md)). The properties keep their names. `SafeAreaEdges.Top` still compiles for one release, with a warning; a variable or property declared with the old type has to say `PageEdges` |
| `GlobalXmlns.cs`: the `XmlnsDefinition` lines for Spine's namespaces and for the app's own pages | The build writes them: Spine's from the referenced packages, the app's from its `RootNamespace` and the folders that hold XAML files ([Page pattern](page-pattern.md#global-xaml-namespaces)). Delete the file. A namespace of the app's that no folder with XAML gives (controls written in C#, a namespace not named after its folder) becomes `<SpineAppXmlns Include="MyApp.Controls" />` in the project file; without it the build says the type is not found |
| A preference of the app's own for the chosen language ("same as the system" or a language), read at start to set `ISpineStrings.Culture` | `ISpineStrings.Language`: the choice, or `null` to follow the system. Spine stores it and applies it at the next start ([Strings](strings.md#language)). A culture stored by an earlier release is read as the choice |
| `Version.props` copied from the Maui.Spine repository and its `<Import>` in `Directory.Build.props`; the two properties on the settings page that format `AppInfo`'s version and turn the build id into a date | Reference `Plugin.Maui.Spine.Versioning` from the app project: its build files are that file ([Versioning](versioning.md)). Keep `VersionMajor`. `SpineAppInfo.Version` and `SpineAppInfo.BuildDateText(culture)` give the two texts |
| `#86868B`, `#8E8E93` and other greys on secondary text, an `Opacity` on a label to dim it, a red of the app's own for delete rows, and `FontSize="13"` / `"15"` / `"17"` on labels, with other numbers on the Mac and Android | `{DynamicResource SecondaryText}`, `Separator`, `Destructive`, `GroupedBackground`, `RaisedSurface`, and the styles `TitleLabel`, `HeadlineLabel`, `BodyLabel`, `SubheadlineLabel`, `FootnoteLabel`, `CaptionLabel`, each with the platform's value ([Design tokens](design-tokens.md)). A key the app already defines stays the app's |
| `PrimaryButton`, `SecondaryButton`, `TonalButton` and destructive or text-only button styles of the app's own (accent fill, corner radius, height, padding, a `Disabled` visual state), and pill buttons lower than the platform's least tap target | `Style="{StaticResource PrimaryButton}"` and the four other role styles. A style of the same name in the app wins, so delete it to get Spine's; keep a `BasedOn` style for what is the app's own, such as a font ([Buttons](buttons.md)) |
| One `strings.xml` per culture for the whole app because a second document of the same culture replaced the first | An assembly may hold several: a `strings.xml` embedded from a feature's folder is read together with `Resources/Strings/strings.xml` ([Strings](strings.md)). `XmlStringProvider.Add` called twice for one culture now adds the second document; a key in both has the text of the one added last |
| `ci/release.sh` copied between app repositories, and the two jobs of each app's `release.yml` | `ci/app-release.sh` and the reusable workflow `.github/workflows/app-release.yml` in this repository; the app keeps `ci/release.conf` and a workflow that calls the shared one ([Releasing an app](app-release.md)). Not proven by an upload yet: move one app first |
| A `TapGestureRecognizer` on a card or a layout, with `BackgroundColor="Transparent"` to make it hit-testable | `Tap.Command` on the view ([Buttons](buttons.md#any-view-as-a-button-tapcommand)) |

Packages that changed shape. An app that references the package it already has needs no change:

- **`Plugin.Maui.Spine.Scanner`** now brings `Plugin.Maui.Spine.Scanner.Core`, which holds `BarcodeScannerView` and the camera handlers without the main package. The types are forwarded and the namespace is the same. A hand-written XAML namespace for the view (`assembly=Plugin.Maui.Spine.Scanner`) names the assembly `Plugin.Maui.Spine.Scanner.Core` from now on; the namespace Spine's build writes for the app is already right.

- **`Plugin.Maui.Spine` now brings `Plugin.Maui.Spine.Core`**, which holds `SpineTheme`, `SpineAccent`, `SpineStyleOptions`, `ReducedMotion` and `PlatformValue`. The types are forwarded and the namespace is the same. Calendar, Charts, Markdown, Shimmer, MeshBackground and AnimatedLabel reference it instead of the main package, so an app that uses only those no longer gets navigation and WinUIEx with them.

Packages that need a change in the app:

- **`Plugin.Maui.Spine.Controls.Avatar` no longer brings `Plugin.Maui.Spine.Voice`**, and `VoiceAvatarDriver` moved to a package of its own, `Plugin.Maui.Spine.Controls.Avatar.Voice` (same namespace, `Plugin.Maui.Spine.Controls`). An app that uses `VoiceAvatarDriver` adds one reference, `<PackageReference Include="Plugin.Maui.Spine.Controls.Avatar.Voice" />`; it brings the avatar and the voice package. Until then the build fails with "type not found" and the warning `SPINEAVATAR002` names the package. An app that only draws avatars but used `IVoiceSession`, `IVoiceAudio` or `ServerSpeech` through the avatar package references `Plugin.Maui.Spine.Voice` itself. An app that draws an avatar and never used a voice can delete what it added to keep the microphone out: the avatar package no longer brings the sandbox's audio-input entitlement on Mac Catalyst.
- **Messaging, generated assets and the light-grid reader are marked experimental.** A project that uses `Plugin.Maui.Spine.Server.Messaging` (or a transport, or `Plugin.Maui.Spine.Server.AI.Assets`) adds `<NoWarn>$(NoWarn);SPINEMESSAGING001</NoWarn>`; one that uses `LightGridReader`, `LightGridOptions` or a `LightGrid` property adds `SPINELIGHTGRID001`. Without it the build stops on the first use, with a link to [Experimental](packages.md#experimental). Nothing else about them changed.

Looks that changed with the shared colours and measures ([Design tokens](design-tokens.md)). An app that set the option itself sees no change:

| Control | Was | Is |
|---|---|---|
| `DataGrid` row (`ItemHeight`) | 56 everywhere | `SpineMetrics.RowHeight`: 52 on iOS 26, 44 before it, 38 on the Mac; still 56 on Android and Windows |
| `MarkdownView` text on the Mac (`FontSize`) | 14 | 13 |
| `ChatView` text on the Mac (`FontSize`) | 17 | 13 |
| `ChatView` composer and buttons on the Mac (`ControlHeight`) | 44 | 32 |
| Secondary text in `ChatView` and `DataGrid` (light) | `#6C6C70` | `#8A8A8E`, as a row's detail (Windows: `#616161`, dark `#CFCFCF`) |
| Quote text in `MarkdownView` | `#6C6C70`, dark `#AEAEB2` | `#8A8A8E`, dark `#98989F` |
| Rule in `MarkdownView` (light) | `#D1D1D6` | `#C6C6C8`, `#E8E8E8` on iPhone and iPad with iOS 26, as a section's separator |
| Weekday names in `Calendar` | `#8E8E93` | `#8A8A8E`, dark `#98989F` |
| Axis and column labels in `LineChart` and `ColumnChart` | `#86868B` or `#6D6D72`, dark `#8D8D93` | `#8A8A8E`, dark `#98989F` |
| Error text in `ChatView` | `#C62828`, dark `#FF6B6B` | the platform's red: `#FF3B30`, dark `#FF453A`; Material's on Android |
| Error in `CodeField` on Android | `#FF3B30`, dark `#FF453A` | `#B3261E`, dark `#F2B8B5` |

## Already in Spine

In the released packages for some time, and still written by hand in apps built before them.

| Delete in the app | Spine does it |
|---|---|
| An `IsLoading` / `HasError` / `IsEmpty` set of flags with a spinner, an error label and a retry button per page | `TaskState` and `StateView` ([Loading states](loading-states.md)) |
| Setting `Application.UserAppTheme` and saving the choice in `Preferences`; an accent kept in the app's own resources | `IThemeService` ([Theming](theming.md#the-users-choice)) |
| An `Entry` wrapped in a `Grid` with a label and a separator to look like a settings row | `SpineEntryRow` ([Rows](rows.md#spineentryrow)) |
| `HapticFeedback.Default.Perform(…)` calls, and platform code for a lighter tick | `Haptics` ([Haptics](haptics.md)) |
| `Application.Current.Windows[0].Page.DisplayActionSheet(…)` | `INavigationService.ShowActionsAsync` ([Menus](menus.md#action-sheets)) |
| A `TapGestureRecognizer` with hand-made press feedback (opacity or scale on `Pressed`) | `Tap.Command` ([Rows](rows.md#tapcommand)) |
| Four or six `Entry` boxes that move focus by hand for a pairing or verification code | `CodeField` ([Code field](code-field.md)) |
