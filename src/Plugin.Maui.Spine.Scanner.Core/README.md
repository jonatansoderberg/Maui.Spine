# Plugin.Maui.Spine.Scanner.Core

Camera barcode scanning for .NET MAUI, without the main package: `BarcodeScannerView`. Vision reads the standard codes on iOS and Mac Catalyst, ML Kit on Android. When `LightGrid` is set, a light-grid reader runs next to them and reads a code shown by a grid of lamps, such as a 12 × 12 word clock; that reader is experimental (`SPINELIGHTGRID001`, see [Experimental](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/packages.md#experimental)). It depends on `Plugin.Maui.Spine.Barcodes` and `Plugin.Maui.Spine.Common` only, so an app that does not run Spine can use it.

```bash
dotnet add package Plugin.Maui.Spine.Scanner.Core
```

```csharp
builder.UseMauiApp<App>().UseSpineScannerView();   // UseSpine() registers it in a Spine app
```

```xml
<ContentPage xmlns:scanner="clr-namespace:Plugin.Maui.Spine.Scanner;assembly=Plugin.Maui.Spine.Scanner.Core">
    <scanner:BarcodeScannerView Formats="QrCode" DetectedCommand="{Binding FoundCommand}" />
</ContentPage>
```

`BarcodeScannerView.IsSupported` says whether the device has a camera the scanner can use, without asking for permission. `ProblemChanged` reports why the view is not scanning, with a text to show.

The app declares the camera on Apple platforms: `NSCameraUsageDescription` in Info.plist. The view says so if it is missing. On Android the package declares `android.permission.CAMERA` itself, and needs API 23 or later.

The ready-made scan sheet and `IBarcodeScanner`, which opens it and returns the code, are in `Plugin.Maui.Spine.Scanner`, which builds on this package and needs the main package.

Platforms: iOS, Mac Catalyst and Android (API 23+). Windows is not supported yet.

## Documentation

- [Barcodes and scanning](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/barcodes.md)
- [All packages](https://github.com/jonatansoderberg/Maui.Spine#packages)
