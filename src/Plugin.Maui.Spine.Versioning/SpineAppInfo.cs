using System.Globalization;

namespace Plugin.Maui.Spine.Versioning;

/// <summary>
/// The app's version as the build set it (<c>major.yyMMdd.revision</c> and a build id), for the settings
/// page's Version row, a feedback mail or a log line.
/// </summary>
/// <remarks>
/// Read from the platform's app manifest through <see cref="AppInfo"/>, so nothing is compiled into the app
/// and a new build id costs no rebuild of its code.
/// </remarks>
public static class SpineAppInfo
{
    /// <summary>The version with the build id: <c>0.261031.412 (437245)</c>.</summary>
    public static string Version => VersionText.Version(AppInfo.Current.VersionString, AppInfo.Current.BuildString);

    /// <summary>
    /// When the app was built, in local time, from the build id (minutes since 1 January 2026 UTC).
    /// <see langword="null"/> when the app's build number is not a build id.
    /// </summary>
    public static DateTime? BuildDate => VersionText.BuildTime(AppInfo.Current.BuildString)?.ToLocalTime();

    /// <summary>
    /// The day of the build as the Version row's detail, <c>31 Oct 2026</c>, in <paramref name="culture"/>
    /// (the current culture when left out). Empty when <see cref="BuildDate"/> is <see langword="null"/>.
    /// </summary>
    public static string BuildDateText(CultureInfo? culture = null) =>
        BuildDate is { } built ? VersionText.Day(built, culture ?? CultureInfo.CurrentCulture) : "";
}
