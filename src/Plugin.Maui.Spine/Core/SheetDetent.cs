namespace Plugin.Maui.Spine.Core;


/// <summary>
/// Describes a snap point (detent) for a bottom sheet.
/// Use the string constants (<see cref="Compact"/>, <see cref="Medium"/>, <see cref="Expanded"/>,
/// <see cref="FullScreen"/>) when specifying detents in a
/// <see cref="NavigableSheetAttribute"/>, or the static factory methods
/// (<see cref="FromPercentage"/>, <see cref="FromHeight"/>) at runtime.
/// </summary>
public sealed record SheetDetent
{
    /// <summary>Proportional height as a fraction of the container (0.0–1.0). <see langword="null"/> for absolute detents.</summary>
    public double? Percentage { get; }

    /// <summary>Absolute height in device-independent units. <see langword="null"/> for percentage detents.</summary>
    public double? AbsoluteHeight { get; }

    /// <summary>
    /// <see langword="true"/> for <see cref="FitContent"/>: the height is what the sheet's content needs, measured
    /// when the sheet opens and again when the content changes size.
    /// </summary>
    public bool IsFitContent { get; }

    private SheetDetent(double? percentage = null, double? absoluteHeight = null, bool fitContent = false)
    {
        Percentage = percentage;
        AbsoluteHeight = absoluteHeight;
        IsFitContent = fitContent;
    }

    // ── Named Keys (const — valid as attribute arguments) ──────────────────────

    /// <summary>Use in <c>[NavigableSheet(AllowedDetents = …)]</c> or <c>InitialDetent</c>.
    /// For absolute heights use the <c>"&lt;value&gt;px"</c> format, e.g. <c>"50px"</c>.</summary>
    public const string Compact    = "Compact";
    /// <summary>Medium snap height — approximately 50% of the container. Usable as an attribute string argument.</summary>
    public const string Medium     = "Medium";
    /// <summary>Expanded snap height — approximately 85% of the container. Usable as an attribute string argument.</summary>
    public const string Expanded   = "Expanded";
    /// <summary>Full-screen snap height — 100% of the container. Usable as an attribute string argument.</summary>
    public const string FullScreen = "FullScreen";
    /// <summary>
    /// As tall as the sheet's content needs: its header bar, the page's content at its natural height and the space
    /// under it, and no taller than the largest sheet. The height follows the content when it grows or shrinks, and
    /// content taller than the largest sheet scrolls (give the page a <see cref="ScrollView"/>). For a short sheet:
    /// a confirmation, a few choices, a form with two fields. A page whose content is a <see cref="CollectionView"/>
    /// has no natural height and opens at <see cref="Medium"/>, as the sheet does on Windows.
    /// Usable as an attribute string argument.
    /// </summary>
    public const string FitContent = "FitContent";

    // ── Static Presets ─────────────────────────────────────────────────────────

    /// <summary>Preset for <see cref="Compact"/> — 25% of the container height.</summary>
    public static readonly SheetDetent CompactDetent    = new(percentage: 0.25);
    /// <summary>Preset for <see cref="Medium"/> — 50% of the container height.</summary>
    public static readonly SheetDetent MediumDetent     = new(percentage: 0.50);
    /// <summary>Preset for <see cref="Expanded"/> — 85% of the container height.</summary>
    public static readonly SheetDetent ExpandedDetent   = new(percentage: 0.85);
    /// <summary>Preset for <see cref="FullScreen"/> — 100% of the container height.</summary>
    public static readonly SheetDetent FullScreenDetent = new(percentage: 1.00);
    /// <summary>Preset for <see cref="FitContent"/> — the height the sheet's content needs.</summary>
    public static readonly SheetDetent FitContentDetent = new(fitContent: true);

    // ── Factory Methods ────────────────────────────────────────────────────────

    /// <summary>
    /// Create a detent relative to the container height (0.0–1.0).
    /// </summary>
    public static SheetDetent FromPercentage(double percentage)
    {
        if (percentage <= 0 || percentage > 1)
            throw new ArgumentOutOfRangeException(nameof(percentage), "Percentage must be > 0 and <= 1.");

        return new(percentage: percentage);
    }

