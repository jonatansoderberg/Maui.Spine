using Plugin.Maui.Spine.Common;

namespace MauiSpineSampleApp.Pages.Settings;

public partial class AboutPageViewModel(ISpineStrings _strings) : ViewModelBase
{
    private string? _loaded;

    [ObservableProperty]
    public partial string Text { get; set; } = "";

    // A sheet waits for OnAppearingAsync, so the file is read after the sheet is up.
    public override Task OnAppearingAsync(NavigationDirection navigationDirection)
    {
        if (_loaded != _strings.Culture.TwoLetterISOLanguageName)
            _ = LoadAsync(_strings.Culture.TwoLetterISOLanguageName);
        return base.OnAppearingAsync(navigationDirection);
    }

    // about.sv.md for Swedish; a language without a file of its own gets about.md.
    private async Task LoadAsync(string language)
    {
        var translated = $"about.{language}.md";
        var name = await FileSystem.AppPackageFileExistsAsync(translated) ? translated : "about.md";
        await using var stream = await FileSystem.OpenAppPackageFileAsync(name);
        using var reader = new StreamReader(stream);
        Text = await reader.ReadToEndAsync(PageLifetime);
        _loaded = language;
    }
}
