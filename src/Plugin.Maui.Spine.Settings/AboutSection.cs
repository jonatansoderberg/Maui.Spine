using System.Collections.ObjectModel;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Versioning;

namespace Plugin.Maui.Spine.Settings;

/// <summary>
/// The About section of a settings page (<c>docs/wiki/settings-pages.md</c>): the row "About &lt;app&gt;" that opens
/// <see cref="AboutSheet"/>, the app's own rows, and the Version row with the version and build id as its value
/// (<c>0.261031.412 (437245)</c>, from <c>Plugin.Maui.Spine.Versioning</c>) and the day of the build as its detail.
/// The texts follow the app's language.
/// </summary>
/// <example>
/// <code>
/// &lt;AboutSection&gt;
///     &lt;SpineRow Icon="mail.svg" Title="{String Settings.Feedback}" Command="{Binding SendFeedbackCommand}" /&gt;
/// &lt;/AboutSection&gt;
/// </code>
/// </example>
[ContentProperty(nameof(Rows))]
public sealed class AboutSection : ContentView
{
    private readonly SpineSection _section = new();
    private readonly SpineRow _about = new() { Icon = "spinesettingsinfo.svg" };
    private readonly SpineRow _version = new() { Icon = "spinesettingstag.svg" };
    private readonly ObservableCollection<View> _rows = [];

    /// <summary>Builds the section.</summary>
    public AboutSection()
    {
        SettingsStrings.EnsureRegistered();
        _about.Command = new Command(() => _ = OpenAboutAsync());
        _rows.CollectionChanged += (_, _) => Build();
        Build();
        Sync();
        Content = _section;
        Loaded += (_, _) =>
        {
            SpineStrings.Current.Changed -= OnLanguageChanged;
            SpineStrings.Current.Changed += OnLanguageChanged;
            Sync();
        };
        Unloaded += (_, _) => SpineStrings.Current.Changed -= OnLanguageChanged;
    }

    /// <summary>The app's own rows, between the About row and the Version row: Send feedback, Rate the app.</summary>
    public IList<View> Rows => _rows;

    private void Build()
    {
        _section.Rows.Clear();
        _section.Rows.Add(_about);
        foreach (var row in _rows)
            _section.Rows.Add(row);
        _section.Rows.Add(_version);
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => Sync();

    private void Sync()
    {
        _section.Header = SettingsStrings.Get("Spine.Settings.About");
        _about.Title = SettingsStrings.Get("Spine.Settings.AboutApp", SpineSettingsOptions.Current.ResolvedAppName);
        _version.Title = SettingsStrings.Get("Spine.Settings.Version");
        // major.yyMMdd.revision and the build id; the day only as the detail, since a time does not fit beside the version.
        _version.Value = SpineAppInfo.Version;
        _version.Detail = SpineAppInfo.BuildDateText(SpineStrings.Current.Culture);
    }

    private static Task OpenAboutAsync() =>
        IPlatformApplication.Current?.Services.GetService<INavigationService>() is { } navigation
            ? navigation.NavigateToAsync<AboutSheet>()
            : Task.CompletedTask;
}
