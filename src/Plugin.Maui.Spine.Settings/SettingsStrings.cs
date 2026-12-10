using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.Settings;

/// <summary>The package's text (keys <c>Spine.Settings.*</c>); an app's own string with the same key wins.</summary>
internal static class SettingsStrings
{
    private static int _registered;

    public static void EnsureRegistered()
    {
        if (Interlocked.Exchange(ref _registered, 1) == 0)
            SpineStrings.Current.AddDefaults(new EmbeddedXmlStringProvider(typeof(SettingsStrings).Assembly));
    }

    public static string Get(string key)
    {
        EnsureRegistered();
        return SpineStrings.Current[key];
    }

    public static string Get(string key, params object?[] args)
    {
        EnsureRegistered();
        return SpineStrings.Current.Get(key, args);
    }

    /// <summary>
    /// Sets a text the package gives a row, unless the app gave the row its own: <paramref name="given"/> is what
    /// the package set last, so a text that is still that one (or none) follows the language.
    /// </summary>
    public static void Follow(ref string? given, string? current, string text, Action<string> set)
    {
        if (!string.IsNullOrEmpty(current) && current != given)
            return;
        given = text;
        set(text);
    }
}
