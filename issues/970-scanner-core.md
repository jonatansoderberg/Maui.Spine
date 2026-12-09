# Issue #970 — Scanner: the camera view without the core, and an IBarcodeScanner service

**GitHub:** https://github.com/jonatansoderberg/Maui.Spine/issues/970
**Branch:** issue/970-scanner-core
**Status:** Completed

Step F1 of the out-of-the-box plan (#924, `docs/plans/out-of-the-box.md`), decided "split now".

## Plan

`Plugin.Maui.Spine.Scanner` references the core for its scan sheet alone. Split it the way Biometrics is split:
`Plugin.Maui.Spine.Scanner.Core` with the view, the camera handlers and the readers, on `.Barcodes` and `.Common`
only, and `Plugin.Maui.Spine.Scanner` with the sheet, on the core and `Scanner.Core`. Namespaces stay and the moved
types are forwarded, so an app that references `Scanner` only upgrades. Add `IBarcodeScanner` for the call every
scanning app repeats.

## Changes

- **New project `src/Plugin.Maui.Spine.Scanner.Core`** (the MAUI frameworks, root namespace
  `Plugin.Maui.Spine.Scanner`). References `Plugin.Maui.Spine.Barcodes`, `Plugin.Maui.Spine.Common` and, on Android,
  CameraX and ML Kit. Android minimum 23, as before.
- **Moved with `git mv`, unchanged but for one doc comment:** `BarcodeScannerView.cs`, `FrameReader.cs`,
  `ScannerStrings.cs`, `Android/BarcodeScannerViewHandler.Android.cs`, `Apple/BarcodeScannerViewHandler.Apple.cs`,
  `Resources/Strings/strings.xml` and `strings.sv.xml`, and `BarcodeScanResult.cs` without `BarcodeScanOptions`.
- **`BarcodeScanOptions`** is a file of its own in `Plugin.Maui.Spine.Scanner`: it describes the sheet and uses the
  core's `SheetDetent`.
- **`ScannerViewExtensions.UseSpineScannerView()`** in `Scanner.Core` registers the camera handlers and the strings.
  `UseSpineScanner()` calls it and adds the sheet and `IBarcodeScanner`. Both are declared as `SpineModule`s, so
  `UseSpine()` runs them; the generated registration of the Showcase lists both.
- **`IBarcodeScanner`** (`Plugin.Maui.Spine.Scanner`): `ScanAsync(BarcodeScanOptions? options = null)` opens the
  sheet and returns the `BarcodeScanResult`, or `null` when the user closed it; `IsSupported` is
  `BarcodeScannerView.IsSupported`. Registered as a singleton by `UseSpineScanner()`.
- **Type forwards** in `Plugin.Maui.Spine.Scanner/TypeForwards.cs`: `BarcodeScannerView`, `BarcodeScanResult`,
  `ScannerProblem`, `BarcodeDetectedEventArgs`, `ScannerProblemEventArgs`; `BarcodeScannerViewHandler` where it
  exists (iOS, Mac Catalyst, Android) and `ScannerPreviewView` on iOS and Mac Catalyst.
- **`build/Plugin.Maui.Spine.Scanner.Core.props`** declares the module and the XAML namespace
  (`Plugin.Maui.Spine.Scanner` in the assembly `Plugin.Maui.Spine.Scanner.Core`), so `<BarcodeScannerView>` still
  resolves unprefixed in an app on Spine.
- **Showcase:** the Barcodes page takes `IBarcodeScanner` instead of `INavigationService`, and its code example
  shows the service.
- **Docs:** `barcodes.md` (the service, a section "The view without Spine"), `packages.md`, `upgrading.md`, the
  README's package table, both packages' READMEs, the `spine-setup` and `spine-controls` skills.
- **Wired:** `Spine.slnx`, `Spine.Packages.slnf` (the workflows build and pack that filter).
- **Plan:** F1 and F2 are marked done.

## Decisions

- **The name `UseSpineScannerView()`** and its class `ScannerViewExtensions` are mine. `ScannerExtensions` had to
  stay in `Plugin.Maui.Spine.Scanner` with `UseSpineScanner()`, so the core half needed another class name.
- **The strings stay in one document, in `Scanner.Core`,** although three keys (`Title`, `Prompt`, `Torch`) are the
  sheet's. The sheet reads them through `InternalsVisibleTo`. Splitting the document would move keys an app may have
  overridden between two providers for no gain; the keys are unchanged.
- **`ScanSound` and `TorchSupport` stay in `Plugin.Maui.Spine.Scanner`:** only the sheet uses them.
- **`IBarcodeScanner` returns `BarcodeScanResult?`, not `NavigationResult<BarcodeScanResult>`.** Every call site read
  in the apps tests `IsSuccess` and the value together and treats everything else as "no code". The navigation call
  still works for a caller that wants the outcome in full, and the wiki says so.
- **`IsSupported` is on the service too,** so a view model that has the service needs no static call. It returns
  the view's static value.
- **The service is registered only under Spine** (inside the block that registers the sheet): it navigates.
- **`Scanner.Core` does not reference the base package.** The view and the handlers use neither the theme nor Reduce
  Motion; the sheet does, through the core.

## Checked

- **Builds:** `Plugin.Maui.Spine.Scanner` (and with it `Scanner.Core`, the core and Barcodes) for `net10.0-ios`,
  `net10.0-android` and `net10.0-maccatalyst`: no errors, no new warnings. The Showcase for `net11.0-ios`: no
  errors. Nothing else in the repository references the Scanner.
- **Dependencies:** `obj/project.assets.json` of `Scanner.Core` lists `Plugin.Maui.Spine.Barcodes` and
  `Plugin.Maui.Spine.Common` for the three targets, and not `Plugin.Maui.Spine`, WinUIEx or CommunityToolkit.Mvvm.
- **Forwards:** a metadata reader compared the public types and member names of the released
  `Plugin.Maui.Spine.Scanner` 0.261209.1716 with the new assemblies, per target: 4 types still defined, 7 forwarded
  on iOS and Mac Catalyst, 6 on Android, every forward resolves to a public type in `Scanner.Core`, 0 members gone.
  The released Windows assembly's 9 public types were checked the same way against the forwards that are not
  conditional: 4 defined, 5 forwarded.
- **Tests:** `Plugin.Maui.Spine.Barcodes.Tests` 35 passed. No test project references the Scanner.
- **Showcase on the iPhone 17 Pro simulator** (no camera): the Barcodes page opens, so `IBarcodeScanner` resolves;
  it shows "IBarcodeScanner.IsSupported is false"; "Scan a code" opens the sheet with its localised title and the
  problem text from `Scanner.Core`'s strings ("This device has no camera to scan with."); closing it shows
  "Canceled", the service's `null`.

Not checked:

- **Windows.** It cannot be built here and CI is off, so the release workflow is the first Windows build. Read
  instead: the two handler files are wholly inside `#if IOS || MACCATALYST` and `#if ANDROID`; on Windows
  `Scanner.Core` compiles `BarcodeScannerView` (its `IsSupported` and the torch have an `#else` that returns
  false), `FrameReader`, `BarcodeScanResult`, `ScannerStrings` and `ScannerViewExtensions` (the handler line is
  inside `#if IOS || MACCATALYST || ANDROID`); `TypeForwards.cs` guards the two types that do not exist there;
  `ScanSound` and `TorchSupport` in `Scanner` have their `#else`. The new project takes its target frameworks from
  `$(SpineMauiTargetFrameworks)`, which adds Windows on a Windows machine.
- A real scan: no device with a camera was used. Android and Mac Catalyst were built, not run.
- A packed app: the packages were not packed and consumed from a feed; the build props were exercised through the
  Showcase's project references.
- An app that references `Scanner.Core` alone was not built.
