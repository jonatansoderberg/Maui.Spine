using Plugin.Maui.Spine.Extensions;

namespace MauiSpineSampleApp.Pages.Remote;

public partial class KeyFocusPageViewModel(INavigationService navigation) : SampleViewModel
{
    [ObservableProperty]
    public partial string Status { get; set; } = KeyFocus.IsSupported
        ? "Move with a remote's D-pad or a keyboard's arrows and Tab; OK or Enter opens a tile."
        : "KeyFocus.IsSupported is false here: the tiles work by touch and take no focus. With a keyboard the page still sees its keys.";

    [ObservableProperty]
    public partial string LastKey { get; set; } = "No key yet.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VolumeTitle))]
    public partial bool TakesSideKeys { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VolumeTitle))]
    public partial int Volume { get; set; } = 5;

    public string VolumeTitle => TakesSideKeys ? $"◀  {Volume}  ▶" : $"Volume {Volume}";

    [RelayCommand]
    private void Open(string name) => Status = $"Opened {name}.";

    [RelayCommand]
    private void ToggleSideKeys()
    {
        TakesSideKeys = !TakesSideKeys;
        Status = TakesSideKeys ? "Left and right change the volume now. OK gives them back." : "Left and right move the focus again.";
    }

    [RelayCommand]
    private Task OpenPage() => navigation.NavigateToAsync<Haptics.HapticsPage>();

    [RelayCommand]
    private Task OpenSheet() => navigation.NavigateToAsync<SmallSheetPage>();

    public bool OnKey(KeyPress key)
    {
        if (key.IsDown)
        {
            var name = key.Key == SpineKey.Other && key.Text is { } text ? $"\"{text}\"" : $"{key.Key}";
            LastKey = key.IsRepeat ? $"{name}, held ({key.RepeatCount})" : name;
        }

        if (!TakesSideKeys || key.Key is not (SpineKey.Left or SpineKey.Right))
            return false;

        if (key.IsDown)
            Volume = Math.Clamp(Volume + (key.Key == SpineKey.Right ? 1 : -1), 0, 10);

        return true;
    }
}
