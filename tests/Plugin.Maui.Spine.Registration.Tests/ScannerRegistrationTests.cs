using Microsoft.Extensions.DependencyInjection;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Scanner;
using Xunit;

namespace Plugin.Maui.Spine.Registration.Tests;

public class ScannerRegistrationTests
{
    /// <summary>What <c>UseSpine()</c> does for the scanner: registers its options, then runs the package's module.</summary>
    static SpineOptions UseSpine(MauiAppBuilder builder)
    {
        var options = new SpineOptions();
        builder.Services.AddSingleton(options);
        builder.UseSpineScanner();
        return options;
    }

    static int Count<T>(MauiAppBuilder builder) => builder.Services.Count(static d => d.ServiceType == typeof(T));

    static void AssertRegisteredOnce(MauiAppBuilder builder, SpineOptions options)
    {
        Assert.Equal(1, Count<IBarcodeScanner>(builder));
        Assert.Equal(1, Count<BarcodeScannerPage>(builder));
        Assert.Equal(1, Count<BarcodeScannerPageViewModel>(builder));
        Assert.Single(options.Assemblies, typeof(ScannerExtensions).Assembly);
    }

    [Fact]
    public void UseSpine_alone_registers_the_scan_sheet()
    {
        var builder = MauiApp.CreateBuilder();

        AssertRegisteredOnce(builder, UseSpine(builder));
    }

    [Fact]
    public void UseSpineScanner_before_UseSpine_registers_the_scan_sheet()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseSpineScanner();

        AssertRegisteredOnce(builder, UseSpine(builder));
    }

    [Fact]
    public void UseSpineScanner_after_UseSpine_registers_the_scan_sheet_once()
    {
        var builder = MauiApp.CreateBuilder();
        var options = UseSpine(builder);
        builder.UseSpineScanner();

        AssertRegisteredOnce(builder, options);
    }
}
