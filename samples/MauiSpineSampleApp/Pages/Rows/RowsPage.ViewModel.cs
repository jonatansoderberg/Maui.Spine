using System.Collections.ObjectModel;
using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Presentation;

namespace MauiSpineSampleApp.Pages.Rows;

public partial class RowsPageViewModel : SampleViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WiFiState))]
    public partial bool WiFi { get; set; } = true;

    public string WiFiState => WiFi ? "Connected" : "Off";

    [ObservableProperty]
    public partial bool Notifications { get; set; }

    [ObservableProperty]
    public partial string Theme { get; set; } = "System";

    [ObservableProperty]
    public partial string LastTap { get; set; } = "Tap a row.";

    [ObservableProperty]
    public partial int CardTaps { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    public partial bool CanOpen { get; set; } = true;

    // The system colours of iOS Settings' icons.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BlueBadge), nameof(RedBadge), nameof(IndigoBadge), nameof(GrayBadge))]
    public partial bool Badges { get; set; } = true;

    public Color? BlueBadge => Badges ? Color.FromArgb("#007AFF") : null;
    public Color? RedBadge => Badges ? Color.FromArgb("#FF3B30") : null;
    public Color? IndigoBadge => Badges ? Color.FromArgb("#5856D6") : null;
    public Color? GrayBadge => Badges ? Color.FromArgb("#8E8E93") : null;

    [ObservableProperty]
    public partial SpineRowValuePlacement Placement { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SortByName), nameof(SortByDate), nameof(SortBySize))]
    public partial string SortBy { get; set; } = "Name";

    public bool SortByName => SortBy == "Name";
    public bool SortByDate => SortBy == "Date";
    public bool SortBySize => SortBy == "Size";

    private static readonly string[] Themes = ["System", "Light", "Dark"];

    public MenuItems AppearanceMenu { get; } =
    [
        new MenuPicker
        {
            new MenuAction("System") { IsChecked = true },
            new MenuAction("Light"),
            new MenuAction("Dark"),
        },
    ];

    // Each language in its own words, as the system's language lists do.
    public MenuItems LanguageMenu { get; } =
    [
        new MenuPicker
        {
            new MenuAction("System") { IsChecked = true },
            new MenuAction("English"),
            new MenuAction("Svenska"),
        },
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeyState), nameof(KeyStatus))]
    public partial bool HasKey { get; set; }

    public string KeyState => HasKey ? "Saved" : "Missing";
    public SpineRowStatus KeyStatus => HasKey ? SpineRowStatus.Ok : SpineRowStatus.NeedsAttention;

    [RelayCommand]
    private void ToggleKey() => HasKey = !HasKey;

    [RelayCommand]
    private Task ShowRowOptions()
    {
        var placement = new ChoiceGroup("Value placement",
        [
            new("Auto", "The platform's place: under the title on Android, at the end of the row elsewhere.", () => Placement = SpineRowValuePlacement.Auto),
            new("Trailing", "At the end of the row, as in iOS Settings.", () => Placement = SpineRowValuePlacement.Trailing),
            new("Below", "Under the title, as a preference's summary in Android's settings.", () => Placement = SpineRowValuePlacement.Below),
        ]);
        placement.Select((int)Placement);

        return ShowOptionsAsync("Rows",
            new ToggleOption("Icon badges", "White icons on coloured squares, as in iOS Settings (circles on Android). Off: the icon tinted with the accent.", () => Badges, value => Badges = value),
            placement,
            new ToggleOption("Rows can open", "Follows CanExecute of the rows' command: off, Account and Privacy give no press feedback and take no taps.", () => CanOpen, value => CanOpen = value));
    }

    [RelayCommand]
    private void Sort(string by) => SortBy = by;

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open(string what) => LastTap = $"Opened {what} at {DateTime.Now:HH:mm:ss}";

    [RelayCommand]
    private void CycleTheme()
    {
        Theme = Themes[(Array.IndexOf(Themes, Theme) + 1) % Themes.Length];
        LastTap = $"Theme choice: {Theme}";
    }

    [RelayCommand]
    private void TapCard() => CardTaps++;

    [ObservableProperty]
    public partial string? Email { get; set; }

    [ObservableProperty]
    public partial string? Password { get; set; }

    [ObservableProperty]
    public partial string SignInState { get; set; } = "Type an email and a password.";

    [RelayCommand]
    private void SignIn() => SignInState = string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(Password)
        ? "Both fields are needed."
        : $"Would sign in {Email} with a {Password.Length}-character password.";

    private static readonly RowsPlace[] MorePlaces =
    [
        new("Helsinki", "Finland"), new("Copenhagen", "Denmark"), new("Reykjavík", "Iceland"), new("Tallinn", "Estonia"),
    ];

    public ObservableCollection<RowsPlace> Places { get; } = [new("Stockholm", "Sweden"), new("Oslo", "Norway")];

    [ObservableProperty]
    public partial string LastPlace { get; set; } = "Tap a place.";

    [RelayCommand]
    private void OpenPlace(RowsPlace place) => LastPlace = $"Opened {place.Name} at {DateTime.Now:HH:mm:ss}";

    [RelayCommand]
    private Task ShowPlaceOptions() => ShowOptionsAsync("Places",
        new ChoiceGroup("Change the list",
        [
            new("Add", "Adds a place at the end: one row is made and put in.", () =>
            {
                if (MorePlaces.FirstOrDefault(p => !Places.Contains(p)) is { } next)
                    Places.Add(next);
            }),
            new("Remove first", "Takes the first row away, and its separator with it.", () =>
            {
                if (Places.Count > 0)
                    Places.RemoveAt(0);
            }),
            new("Move last first", "Moves a row without making it again.", () =>
            {
                if (Places.Count > 1)
                    Places.Move(Places.Count - 1, 0);
            }),
        ])
        { IsMultiple = true });

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VolumeText))]
    public partial double Volume { get; set; } = 0.6;

    public string VolumeText => $"{Volume:P0}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SensitivityText))]
    public partial double Sensitivity { get; set; } = 0.5;

    public string SensitivityText => $"{Sensitivity * 10:0.0}";

    [ObservableProperty]
    public partial string SliderSent { get; set; } = "Let go of a slider.";

    [RelayCommand]
    private void SendVolume() => SliderSent = $"Sent volume {VolumeText} at {DateTime.Now:HH:mm:ss}";

    [RelayCommand]
    private void SendSensitivity() => SliderSent = $"Sent sensitivity {SensitivityText} at {DateTime.Now:HH:mm:ss}";

    // The swatches start where the rows' titles do: the row's inset, its icon and the space after it.
    public Thickness SwatchPadding => new(
        SpineRowStyleOptions.Resolve(null).Padding.Left + SpineRowStyleOptions.Resolve(null).IconBadgeSize + SpineRowStyleOptions.Resolve(null).Spacing - 2,
        10, 12, 10);

    public IReadOnlyList<RowsSwatch> Swatches { get; }

    [ObservableProperty]
    public partial Color Accent { get; set; } = Color.FromArgb("#FF9500");

    public bool CanPickAnyColor => ColorPicker.IsSupported;

    public string ColorFooter => CanPickAnyColor
        ? "Any colour opens the system's colour picker; the well follows it while it is open."
        : "This platform has no colour picker of its own: the swatches are the choice.";

    public RowsPageViewModel()
    {
        Swatches =
        [
            .. new (string Name, string Hex)[]
            {
                ("Red", "#FF3B30"), ("Orange", "#FF9500"), ("Yellow", "#FFCC00"), ("Green", "#34C759"), ("Mint", "#00C7BE"),
                ("Teal", "#30B0C7"), ("Blue", "#007AFF"), ("Indigo", "#5856D6"), ("Purple", "#AF52DE"), ("Pink", "#FF2D55"),
            }.Select(s => new RowsSwatch(s.Name, Color.FromArgb(s.Hex), swatch => Accent = swatch.Color)),
        ];
        MarkSwatch();
    }

    partial void OnAccentChanged(Color value) => MarkSwatch();

    private void MarkSwatch()
    {
        foreach (var swatch in Swatches ?? [])
            swatch.IsSelected = swatch.Color.ToArgbHex() == Accent.ToArgbHex();
    }

    [RelayCommand]
    private async Task PickAnyColor()
    {
        var before = Accent;
        Accent = await ColorPicker.PickAsync(before, "Accent", changing: c => Accent = c) ?? before;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AlarmText))]
    public partial TimeSpan? AlarmTime { get; set; } = new TimeSpan(7, 30, 0);

    public string AlarmText => AlarmTime is { } time ? $"The alarm rings at {time:hh\\:mm}." : "No time picked.";
}

public sealed record RowsPlace(string Name, string Country);

public sealed partial class RowsSwatch(string name, Color color, Action<RowsSwatch> pick) : ObservableObject
{
    public string Name { get; } = name;
    public Color Color { get; } = color;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [RelayCommand]
    private void Pick() => pick(this);
}
