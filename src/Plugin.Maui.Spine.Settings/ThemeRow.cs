using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Settings;

/// <summary>
/// The Appearance row of a settings page: a menu with System, Light and Dark that sets the app's theme through
/// <see cref="IThemeService"/>, which remembers the choice. A <see cref="SpineRow"/> with its icon, title and menu
/// filled in; an <c>Icon</c> or <c>Title</c> the app sets wins.
/// </summary>
/// <example>
/// <code>
/// &lt;SpineSection Header="{String Settings.Display}"&gt;
///     &lt;ThemeRow /&gt;
///     &lt;LanguageRow Languages="en,sv" /&gt;
/// &lt;/SpineSection&gt;
/// </code>
/// </example>
public sealed class ThemeRow : SpineRow
{
    private readonly MenuPicker _picker;
    private string? _title;

    /// <summary>Builds the row.</summary>
    public ThemeRow()
    {
        SettingsStrings.EnsureRegistered();
        Icon = "spinesettingstheme.svg";
        _picker = new MenuPicker(new Command(Pick))
        {
            new MenuAction("", "spinesettingsauto.svg") { CommandParameter = AppTheme.Unspecified },
            new MenuAction("", "spinesettingsweather1.svg") { CommandParameter = AppTheme.Light },
            new MenuAction("", "spinesettingsweather1n.svg") { CommandParameter = AppTheme.Dark },
        };
        // The menu last: a row reads its menu's selection when it gets the menu, and follows it once it is on screen.
        Sync();
        Menu = [_picker];
        Loaded += (_, _) =>
        {
            Unsubscribe();
            SpineStrings.Current.Changed += OnChanged;
            if (Theme is { } theme)
                theme.Changed += OnChanged;
            Sync();
        };
        Unloaded += (_, _) => Unsubscribe();
    }

    private static IThemeService? Theme => IPlatformApplication.Current?.Services.GetService<IThemeService>();

    private void Unsubscribe()
    {
        SpineStrings.Current.Changed -= OnChanged;
        if (Theme is { } theme)
            theme.Changed -= OnChanged;
    }

    private void Pick(object? theme)
    {
        if (theme is AppTheme picked && Theme is { } service)
            service.Current = picked;
        Sync();
    }

    private void OnChanged(object? sender, EventArgs e) => Sync();

    private void Sync()
    {
        SettingsStrings.Follow(ref _title, Title, SettingsStrings.Get("Spine.Settings.Appearance"), text => Title = text);
        foreach (var action in _picker.Items)
            action.Title = SettingsStrings.Get($"Spine.Settings.Theme.{(AppTheme)action.CommandParameter! switch { AppTheme.Light => "Light", AppTheme.Dark => "Dark", _ => "System" }}");
        var current = Theme?.Current ?? AppTheme.Unspecified;
        _picker.Selected = _picker.Items.First(a => Equals(a.CommandParameter, current));
    }
}
