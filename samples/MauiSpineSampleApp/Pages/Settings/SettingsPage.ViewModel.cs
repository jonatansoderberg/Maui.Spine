using System.Globalization;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Controls;

namespace MauiSpineSampleApp.Pages.Settings;

public partial class SettingsPageViewModel : ViewModelBase
{
    private const string FeedbackUrl = "https://github.com/jonatansoderberg/Maui.Spine/issues/new";

    private readonly INavigationService _navigation;
    private readonly IThemeService _theme;
    private readonly ISpineStrings _strings;
    private readonly MenuPicker _themePicker;
    private readonly MenuPicker _languagePicker;

    public SettingsPageViewModel(INavigationService navigation, IThemeService theme, ISpineStrings strings)
    {
        _navigation = navigation;
        _theme = theme;
        _strings = strings;

        // Titles come from the strings in SyncPickers, so they follow the language.
        _themePicker = new MenuPicker(PickThemeCommand)
        {
            new MenuAction("", "auto.svg") { CommandParameter = AppTheme.Unspecified },
            new MenuAction("", "weather1.svg") { CommandParameter = AppTheme.Light },
            new MenuAction("", "weather1n.svg") { CommandParameter = AppTheme.Dark },
        };

        ThemeMenu = [_themePicker];

        // "Same as the system" first, then each language under its own name, which is not translated.
        _languagePicker = new MenuPicker(PickLanguageCommand) { new MenuAction("") { CommandParameter = "" } };
        foreach (var language in Languages)
            _languagePicker.Add(new MenuAction(NativeName(language)) { CommandParameter = language });
        LanguageMenu = [_languagePicker];
        Accents = [.. SampleAccent.All.Select(a => new AccentSwatch(a))];

        // The swatches show the accent as it looks in the current theme, which System changes by itself.
        WhileVisible(() =>
        {
            SyncPickers();
            _theme.Changed += OnThemeChanged;
            Application.Current!.RequestedThemeChanged += OnRequestedThemeChanged;
        }, () =>
        {
            _theme.Changed -= OnThemeChanged;
            Application.Current!.RequestedThemeChanged -= OnRequestedThemeChanged;
        });
        SyncPickers();
    }

    public MenuItems ThemeMenu { get; }

    public MenuItems LanguageMenu { get; }

    /// <summary>The languages the sample has a strings document for.</summary>
    private static readonly string[] Languages = ["en", "sv"];

    /// <summary>The accents as colour discs, one tap to pick.</summary>
    public IReadOnlyList<AccentSwatch> Accents { get; }

    public string? AccentName => Accents.FirstOrDefault(a => Equals(a.Accent.Accent, _theme.Accent))?.Name;

    /// <summary>The accent in use in the current theme: what the colour well shows and the disc with the ring has.</summary>
    [ObservableProperty]
    public partial Color? AccentColor { get; private set; }

    /// <summary>iOS and the Mac have a colour picker of their own; elsewhere the swatches are the choice.</summary>
    public bool CanPickAnyColor => ColorPicker.IsSupported;

    public bool HasNoColorPicker => !CanPickAnyColor;

    // major.yyMMdd.revision and the build id, minutes since 2026-01-01 UTC (Version.props).
    public string Version => $"{AppInfo.Current.VersionString} ({AppInfo.Current.BuildString})";

    // The day only: a time does not fit beside the version. Abbreviated months end in a dot in some languages.
    public string BuildDate => int.TryParse(AppInfo.Current.BuildString, out var minutes)
        ? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(minutes).ToLocalTime().ToString("d MMM yyyy", _strings.Culture).Replace(".", "")
        : "";

    [RelayCommand]
    private void PickTheme(AppTheme theme) => _theme.Current = theme;

    // The store remembers the choice; no choice (null) follows the system and forgets the stored one.
    [RelayCommand]
    private void PickLanguage(string language)
    {
        _strings.Language = language.Length == 0 ? null : CultureInfo.GetCultureInfo(language);
        SyncPickers();
    }

    private static string NativeName(string language)
    {
        var culture = CultureInfo.GetCultureInfo(language);
        return culture.TextInfo.ToTitleCase(culture.NativeName);
    }

    [RelayCommand]
    private void PickAccent(AccentSwatch swatch) => _theme.Accent = swatch.Accent.Accent;

    // The app follows the picker while it is open; closing it without a pick puts the accent back.
    [RelayCommand]
    private async Task PickAnyColor()
    {
        var before = _theme.Accent;
        var picked = await ColorPicker.PickAsync(AccentColor, _strings["Settings.Accent"],
            changing: color => _theme.Accent = new SpineAccent(color));
        _theme.Accent = picked is null ? before : new SpineAccent(picked);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => SyncPickers();

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e) => SyncPickers();

    private void SyncPickers()
    {
        foreach (var action in _themePicker.Items)
            action.Title = _strings[$"Settings.Theme.{(AppTheme)action.CommandParameter! switch { AppTheme.Light => "Light", AppTheme.Dark => "Dark", _ => "System" }}"];
        _themePicker.Selected = _themePicker.Items.First(a => Equals(a.CommandParameter, _theme.Current));

        _languagePicker.Items[0].Title = _strings["Settings.Language.System"];
        var chosen = _strings.Language?.TwoLetterISOLanguageName ?? "";
        _languagePicker.Selected = _languagePicker.Items.FirstOrDefault(a => Equals(a.CommandParameter, chosen))
            ?? _languagePicker.Items[0];

        var dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        foreach (var swatch in Accents)
            swatch.Name = _strings[$"Settings.Accent.{swatch.Accent.Name}"];
        // No accent set = the sample's own, which is the disc without one (Blue).
        var current = _theme.Accent is { } accent
            ? (accent.Light, accent.Dark)
            : Accents.Where(a => a.Accent.Accent is null).Select(a => (a.Accent.Light, a.Accent.Dark)).FirstOrDefault();
        AccentColor = dark ? current.Dark : current.Light;
        OnPropertyChanged(nameof(AccentName));
        OnPropertyChanged(nameof(BuildDate));
    }

    [RelayCommand]
    private Task OpenAbout() => _navigation.NavigateToAsync<AboutPage>();

    // The Showcase is open source, so feedback is an issue on its repository rather than a mail.
    [RelayCommand]
    private Task SendFeedback() =>
        Launcher.Default.OpenAsync($"{FeedbackUrl}?title={Uri.EscapeDataString($"{AppInfo.Current.Name} {Version}: ")}");
}

/// <summary>One accent on the settings page: a disc with the accent's two colours and its name in the app's language.</summary>
public sealed class AccentSwatch(SampleAccent accent) : ColorSwatch(accent.Light, accent.Name, accent.Dark)
{
    public SampleAccent Accent { get; } = accent;
}