    /// <summary>
    /// Create a detent with absolute height in device units (pixels/DP depending on platform).
    /// </summary>
    public static SheetDetent FromHeight(double height)
    {
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height), "Height must be greater than zero.");

        return new(absoluteHeight: height);
    }

    // ── Parsing ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Parses a detent string from a <see cref="NavigableSheetAttribute"/>.
    /// <list type="bullet">
    ///   <item>Named presets: <c>"Compact"</c>, <c>"Medium"</c>, <c>"Expanded"</c>, <c>"FullScreen"</c>, <c>"FitContent"</c></item>
    ///   <item>Percentage: <c>"50%"</c> (value 1–100)</item>
    ///   <item>Absolute height: <c>"200px"</c></item>
    /// </list>
    /// </summary>
    public static bool TryParse(string? spec, out SheetDetent? detent)
    {
        detent = null;

        if (string.IsNullOrWhiteSpace(spec))
            return false;

        var s = spec.Trim();

        detent = s switch
        {
            Compact    => CompactDetent,
            Medium     => MediumDetent,
            Expanded   => ExpandedDetent,
            FullScreen => FullScreenDetent,
            FitContent => FitContentDetent,
            _ => null
        };

        if (detent is not null)
            return true;

        if (s.EndsWith('%') &&
            double.TryParse(s[..^1], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var pct) &&
            pct > 0 && pct <= 100)
        {
            detent = FromPercentage(pct / 100.0);
            return true;
        }

        if (s.EndsWith("px", StringComparison.OrdinalIgnoreCase) &&
            double.TryParse(s[..^2], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var px) &&
            px > 0)
        {
            detent = FromHeight(px);
            return true;
        }

        return false;
    }

    // ── Defaults ──────────────────────────────────────────────────────────────

    /// <summary>
    /// A sheet's detents with the app's defaults behind them (<c>SheetDefaults.AllowedDetents</c> and
    /// <c>InitialDetent</c>): a sheet that lists its own detents keeps them and opens at its own initial detent or its
    /// first; one that lists none takes the app's, and the app's initial detent unless it names one.
    /// </summary>
    internal static (string[] Allowed, string Initial) WithDefaults(IReadOnlyList<string>? allowed, string? initial,
        IReadOnlyList<string>? defaultAllowed, string? defaultInitial)
    {
        if (allowed is { Count: > 0 })
            return ([.. allowed], initial ?? string.Empty);

        return (defaultAllowed is { Count: > 0 } ? [.. defaultAllowed] : [],
            string.IsNullOrEmpty(initial) ? defaultInitial ?? string.Empty : initial);
    }

    /// <summary>
    /// The detents a sheet opens with: the entries of <paramref name="allowed"/> that parse, or
    /// <see cref="MediumDetent"/> alone when there are none, and <paramref name="initial"/> or else the first of them.
    /// </summary>
    internal static (IReadOnlyList<SheetDetent> Allowed, SheetDetent Selected) Resolve(IReadOnlyList<string>? allowed, string? initial)
    {
        var parsed = new List<SheetDetent>();
        foreach (var spec in allowed ?? [])
        {
            if (TryParse(spec, out var detent))
                parsed.Add(detent!);
        }

        if (parsed.Count == 0)
            parsed.Add(MediumDetent);

        return (parsed, TryParse(initial, out var chosen) ? chosen! : parsed[0]);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary><see langword="true"/> when the detent is defined as a proportional height.</summary>
    public bool IsPercentage => Percentage.HasValue;
    /// <summary><see langword="true"/> when the detent is defined as an absolute height.</summary>
    public bool IsAbsolute => AbsoluteHeight.HasValue;

    /// <summary>Returns a human-readable representation of this detent (e.g. <c>"Percent(50%)"</c> or <c>"Height(300px)"</c>).</summary>
    public override string ToString()
    {
        if (IsPercentage) return $"Percent({Percentage:P0})";
        if (IsAbsolute) return $"Height({AbsoluteHeight}px)";
        if (IsFitContent) return FitContent;
        return "Invalid";
    }
}