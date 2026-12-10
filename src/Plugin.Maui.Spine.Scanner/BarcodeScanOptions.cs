using System.Diagnostics.CodeAnalysis;
using Plugin.Maui.Spine.Barcodes;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Scanner;

/// <summary>What <see cref="BarcodeScannerPage"/> looks for, how it looks and how it opens.</summary>
public sealed record BarcodeScanOptions
{
    /// <summary>The standard symbologies to read; <see cref="BarcodeFormat.None"/> reads only <see cref="LightGrid"/>.</summary>
    public BarcodeFormat Formats { get; init; } = BarcodeFormat.All;

    /// <summary>A grid of lamps to read as well, such as <c>new LightGridOptions(12, 12)</c> for a word clock.</summary>
    [Experimental(LightGridReader.DiagnosticId)]
    public LightGridOptions? LightGrid { get; init; }

    /// <summary>The sheet's title, or <see langword="null"/> for the localised "Scan code".</summary>
    public string? Title { get; init; }

    /// <summary>
    /// White corners that breathe around the area to aim at: square for 2D codes and light grids,
    /// wide when <see cref="Formats"/> holds only linear codes. On by default.
    /// </summary>
    public bool ShowReticle { get; init; } = true;

    /// <summary>A text box at the bottom with <see cref="Prompt"/>; problems are shown there too. Off by default.</summary>
    public bool ShowPrompt { get; init; }

    /// <summary>The prompt's text, or <see langword="null"/> for the localised "Point the camera at the code".</summary>
    public string? Prompt { get; init; }

    /// <summary>
    /// On a hit, the frame that was read stops, and the code, marked in the accent colour (with its grid for a light
    /// grid), straightens from the angle it was read at to a flat code square to the screen in the middle of the aim
    /// corners and bursts towards the user while the frame fades; the sheet closes when that has finished, about half a
    /// second later. On by default; off returns at once.
    /// </summary>
    public bool ShowDetection { get; init; } = true;

    /// <summary>A torch button in the header when the camera has one. On by default.</summary>
    public bool ShowTorch { get; init; } = true;

    /// <summary>
    /// A short sound on a hit, next to the success haptic: the "Tink" system sound on iOS (muted by the silent switch)
    /// and the acknowledge tone on Android. On by default.
    /// </summary>
    public bool PlaySound { get; init; } = true;

    /// <summary>
    /// The sheet sizes the user can drag between, as <see cref="SheetDetent"/> names or percentages such as <c>"50%"</c>.
    /// Medium (half height) and full screen by default.
    /// </summary>
    public IReadOnlyList<string> Detents { get; init; } = [SheetDetent.Medium, SheetDetent.FullScreen];

    /// <summary>The size the sheet opens at, or <see langword="null"/> for the first of <see cref="Detents"/>.</summary>
    public string? InitialDetent { get; init; }

    /// <summary>Shows <see cref="BarcodeScannerView.Diagnostics"/> at the bottom, to see why a code is not read.</summary>
    public bool ShowDiagnostics { get; init; }

    /// <summary>
    /// Other ways to the same thing, as buttons under the camera: typing a code, pasting a link. A tap closes the sheet,
    /// which returns no value, and then runs the way's action. When the camera is off in Settings the buttons are the
    /// way on, under the localised Open Settings. Empty by default.
    /// </summary>
    /// <example>
    /// <code><![CDATA[
    /// new BarcodeScanOptions
    /// {
    ///     Formats = BarcodeFormat.QrCode,
    ///     Alternatives = [new("Enter host name and key", () => navigation.NavigateToAsync<AddDevicePage>())],
    /// }
    /// ]]></code>
    /// </example>
    public IReadOnlyList<ScanAlternative> Alternatives { get; init; } = [];
}

/// <summary>Another way than scanning, offered under the camera (<see cref="BarcodeScanOptions.Alternatives"/>).</summary>
/// <param name="Title">The button's text.</param>
/// <param name="Run">What the app does instead, run once the scanner sheet has closed.</param>
public sealed record ScanAlternative(string Title, Func<Task> Run);
