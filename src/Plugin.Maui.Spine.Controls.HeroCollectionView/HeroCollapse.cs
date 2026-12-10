namespace Plugin.Maui.Spine.Controls;

/// <summary>The numbers of a hero header's collapse; no views, so they can be tested.</summary>
internal static class HeroCollapse
{
    // The share of the collapse at which the hero's own title starts to fade under a header bar,
    // and at which it has gone: before the bar's title arrives over the last points.
    private const double TitleFadeStart = 0.5;
    private const double TitleFadeEnd   = 0.85;

    /// <summary>The compact height: the page's own when it set one, else the header bar's, else the default.</summary>
    public static double CompactHeight(bool isSet, double minHeight, double? headerBarHeight) =>
        isSet || headerBarHeight is not > 0 ? minHeight : headerBarHeight.Value;

    /// <summary>How far the header has closed, 0 to 1; <paramref name="currentHeight"/> is negative before the first layout.</summary>
    public static double Progress(double maxHeight, double currentHeight, double collapseZone) =>
        currentHeight >= 0 && collapseZone > 0
            ? Math.Round(Math.Clamp((maxHeight - currentHeight) / collapseZone, 0, 1), 3)
            : 0;

    /// <summary>The hero's own title: under a header bar it is out before the bar's title comes in.</summary>
    public static double TitleOpacity(double progress, bool underHeaderBar) =>
        underHeaderBar ? 1 - Math.Clamp((progress - TitleFadeStart) / (TitleFadeEnd - TitleFadeStart), 0, 1) : 1;
}
