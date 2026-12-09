using Plugin.Maui.Spine.Barcodes;

namespace Plugin.Maui.Spine.Scanner;

/// <summary>A code the camera read.</summary>
/// <param name="Value">The decoded text.</param>
/// <param name="Format">The symbology it was read as.</param>
/// <param name="IsLightGrid">Read by the light-grid reader (a code shown by lamps), not the platform's barcode reader.</param>
public sealed record BarcodeScanResult(string Value, BarcodeFormat Format, bool IsLightGrid = false)
{
    /// <summary>
    /// The code's corners in the <see cref="BarcodeScannerView"/>, in device-independent units, in the order the reader
    /// found them (top-left, top-right, bottom-right, bottom-left of the code); empty when the reader gave none.
    /// </summary>
    public IReadOnlyList<Point> Corners { get; init; } = [];

    /// <summary>For a light grid, its lamps across and down, to draw the grid over <see cref="Corners"/>.</summary>
    public (int Columns, int Rows)? Grid { get; init; }

    /// <summary>For a light grid, which lamps were lit, [column, row], as the reader saw them.</summary>
    internal bool[,]? Cells { get; init; }
}

/// <summary>A hit from a frame, before its corners are placed in the view: pixels in the analysed image.</summary>
internal sealed record FrameHit(BarcodeScanResult Result, System.Numerics.Vector2[] Corners, float ImageWidth, float ImageHeight);

/// <summary>Why a <see cref="BarcodeScannerView"/> is not scanning.</summary>
public enum ScannerProblem
{
    /// <summary>The user said no to the camera, or turned it off in Settings.</summary>
    PermissionDenied,

    /// <summary>No camera, or none the scanner can use.</summary>
    NoCamera,

    /// <summary>The system took the camera away: a call, another app, split view.</summary>
    Interrupted,

    /// <summary>No frame for two seconds; the scanner is restarting the camera.</summary>
    NoFrames,

    /// <summary>Anything else; <see cref="ScannerProblemEventArgs.Message"/> has the details.</summary>
    Failed,
}

public sealed class BarcodeDetectedEventArgs(BarcodeScanResult result) : EventArgs
{
    public BarcodeScanResult Result { get; } = result;
}

/// <summary>A problem started (<see cref="Problem"/> set) or cleared (<see langword="null"/>).</summary>
public sealed class ScannerProblemEventArgs(ScannerProblem? problem, string? message) : EventArgs
{
    public ScannerProblem? Problem { get; } = problem;

    /// <summary>Text to show the user, localised; for a missing platform declaration, the developer's fix.</summary>
    public string? Message { get; } = message;
}
