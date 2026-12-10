using System.Globalization;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Settings;

/// <summary>
/// The Language row of a settings page: a menu with "Same as the system" first and then each language of
/// <see cref="Languages"/> under its own name, which is not translated. The choice goes to the string store
/// (<see cref="ISpineStrings.Language"/>), which remembers it; "Same as the system" forgets it. A
/// <see cref="SpineRow"/> with its icon, title and menu filled in; an <c>Icon</c> or <c>Title</c> the app sets wins.
/// </summary>
/// <example>
/// <code>
/// &lt;LanguageRow Languages="en,sv" /&gt;
/// </code>
/// </example>
public sealed class LanguageRow : SpineRow
{
    /// <summary>Bindable property for <see cref="Languages"/>.</summary>
    public static readonly BindableProperty LanguagesProperty = BindableProperty.Create(
        nameof(Languages), typeof(string), typeof(LanguageRow), null,
        propertyChanged: static (b, _, _) => ((LanguageRow)b).BuildMenu());

    private MenuPicker _picker = new();
    private string? _title;

    /// <summary>Builds the row.</summary>
    public LanguageRow()
    {
        SettingsStrings.EnsureRegistered();
        Icon = "spinesettingsglobe.svg";
        BuildMenu();
        Loaded += (_, _) =>
        {
            SpineStrings.Current.Changed -= OnChanged;
            SpineStrings.Current.Changed += OnChanged;
            Sync();
        };
        Unloaded += (_, _) => SpineStrings.Current.Changed -= OnChanged;
    }

    /// <summary>
    /// The languages the app has a strings document for, as language codes separated by commas: <c>"en,sv"</c>.
    /// </summary>
    public string? Languages
    {
        get => (string?)GetValue(LanguagesProperty);
        set => SetValue(LanguagesProperty, value);
    }

    private void BuildMenu()
    {
        _picker = new MenuPicker(new Command(Pick)) { new MenuAction("") { CommandParameter = "" } };
        foreach (var language in (Languages ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            _picker.Add(new MenuAction(NativeName(language)) { CommandParameter = language });
        // The menu last: a row reads its menu's selection when it gets the menu, and follows it once it is on screen.
        Sync();
        Menu = [_picker];
    }

    private static string NativeName(string language)
    {
        try
        {
            var culture = CultureInfo.GetCultureInfo(language);
            return culture.TextInfo.ToTitleCase(culture.NativeName);
        }
        catch (CultureNotFoundException)
        {
            return language;
        }
    }

    // No choice (null) follows the system and forgets the stored one.
    private void Pick(object? language)
    {
        if (language is string code)
            SpineStrings.Current.Language = code.Length == 0 ? null : CultureInfo.GetCultureInfo(code);
        Sync();
    }

    private void OnChanged(object? sender, EventArgs e) => Sync();

    private void Sync()
    {
        if (_picker.Items.Count == 0)
            return;
        SettingsStrings.Follow(ref _title, Title, SettingsStrings.Get("Spine.Settings.Language"), text => Title = text);
        _picker.Items[0].Title = SettingsStrings.Get("Spine.Settings.Language.System");
        var chosen = SpineStrings.Current.Language?.TwoLetterISOLanguageName ?? "";
        _picker.Selected = _picker.Items.FirstOrDefault(a => Equals(a.CommandParameter, chosen)) ?? _picker.Items[0];
    }
}
