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

    /// <summary>The accents as colour swatches, one tap to pick.</summary>
    public IReadOnlyList<AccentSwatch> Accents { get; }

    public string? AccentName => Accents.FirstOrDefault(a => a.IsSelected)?.Name;

    /// <summary>The accent in use in the current theme: what the colour well shows.</summary>
    [ObservableProperty]
    public partial Color? AccentColor { get; private set; }

    /// <summary>iOS and the Mac have a colour picker of their own; elsewhere the swatches are the choice.</summary>
    public bool CanPickAnyColor => ColorPicker.IsSupported;

    public bool HasNoColorPicker => !CanPickAnyColor;

    // The swatches start where the rows' titles do: the row's inset, its icon and the space after it.
    public Thickness SwatchPadding
    {
        get
        {
            var row = SpineRowStyleOptions.Resolve(null);
            return new(row.Padding.Left + row.IconBadgeSize + row.Spacing - 2, 10, 12, 10);
        }
    }

    // major.yyMMdd.revision and the build id, minutes since 2026-01-01 UTC (Version.props).
    public string Version => $"{AppInfo.Current.VersionString} ({AppInfo.Current.BuildString})";

    // The day only: a time does not fit beside the version. Abbreviated months end in a dot in some languages.
    public string BuildDate => int.TryParse(AppInfo.Current.BuildString, out var minutes)
        ? new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMinutes(minutes).ToLocalTime().ToString("d MMM yyyy", _strings.Culture).Replace(".", "")
        : "";

    [RelayCommand]
    private void PickTheme(AppTheme theme) => _theme.Current = theme;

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

        var dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        foreach (var swatch in Accents)
            swatch.Update(Equals(swatch.Accent.Accent, _theme.Accent), dark, _strings);
        AccentColor = _theme.Accent is { } accent
            ? dark ? accent.Dark : accent.Light
            : Accents.FirstOrDefault(a => a.IsSelected)?.Color;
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

/// <summary>One accent on the settings page: its colour in the current theme, and whether it is the one in use.</summary>
public sealed partial class AccentSwatch(SampleAccent accent) : ObservableObject
{
    public SampleAccent Accent { get; } = accent;

    /// <summary>The accent's name in the app's language.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    public partial string Name { get; private set; } = accent.Name;

    [ObservableProperty]
    public partial Brush? Fill { get; private set; }

    public Color? Color { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Description))]
    public partial bool IsSelected { get; private set; }

    /// <summary>What a screen reader says: the name, and that it is the one in use.</summary>
    [ObservableProperty]
    public partial string Description { get; private set; } = accent.Name;

    public void Update(bool selected, bool dark, ISpineStrings strings)
    {
        Name = strings[$"Settings.Accent.{Accent.Name}"];
        IsSelected = selected;
        Color = dark ? Accent.Dark : Accent.Light;
        Fill = new SolidColorBrush(Color);
        Description = selected ? strings.Get("Settings.Accent.Selected", Name) : Name;
    }
}
