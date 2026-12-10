using System.Collections.ObjectModel;
using System.ComponentModel;
using MauiSpineSampleApp.Pages.HeaderBar;
using Plugin.Maui.Spine.Controls;
using Plugin.Maui.Spine.Extensions;

namespace MauiSpineSampleApp.Pages.Hero;

public partial class HeroPageViewModel : SampleViewModel
{
    static readonly string[] Palette = ["#29335C", "#669BBC", "#A8C686", "#F3A712", "#E4572E", "#7B2D26"];

    readonly ChoiceGroup _hero, _bar, _image, _height, _reorder;

    public HeroPageViewModel()
    {
        _hero = new("Hero",
        [
            new("Photo", "HeaderImageSource: a photo from the top of the screen, under the status bar and the header bar. The bar's buttons are tinted for the part of the photo behind them.", () => Photo = true),
            new("Plain", "HeaderBackgroundColor in place of a photo: a plain surface with the title on it.", () => Photo = false),
        ]);

        _bar = new("Bar",
        [
            new("Platform", "HeaderBarBackground.Auto, the default: the platform's own bar and the page's title come in as the hero closes, and the hero's header fades out under them.", () => HeaderBarBackground = HeaderBarBackground.Auto),
            new("Hero kept", "HeaderBarBackground.Transparent: the compact hero stays behind the bar, and HeaderOverlayContent lays a blur over it.", () => HeaderBarBackground = HeaderBarBackground.Transparent),
        ]);

        _image = new("Image",
        [
            new("Center", "The photo stays centred in the part of the header that is still showing, so the compact header shows its middle. The default.", () => ImageCollapse = HeroImageCollapse.Center),
            new("Slide", "The photo moves up with the header, so the compact header shows its bottom edge.", () => ImageCollapse = HeroImageCollapse.Slide),
        ]);

        _height = new("Height",
        [
            new("Short", "HeaderMaxHeight 220.", () => HeaderMaxHeight = 220),
            new("Medium", "HeaderMaxHeight 320.", () => HeaderMaxHeight = 320),
            new("Tall", "HeaderMaxHeight 440.", () => HeaderMaxHeight = 440),
        ]);

        _reorder = new("Reorder",
        [
            new("Off", "Rows stay where they are.", () => ReorderMode = ReorderMode.Off),
            new("On", "Reorder.Mode=\"LongPress\": hold a row until it lifts and drag it to a new place. Spine moves the item in the ObservableCollection.", () => ReorderMode = ReorderMode.LongPress),
        ]);

        _hero.Select(0);
        _bar.Select(0);
        _image.Select(0);
        _height.Select(1);
        _reorder.Select(0);

        // The first row is the page itself: the example card with its options and code.
        Rows = [this, .. Enumerable.Range(1, 30).Select(i => new Swatch(
            $"Row {i}",
            "Scroll up and watch the photo as the header collapses.",
            Color.FromArgb(Palette[i % Palette.Length])))];
    }

    // A collection the list can move items in when a row is dragged.
    public ObservableCollection<object> Rows { get; }

    public IReadOnlyList<ChoiceGroup> Groups => [_hero, _bar, _image, _height, _reorder];

    [ObservableProperty]
    public partial HeroImageCollapse ImageCollapse { get; set; }

    [ObservableProperty]
    public partial bool Photo { get; set; } = true;

    public ImageSource? HeroImage => Photo ? ImageSource.FromFile("mountain.png") : null;

    public Color? HeroColor => Photo ? null : Color.FromArgb(Palette[0]);

    public string HeroTitle => Photo ? "Mountain lake" : "Plain hero";

    // A bar that keeps the hero behind it gets a blur of it, as its background.
    public bool Blur => HeaderBarBackground == HeaderBarBackground.Transparent;

    /// <summary>How far the hero has closed, from the control's CollapseProgress.</summary>
    [ObservableProperty]
    public partial double HeroCollapse { get; set; }

    // A light clock over the hero, the theme's own over the closed bar; white text on a bar that keeps the hero.
    private void ApplyBarColours()
    {
        StatusBarStyle = Blur || HeroCollapse < 1 ? StatusBarStyle.LightContent : StatusBarStyle.Auto;
        HeaderBarForeground = Blur ? Colors.White : null;
    }

    [ObservableProperty]
    public partial ReorderMode ReorderMode { get; set; }

    [ObservableProperty]
    public partial double HeaderMaxHeight { get; set; } = 320;

    [RelayCommand]
    private Task ShowOptions() => ShowOptionsAsync("HeroCollectionView", [.. Groups]);

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        if (e.PropertyName == nameof(Photo))
        {
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(HeroImage)));
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(HeroColor)));
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(HeroTitle)));
        }

        if (e.PropertyName == nameof(HeaderBarBackground))
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Blur)));

        if (e.PropertyName is nameof(HeaderBarBackground) or nameof(HeroCollapse))
            ApplyBarColours();

        if (e.PropertyName is nameof(Photo) or nameof(HeaderBarBackground) or nameof(ImageCollapse) or nameof(HeaderMaxHeight) or nameof(ReorderMode))
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Code)));
    }

    /// <summary>The XAML for the combination on screen.</summary>
    public string Code
    {
        get
        {
            var collapse = ImageCollapse == HeroImageCollapse.Slide ? "\n    HeaderImageCollapse=\"Slide\"" : "";
            var reorder = ReorderMode == ReorderMode.LongPress ? "\n    Reorder.Mode=\"LongPress\"" : "";
            var overlay = Blur
                ? "\n\n  <HeroCollectionView.HeaderOverlayContent>\n    <Border Material.Preset=\"BlurUltraThin\"\n            StrokeThickness=\"0\" />\n  </HeroCollectionView.HeaderOverlayContent>"
                : "";
            var hero = Photo ? "HeaderImageSource=\"mountain.png\"" : $"HeaderBackgroundColor=\"{Palette[0]}\"";
            var bar = Blur ? ",\n    HeaderBarBackground = HeaderBarBackground.Transparent,\n    HeaderBarForeground = \"#FFFFFF\"" : "";

            return $"[NavigableRegion(Title = \"Hero\",\n    HeaderBar = HeaderBarMode.Overlay{bar})]\n\n<HeroCollectionView\n    ItemsSource=\"{{Binding Rows}}\"\n    {hero}\n    HeaderTitle=\"{HeroTitle}\"\n    HeaderMaxHeight=\"{HeaderMaxHeight}\"\n    CollapseProgress=\"{{Binding HeroCollapse}}\"{collapse}{reorder}>{overlay}\n\n  ...\n</HeroCollectionView>";
        }
    }
}

/// <summary>The example card for the page's own row, a swatch for the rest.</summary>
public sealed class HeroRowTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Intro { get; set; }

    public DataTemplate? Row { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container) =>
        (item is HeroPageViewModel ? Intro : Row)!;
}
