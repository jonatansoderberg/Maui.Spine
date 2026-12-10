namespace Plugin.Maui.Spine.Common;

/// <summary>Where a link came from.</summary>
public enum SpineLinkSource
{
    /// <summary>The system opened the app with it: a custom-scheme link, an app link, a widget's link.</summary>
    Url,

    /// <summary>The route of a notification the user opened.</summary>
    Notification,

    /// <summary>The app's own code, through <see cref="ISpineLinks.OpenAsync"/>.</summary>
    App,
}

/// <summary>
/// The app's link routes, for code that has a link of its own to follow: a scanned code, a notification's
/// route, a link in a message. Links the system opens the app with arrive here by themselves.
/// </summary>
public interface ISpineLinks
{
    /// <summary>
    /// Follows <paramref name="link"/>, a URL (<c>myapp://game/42</c>, <c>https://example.com/game/42</c>) or
    /// a path (<c>/game/42</c>), through the routes mapped in <c>UseSpine(o =&gt; o.Links…)</c>. Before the
    /// app's first page is in place it waits for it. Returns whether a route took the link.
    /// </summary>
    /// <param name="link">The URL or the path.</param>
    /// <param name="source">What the route's handler is told about where the link came from.</param>
    Task<bool> OpenAsync(string link, SpineLinkSource source = SpineLinkSource.App);
}

/// <summary>
/// A package's own links: asked about every URL the app is opened with, before the app's routes. Spine's
/// widgets package takes a widget's link this way. Register it as a service.
/// </summary>
public interface ISpineLinkHandler
{
    /// <summary>
    /// Takes <paramref name="link"/> when it is this handler's, and returns whether it did. Called on the
    /// main thread once the app's first page is in place. A link may carry a secret: do not log it.
    /// </summary>
    bool TryHandle(Uri link);
}
