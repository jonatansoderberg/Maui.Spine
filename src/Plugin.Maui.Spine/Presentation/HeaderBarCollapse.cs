namespace Plugin.Maui.Spine.Presentation;

/// <summary>Where a header bar's parts come in as a page scrolls; no views, so it can be tested.</summary>
internal static class HeaderBarCollapse
{
    /// <summary>
    /// The offset at which the bar's background starts to fade in. The page's own
    /// <c>HeaderBar.ScrollEdgeStart</c> when it set one; else, for a page that has only a photo or a
    /// hero under the bar until its header has collapsed (<paramref name="waitsForCollapse"/>), so
    /// late that the background is in as the collapse ends, with the bar's title; else the first
    /// point of scroll.
    /// </summary>
    public static double ScrollEdgeStart(bool isSet, double start, double collapseDistance, double fadeLength, bool waitsForCollapse) =>
        isSet || !waitsForCollapse ? start : Math.Max(collapseDistance - fadeLength, 0);
}
