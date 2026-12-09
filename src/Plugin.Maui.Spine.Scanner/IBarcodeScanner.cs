using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Scanner;

/// <summary>
/// Scans one code with the ready-made sheet (<see cref="BarcodeScannerPage"/>). Registered by
/// <c>UseSpine()</c> in an app that references this package; ask for it in a view model's constructor.
/// </summary>
/// <example>
/// <code><![CDATA[
/// public partial class PairViewModel(IBarcodeScanner scanner) : ViewModelBase
/// {
///     [RelayCommand]
///     private async Task Scan()
///     {
///         if (await scanner.ScanAsync(new() { Formats = BarcodeFormat.QrCode }) is { } code)
///             await PairAsync(code.Value);
///     }
/// }
/// ]]></code>
/// </example>
public interface IBarcodeScanner
{
    /// <summary>
    /// Whether this device has a camera the scanner can use (<see cref="BarcodeScannerView.IsSupported"/>),
    /// so an app can hide its scan button where scanning cannot work.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Opens the scan sheet and returns the code it read, or <see langword="null"/> when the user closed
    /// the sheet without one.
    /// </summary>
    /// <param name="options">What to read and how the sheet looks; <see langword="null"/> reads every standard code.</param>
    Task<BarcodeScanResult?> ScanAsync(BarcodeScanOptions? options = null);
}

internal sealed class BarcodeScanner(INavigationService navigation) : IBarcodeScanner
{
    public bool IsSupported => BarcodeScannerView.IsSupported;

    public async Task<BarcodeScanResult?> ScanAsync(BarcodeScanOptions? options = null)
    {
        var scan = await navigation.NavigateToWithResultAsync<BarcodeScannerPage, BarcodeScanOptions, BarcodeScanResult>(
            options ?? new BarcodeScanOptions());
        return scan is { IsSuccess: true, Value: { } code } ? code : null;
    }
}
