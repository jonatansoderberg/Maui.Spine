namespace Plugin.Maui.Spine.Core;

/// <summary>
/// A list with a header of its own that collapses as the list scrolls, for a page whose header bar lies
/// over it (<c>HeaderBar = Overlay</c>). Spine's header bar follows a scroll source that implements
/// this: it tells the hero how tall the bar is, and brings its own title and background in as the hero
/// closes. <c>HeroCollectionView</c> implements it.
/// </summary>
public interface IHeaderBarHero
{
    /// <summary>How far the header collapses, in points: its open height less its compact height.</summary>
    double CollapseDistance { get; }

    /// <summary>
    /// How far the header has collapsed, from 0 to <see cref="CollapseDistance"/>. Not the scroll offset:
    /// a header that comes back when the list scrolls up reports that it has.
    /// </summary>
    double CollapseOffset { get; }

    /// <summary>Raised when <see cref="CollapseOffset"/>, <see cref="CollapseDistance"/>, <see cref="Backdrop"/> or <see cref="BackdropColor"/> changes.</summary>
    event EventHandler? CollapseChanged;

    /// <summary>The image in the header, which the bar's buttons are tinted for, or <see langword="null"/> without one.</summary>
    Image? Backdrop { get; }

    /// <summary>The plain colour of a header without an image, which the bar's buttons are tinted for, or <see langword="null"/>.</summary>
    Color? BackdropColor { get; }

    /// <summary>
    /// Set by Spine: the height of the status bar and the header bar that lie over the header, or
    /// <see langword="null"/> when no bar does. The compact header is that tall unless the page chose a height.
    /// </summary>
    double? HeaderBarHeight { get; set; }

    /// <summary>
    /// Set by Spine: how far the bar's own background is in, 0 to 1. A header that would cover it
    /// fades out as it comes. Stays 0 under a transparent bar, which keeps the compact header behind it.
    /// </summary>
    double HeaderBarBackgroundProgress { get; set; }
}
