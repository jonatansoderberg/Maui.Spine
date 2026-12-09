using Plugin.Maui.Spine.Services;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// The static face of <c>IThemeService</c> for controls that subscribe in their constructor,
/// before dependency injection is reachable. Works without <c>UseSpine</c> too: the tracker then
/// follows the application's theme and <see cref="Plugin.Maui.Spine.Common.SpineStrings"/> itself.
/// </summary>
public static class SpineTheme
{
    /// <summary>
    /// Bumped on every change, of the theme or of the accent. A control that repaints itself compares the version it painted at
    /// with this one to decide whether it missed a change while detached.
    /// </summary>
    public static int Version => ThemeTracker.Version;

    /// <summary>
    /// Runs <paramref name="onChanged"/> after every theme or accent change while <paramref name="view"/> is
    /// attached to a window, and once when it is attached again if the theme changed meanwhile.
    /// </summary>
    /// <remarks>
    /// The subscription lives exactly as long as the view: Spine holds it weakly and the view holds
    /// it through its own <see cref="Element.HandlerChanged"/> handler. Nothing is unsubscribed
    /// by hand and an abandoned page is collected together with its subscriptions. The callback is
    /// not run at registration; paint the initial state yourself.
    /// </remarks>
    public static void Track(VisualElement view, Action onChanged) => ThemeTracker.Track(view, onChanged);

    /// <summary>
    /// The app's accent for <paramref name="theme"/>: <c>IThemeService.Accent</c> when one is
    /// set, otherwise the app's own colour resources (<c>Primary</c>, and <c>PrimaryDark</c> in dark
    /// mode when there is one, or the keys configured in <c>SpineThemeOptions</c>).
    /// <see langword="null"/> when the app declares no accent; a control then uses its own default.
    /// </summary>
    /// <remarks>
    /// A control that paints with it repaints through <see cref="Track"/>, which runs after an
    /// accent change as well as after a theme change.
    /// </remarks>
    public static Color? GetAccent(AppTheme theme)
    {
        var resources = Application.Current?.Resources;
        var (lightKey, darkKey) = AccentKeys?.Invoke() ?? ("Primary", "PrimaryDark");

        return (theme == AppTheme.Dark ? ReadColor(resources, darkKey) : null)
            ?? ReadColor(resources, lightKey);
    }

    /// <summary>
    /// The resource keys of the light and the dark accent. Set by the main package's theme service from
    /// <c>SpineThemeOptions</c>; unset, an app without <c>UseSpine</c> is read by the MAUI template's keys.
    /// </summary>
    internal static Func<(string? Light, string? Dark)>? AccentKeys { get; set; }

    internal static Color? ReadColor(ResourceDictionary? resources, string? key) =>
        key is not null && resources is not null && resources.TryGetValue(key, out var value) && value is Color color
            ? color
            : null;
}
