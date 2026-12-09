using System.Runtime.CompilerServices;
using Plugin.Maui.Spine.Scanner;

// These types moved to Plugin.Maui.Spine.Scanner.Core, so the camera view comes without the main package.
// An assembly compiled against their old home resolves them through these.
[assembly: TypeForwardedTo(typeof(BarcodeScannerView))]
[assembly: TypeForwardedTo(typeof(BarcodeScanResult))]
[assembly: TypeForwardedTo(typeof(ScannerProblem))]
[assembly: TypeForwardedTo(typeof(BarcodeDetectedEventArgs))]
[assembly: TypeForwardedTo(typeof(ScannerProblemEventArgs))]
#if IOS || MACCATALYST || ANDROID
[assembly: TypeForwardedTo(typeof(BarcodeScannerViewHandler))]
#endif
#if IOS || MACCATALYST
[assembly: TypeForwardedTo(typeof(ScannerPreviewView))]
#endif
