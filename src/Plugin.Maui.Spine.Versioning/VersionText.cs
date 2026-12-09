using System.Globalization;

namespace Plugin.Maui.Spine.Versioning;

/// <summary>The text and date maths behind <see cref="SpineAppInfo"/>, without MAUI types so it can be tested.</summary>
internal static class VersionText
{
    /// <summary>What a build id counts from: minutes since this moment.</summary>
    public static readonly DateTime Epoch = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// <c>0.261031.412 (437245)</c> from the platform's version and build number.
    /// </summary>
    /// <remarks>
    /// Windows gives the version's fourth part as the build number. In an unpackaged app that part is the
    /// build id (<c>0.261031.412.437245</c>), shown once, in brackets. In an MSIX package it is the revision
    /// (<c>0.26.1031.412</c>), part of the version, which is then shown as it is.
    /// </remarks>
    public static string Version(string version, string build)
    {
        if (build.Length == 0)
            return version;

        if (version.EndsWith("." + build, StringComparison.Ordinal) && version.Count(c => c == '.') == 3)
        {
            if (BuildTime(build) is null)
                return version;

            version = version[..^(build.Length + 1)];
        }

        return $"{version} ({build})";
    }

    /// <summary>
    /// The moment a build id stands for, in UTC, or <see langword="null"/> when the number is not a build id:
    /// one from before the scheme existed (October 2026), which a build number set by hand or a commit
    /// count is, or one a century ahead, which a date written as a number is.
    /// </summary>
    public static DateTime? BuildTime(string build) =>
        int.TryParse(build, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) && minutes is >= 400_000 and < 50_000_000
            ? Epoch.AddMinutes(minutes)
            : null;

    /// <summary><c>31 Oct 2026</c>; abbreviated months end in a dot in some languages (Swedish "okt."), left out.</summary>
    public static string Day(DateTime day, CultureInfo culture) =>
        day.ToString("d MMM yyyy", culture).Replace(".", "");
}
