namespace Plugin.Maui.Spine.Core;

/// <summary>
/// Which value a desktop setting takes: the platform's own option when it is set, else the one under
/// <c>options.Desktop</c>, else the platform's default.
/// </summary>
internal static class DesktopSetting
{
    public static T Resolve<T>(T? platform, T? common, T fallback) where T : struct => platform ?? common ?? fallback;

    public static T? Resolve<T>(T? platform, T? common) where T : struct => platform ?? common;

    /// <summary>Text: an empty platform value counts as not set.</summary>
    public static string Resolve(string? platform, string? common, string fallback = "") =>
        !string.IsNullOrEmpty(platform) ? platform : !string.IsNullOrEmpty(common) ? common : fallback;
}
