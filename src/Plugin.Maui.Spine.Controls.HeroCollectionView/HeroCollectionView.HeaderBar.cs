using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Controls;

// The page's header bar over the hero (HeaderBar = Overlay): Spine's bar finds the hero through
// IHeaderBarHero, tells it how tall the bar is, and follows its collapse.
public partial class HeroCollectionView : IHeaderBarHero
{
    private double? _headerBarHeight;
    private double _headerBarBackgroundProgress;
    private EventHandler? _collapseChanged;

    private static readonly BindablePropertyKey CollapseProgressPropertyKey =
        BindableProperty.CreateReadOnly(nameof(CollapseProgress), typeof(double), typeof(HeroCollectionView), 0.0);

    /// <summary>
    /// How far the header has closed: 0 while it is open, 1 once it is compact. It follows the header,
    /// which comes back when the list scrolls up, not the scroll offset. Bind it to fade or move
    /// something of the page's own with the hero.
    /// </summary>
    public static readonly BindableProperty CollapseProgressProperty = CollapseProgressPropertyKey.BindableProperty;

    public double CollapseProgress => (double)GetValue(CollapseProgressProperty);

    /// <summary>
    /// A plain surface behind the header's content, for a hero without a photo. <see langword="null"/>
    /// (the default) leaves the header clear behind its image.
    /// </summary>
    public static readonly BindableProperty HeaderBackgroundColorProperty =
        BindableProperty.Create(nameof(HeaderBackgroundColor), typeof(Color), typeof(HeroCollectionView), null,
            propertyChanged: (b, _, n) =>
            {
                var hero = (HeroCollectionView)b;
                if (hero._headerBorder is { } border)
                    border.BackgroundColor = (Color?)n;
                hero._collapseChanged?.Invoke(hero, EventArgs.Empty);
            });

    public Color? HeaderBackgroundColor
    {
        get => (Color?)GetValue(HeaderBackgroundColorProperty);
        set => SetValue(HeaderBackgroundColorProperty, value);
    }

    double IHeaderBarHero.CollapseDistance => _collapseZone;

    double IHeaderBarHero.CollapseOffset => _currentHeight >= 0 ? Math.Clamp(_maxHeight - _currentHeight, 0, _collapseZone) : 0;

    event EventHandler? IHeaderBarHero.CollapseChanged
    {
        add => _collapseChanged += value;
        remove => _collapseChanged -= value;
    }

    Image? IHeaderBarHero.Backdrop => HeaderImageSource is null ? null : _headerImage;

    Color? IHeaderBarHero.BackdropColor => HeaderBackgroundColor;

    double? IHeaderBarHero.HeaderBarHeight
    {
        get => _headerBarHeight;
        set
        {
            if (_headerBarHeight == value) return;
            _headerBarHeight = value;
            ApplyMinHeight();
        }
    }

    double IHeaderBarHero.HeaderBarBackgroundProgress
    {
        get => _headerBarBackgroundProgress;
        set
        {
            value = Math.Clamp(value, 0, 1);
            if (_headerBarBackgroundProgress == value) return;
            _headerBarBackgroundProgress = value;
            ApplyHeaderBarFade();
        }
    }

    private void ApplyMinHeight()
    {
        var min = HeroCollapse.CompactHeight(IsSet(HeaderMinHeightProperty), HeaderMinHeight, _headerBarHeight);
        if (min == _minHeight) return;

        _minHeight    = min;
        _collapseZone = Math.Max(_maxHeight - _minHeight, 1);
        UpdateCollapse();
    }

    // The header lies over the list, where UIKit draws the bar's scroll edge effect and where the
    // rows are that a bar's background covers: it gives way as that background comes in.
    private void ApplyHeaderBarFade()
    {
        if (_headerBorder is null) return;

        var opacity = 1 - _headerBarBackgroundProgress;
        _headerBorder.Opacity = opacity;
        if (_headerBottomActionsLayout != null) _headerBottomActionsLayout.Opacity = opacity;
    }

    // After the header's height, or what it collapses between, changed.
    private void UpdateCollapse()
    {
        var progress = HeroCollapse.Progress(_maxHeight, _currentHeight, _collapseZone);

        if (progress != CollapseProgress)
            SetValue(CollapseProgressPropertyKey, progress);

        if (_titleLabel != null)
            _titleLabel.Opacity = HeroCollapse.TitleOpacity(progress, _headerBarHeight is > 0);

        _collapseChanged?.Invoke(this, EventArgs.Empty);
    }
}
