namespace Plugin.Maui.Spine.Settings;

/// <summary>What <c>builder.UseSpineSettings(options => …)</c> sets for the About sheet and the About section.</summary>
public sealed class SpineSettingsOptions
{
    /// <summary>
    /// The app's name in "About &lt;app&gt;", on the row and as the sheet's title. <see langword="null"/> (default) is the
    /// app's display name (<c>AppInfo.Current.Name</c>).
    /// </summary>
    public string? AppName { get; set; }

    /// <summary>
    /// The About text's file name in the app package without its extension: <c>about</c> (default) reads
    /// <c>about.sv.md</c> in Swedish when the app has it and <c>about.md</c> otherwise (<c>Resources/Raw</c>).
    /// </summary>
    public string AboutFile { get; set; } = "about";

    internal string ResolvedAppName => string.IsNullOrEmpty(AppName) ? AppInfo.Current.Name : AppName;

    internal static SpineSettingsOptions Current =>
        IPlatformApplication.Current?.Services.GetService<SpineSettingsOptions>() ?? Fallback;

    private static readonly SpineSettingsOptions Fallback = new();
}
