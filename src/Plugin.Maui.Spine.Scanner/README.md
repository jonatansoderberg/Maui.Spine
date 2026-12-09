# Plugin.Maui.Spine.Scanner

Camera barcode scanning for .NET MAUI apps on Spine: a ready-made scan sheet with breathing aim corners, a burst when a code is read, a sound, a torch and a size chosen per scan, `IBarcodeScanner` to open it, and `BarcodeScannerView` for a page of the app's own. Vision reads the standard codes on iOS and Mac Catalyst, ML Kit on Android. When `LightGrid` is set, a light-grid reader runs next to them and reads a code shown by a grid of lamps, such as a 12 × 12 word clock; that reader is experimental (`SPINELIGHTGRID001`, see [Experimental](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/packages.md#experimental)).

```bash
dotnet add package Plugin.Maui.Spine.Scanner
```

```csharp
builder
    .UseSpine();   // registers the scanner too
```

```csharp
public partial class PairViewModel(IBarcodeScanner scanner) : ViewModelBase
{
    [RelayCommand]
    private async Task Scan()
    {
        // null when the user closed the sheet
        if (await scanner.ScanAsync(new() { Formats = BarcodeFormat.QrCode, LightGrid = new LightGridOptions(12, 12) }) is { } code)
            await PairAsync(code.Value);
    }
}
```

```xml
<BarcodeScannerView Formats="QrCode" DetectedCommand="{Binding FoundCommand}" />
```

The app declares the camera on Apple platforms: `NSCameraUsageDescription` in Info.plist. The view says so if it is missing. On Android the package declares `android.permission.CAMERA` itself, and needs API 23 or later.

The view, its camera handlers and the readers are in `Plugin.Maui.Spine.Scanner.Core`, which this package brings and forwards its types to. An app without the main package references that package alone.

Platforms: iOS, Mac Catalyst and Android (API 23+). Windows is not supported yet.

## Documentation

- [Barcodes and scanning](https://github.com/jonatansoderberg/Maui.Spine/blob/master/docs/wiki/barcodes.md)
- [All packages](https://github.com/jonatansoderberg/Maui.Spine#packages)
