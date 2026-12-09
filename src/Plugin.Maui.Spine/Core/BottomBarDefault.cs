namespace Plugin.Maui.Spine.Core;

/// <summary>When a page's bottom edge is Spine's to handle: the scroll-under-the-bottom-bar default (#657, #1013).</summary>
internal static class BottomBarDefault
{
    /// <summary>
    /// The page says nothing about its edges, or only what Spine does itself for a page that scrolls under the bottom
    /// bar: the bottom edge out of the safe area, the bottom as the scroll inset (on the attribute or in the defaults,
    /// as an app wrote before the default existed). A page that names any other set of edges keeps exactly that, and
    /// so does one that writes <see cref="PageEdges.All"/> or an empty scroll inset on its own attribute: a map under
    /// every bar, a page that lays itself out around the insets, a table that must end above the bar.
    /// </summary>
    /// <param name="scrollUnderBottomBar">The defaults' <c>ScrollUnderBottomBar</c>.</param>
    /// <param name="edgesSetOnPage">Whether the page's own attribute sets <c>SafeAreaEdges</c>.</param>
    /// <param name="edges">The resolved <c>SafeAreaEdges</c>: the attribute's, else the defaults'.</param>
    /// <param name="insetSetOnPage">Whether the page's own attribute sets <c>ScrollInset</c>.</param>
    /// <param name="inset">The resolved <c>ScrollInset</c>.</param>
    internal static bool LeavesBottomToSpine(bool scrollUnderBottomBar, bool edgesSetOnPage, PageEdges edges,
        bool insetSetOnPage, PageEdges inset) =>
        scrollUnderBottomBar
        && (edges == (PageEdges.All & ~PageEdges.Bottom) || (edges == PageEdges.All && !edgesSetOnPage))
        && (inset == PageEdges.Bottom || (inset == PageEdges.None && !insetSetOnPage));
}
