using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.Presentation;

namespace Plugin.Maui.Spine.Settings;

/// <summary>
/// The app's About page as a sheet: the markdown file <c>about.md</c> in the app package (<c>Resources/Raw</c>), or
/// <c>about.&lt;language&gt;.md</c> when the app has one for the language in use, under the title "About &lt;app&gt;".
/// Closed with the sheet's own close button. <see cref="AboutSection"/> opens it; an app can too:
/// <c>navigation.NavigateToAsync&lt;AboutSheet&gt;()</c>.
/// </summary>
[NavigableSheet(AllowedDetents = [SheetDetent.Expanded, SheetDetent.FullScreen])]
public sealed class AboutSheet : SpinePage<AboutSheetViewModel>
{
    /// <summary>Builds the sheet.</summary>
    public AboutSheet()
    {
        var markdown = new MarkdownView { Padding = HeaderBarConstants.PagePadding, Margin = new Thickness(0, 8, 0, 0) };
        markdown.SetBinding(MarkdownView.TextProperty, static (AboutSheetViewModel vm) => vm.Text);
        Content = new ScrollView { Content = markdown };
    }
}

/// <summary>The About sheet's view model: the title and the text, in the app's language.</summary>
public sealed class AboutSheetViewModel : ViewModelBase
{
    private readonly ISpineStrings _strings;
    private readonly SpineSettingsOptions _options;
    private string? _loaded;
    private string _text = "";

    /// <summary>Creates the view model.</summary>
    public AboutSheetViewModel(ISpineStrings strings, SpineSettingsOptions options)
    {
        _strings = strings;
        _options = options;
        Title = SettingsStrings.Get("Spine.Settings.AboutApp", options.ResolvedAppName);
        WhileVisible(() => _strings.Changed += OnLanguageChanged, () => _strings.Changed -= OnLanguageChanged);
    }

    /// <summary>The About text, as markdown.</summary>
    public string Text
    {
        get => _text;
        private set => SetProperty(ref _text, value);
    }

    /// <inheritdoc />
    // A sheet waits for OnAppearingAsync, so the file is read after the sheet is up.
    public override Task OnAppearingAsync(NavigationDirection navigationDirection)
    {
        Reload();
        return base.OnAppearingAsync(navigationDirection);
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => Reload();

    private void Reload()
    {
        Title = SettingsStrings.Get("Spine.Settings.AboutApp", _options.ResolvedAppName);
        var language = _strings.Culture.TwoLetterISOLanguageName;
        if (_loaded != language)
            _ = LoadAsync(language);
    }

    // about.sv.md for Swedish; a language without a file of its own gets about.md.
    private async Task LoadAsync(string language)
    {
        try
        {
            var translated = $"{_options.AboutFile}.{language}.md";
            var name = await FileSystem.AppPackageFileExistsAsync(translated) ? translated : $"{_options.AboutFile}.md";
            await using var stream = await FileSystem.OpenAppPackageFileAsync(name);
            using var reader = new StreamReader(stream);
            Text = await reader.ReadToEndAsync(PageLifetime);
            _loaded = language;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            System.Diagnostics.Debug.WriteLine($"[Spine] AboutSheet: no {_options.AboutFile}.md in the app package (Resources/Raw).");
        }
    }
}
