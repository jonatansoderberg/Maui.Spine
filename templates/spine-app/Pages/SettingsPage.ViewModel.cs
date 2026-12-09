using System.Globalization;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Versioning;

namespace MyApp.Pages;

public partial class SettingsPageViewModel : ViewModelBase
{
    // The languages the app has a strings document for (Resources/Strings).
    private static readonly string[] Languages = ["en", "sv"];

    private readonly IThemeService _theme;
    private readonly ISpineStrings _strings;
    private readonly MenuPicker _themePicker;
    private readonly MenuPicker _languagePicker;

    public SettingsPageViewModel(IThemeService theme, ISpineStrings strings)
    {
        _theme = theme;
        _strings = strings;

        // The titles are set in Sync, so they follow the language.
        _themePicker = new MenuPicker(PickThemeCommand)
        {
            new MenuAction("", "Auto.svg") { CommandParameter = AppTheme.Unspecified },
            new MenuAction("", "Weather1.svg") { CommandParameter = AppTheme.Light },
            new MenuAction("", "Weather1n.svg") { CommandParameter = AppTheme.Dark },
        };
        ThemeMenu = [_themePicker];

        // "Same as the system" first, then each language under its own name, which is not translated.
        _languagePicker = new MenuPicker(PickLanguageCommand) { new MenuAction("") { CommandParameter = "" } };
        foreach (var language in Languages)
            _languagePicker.Add(new MenuAction(NativeName(language)) { CommandParameter = language });
        LanguageMenu = [_languagePicker];

        Sync();
    }

    public MenuItems ThemeMenu { get; }

    public MenuItems LanguageMenu { get; }

    // major.yyMMdd.revision and the build id, set by the build (Plugin.Maui.Spine.Versioning).
    public string Version => SpineAppInfo.Version;

    public string BuildDate => SpineAppInfo.BuildDateText(_strings.Culture);

    // The theme service remembers the choice and applies it at the next start.
    [RelayCommand]
    private void PickTheme(AppTheme theme)
    {
        _theme.Current = theme;
        Sync();
    }

    // So does the string store; no language (null) follows the system.
    [RelayCommand]
    private void PickLanguage(string language)
    {
        _strings.Language = language.Length == 0 ? null : CultureInfo.GetCultureInfo(language);
        Sync();
    }

    private void Sync()
    {
        foreach (var action in _themePicker.Items)
            action.Title = _strings[$"Settings.Theme.{(AppTheme)action.CommandParameter! switch { AppTheme.Light => "Light", AppTheme.Dark => "Dark", _ => "System" }}"];
        _themePicker.Selected = _themePicker.Items.First(a => Equals(a.CommandParameter, _theme.Current));

        _languagePicker.Items[0].Title = _strings["Settings.Language.System"];
        var chosen = _strings.Language?.TwoLetterISOLanguageName ?? "";
        _languagePicker.Selected = _languagePicker.Items.FirstOrDefault(a => Equals(a.CommandParameter, chosen))
            ?? _languagePicker.Items[0];

        OnPropertyChanged(nameof(BuildDate));
    }

    private static string NativeName(string language)
    {
        var culture = CultureInfo.GetCultureInfo(language);
        return culture.TextInfo.ToTitleCase(culture.NativeName);
    }
}
