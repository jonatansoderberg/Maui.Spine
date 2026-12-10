using System.Reflection;

// What the linked registration files touch outside themselves, in the shape the packages have it.

namespace Plugin.Maui.Spine.Core
{
    public sealed class SpineOptions
    {
        public IList<Assembly> Assemblies { get; } = [];

        public SpineOptions AddAssembly(Assembly assembly)
        {
            Assemblies.Add(assembly);
            return this;
        }
    }
}

namespace Plugin.Maui.Spine.Svg
{
    public static class SvgStandIn
    {
        public static MauiAppBuilder UseSpineEmbeddedSvgImages(this MauiAppBuilder builder, params Assembly[] assemblies) => builder;
    }
}

namespace Plugin.Maui.Spine.Scanner
{
    public sealed class BarcodeScannerPage;

    public sealed class BarcodeScannerPageViewModel;

    public interface IBarcodeScanner;

    public sealed class BarcodeScanner : IBarcodeScanner;

    public static class ScannerViewExtensions
    {
        public static MauiAppBuilder UseSpineScannerView(this MauiAppBuilder builder) => builder;
    }
}
