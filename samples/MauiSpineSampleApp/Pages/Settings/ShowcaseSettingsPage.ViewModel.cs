using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Versioning;

namespace MauiSpineSampleApp.Pages.Settings;

// "Showcase" in the name: the reference app's SettingsPage (templates/spine-app) is compiled into this app too.
public partial class ShowcaseSettingsPageViewModel : ViewModelBase
{
    private const string FeedbackUrl = "https://github.com/jonatansoderberg/Maui.Spine/issues/new";

    private readonly IThemeService _theme;
    private readonly ISpineStrings _strings;

    public ShowcaseSettingsPageViewModel(IThemeService theme, ISpineStrings strings)
    {
        _theme = theme;
        _strings = strings;

        Accents = [.. SampleAccent.All.Select(a => new AccentSwatch(a))];

        // The swatches show the accent as it looks in the current theme, which System changes by itself.
        WhileVisible(() =>
        {
            SyncPickers();
            _theme.Changed += OnThemeChanged;
            _strings.Changed += OnThemeChanged;
            Application.Current!.RequestedThemeChanged += OnRequestedThemeChanged;
        }, () =>
        {
            _theme.Changed -= OnThemeChanged;
            _strings.Changed -= OnThemeChanged;
            Application.Current!.RequestedThemeChanged -= OnRequestedThemeChanged;
        });
        SyncPickers();
    }

    /// <summary>The accents as colour discs, one tap to pick.</summary>
    public IReadOnlyList<AccentSwatch> Accents { get; }

    public string? AccentName => Accents.FirstOrDefault(a => Equals(a.Accent.Accent, _theme.Accent))?.Name;

    /// <summary>The accent in use in the current theme: what the colour well shows and the disc with the ring has.</summary>
    [ObservableProperty]
    public partial Color? AccentColor { get; private set; }

    /// <summary>iOS and the Mac have a colour picker of their own; elsewhere the swatches are the choice.</summary>
    public bool CanPickAnyColor => ColorPicker.IsSupported;

    public bool HasNoColorPicker => !CanPickAnyColor;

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
        var dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        foreach (var swatch in Accents)
            swatch.Name = _strings[$"Settings.Accent.{swatch.Accent.Name}"];
        // No accent set = the sample's own, which is the disc without one (Blue).
        var current = _theme.Accent is { } accent
            ? (accent.Light, accent.Dark)
            : Accents.Where(a => a.Accent.Accent is null).Select(a => (a.Accent.Light, a.Accent.Dark)).FirstOrDefault();
        AccentColor = dark ? current.Dark : current.Light;
        OnPropertyChanged(nameof(AccentName));
    }

    // The Showcase is open source, so feedback is an issue on its repository rather than a mail.
    [RelayCommand]
    private Task SendFeedback() =>
        Launcher.Default.OpenAsync($"{FeedbackUrl}?title={Uri.EscapeDataString($"{AppInfo.Current.Name} {SpineAppInfo.Version}: ")}");
}

/// <summary>One accent on the settings page: a disc with the accent's two colours and its name in the app's language.</summary>
public sealed class AccentSwatch(SampleAccent accent) : ColorSwatch(accent.Light, accent.Name, accent.Dark)
{
    public SampleAccent Accent { get; } = accent;
}
