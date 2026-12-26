using Plugin.Maui.Spine.Extensions;

namespace MauiSpineSampleApp.Pages.Press;

/// <summary>A base page of the app's own: it is built when it knows how wide it is, and again when that changes.</summary>
public abstract class SizedPage<TViewModel> : SpinePage<TViewModel> where TViewModel : ViewModelBase
{
    // The list is there from the start: Spine looks at a page once, when it is made, to let its list scroll under the bars.
    readonly ScrollView _scroll = new();
    double _built;

    protected SizedPage() => Content = _scroll;

    protected abstract View Build(double width);

    // As it is measured, not when it has its size: Android takes no new content in the middle of a layout.
    protected override Size MeasureOverride(double widthConstraint, double heightConstraint)
    {
        if (double.IsFinite(widthConstraint) && widthConstraint > 0 && widthConstraint != _built)
        {
            _built = widthConstraint;
            _scroll.Content = Build(widthConstraint);
        }

        return base.MeasureOverride(widthConstraint, heightConstraint);
    }
}

public partial class HeavyPageViewModel : ViewModelBase;

/// <summary>Some hundred views, to have something that takes its time.</summary>
[NavigableRegion(Title = "A heavy page")]
public sealed class HeavyPage : SizedPage<HeavyPageViewModel>
{
    protected override View Build(double width)
    {
        var columns = Math.Max(3, (int)(width / 90));
        var tiles = new Grid { ColumnSpacing = 8, RowSpacing = 8 };
        for (var i = 0; i < columns; i++)
            tiles.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        for (var i = 0; i < 240; i++)
        {
            if (i % columns == 0)
                tiles.RowDefinitions.Add(new RowDefinition(64));
            tiles.Add(new Border
            {
                StrokeThickness = 0,
                StrokeShape = new ContinuousRoundRectangle { CornerRadius = 16 },
                BackgroundColor = Color.FromHsla(i / 240.0, 0.55, 0.55),
                Content = new Label { Text = $"{i + 1}", TextColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
            }, i % columns, i / columns);
        }

        var hero = new Border
        {
            HeightRequest = 180,
            StrokeThickness = 0,
            StrokeShape = new ContinuousRoundRectangle { CornerRadius = 34 },
            BackgroundColor = Color.FromArgb("#5E5CE6"),
            Content = new Label { Text = $"{240 + 1} tiles", TextColor = Colors.White, FontSize = 28, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        Transition.SetTag(hero, "heavy");

        // A blur that is made while the window turns, as the page is built again.
        var glass = new Border
        {
            Margin = 20,
            StrokeThickness = 0,
            StrokeShape = new ContinuousRoundRectangle { CornerRadius = 20 },
            Content = new Label { Text = $"Built for {width:0} points", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center },
        };
        Material.SetPreset(glass, MaterialPreset.BlurThin);
        var picture = new Grid { HeightRequest = 120, Children = { new Image { Source = "lightbox_mountain_valley.jpg", Aspect = Aspect.AspectFill }, glass } };

        return new VerticalStackLayout { Spacing = 16, Padding = HeaderBarConstants.PagePadding, Children = { hero, picture, tiles } };
    }
}
