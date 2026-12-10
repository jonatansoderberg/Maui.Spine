using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// Tints the header bar's buttons by the image behind them: the page names the image with
/// <c>HeaderBar.Backdrop</c>, and each button is white where the image is dark behind it and black
/// where it is light. Follows the page as it scrolls; a button the image has left follows the theme.
/// </summary>
/// <remarks>
/// The same sampling as <c>HeroCollectionView</c>'s adaptive overlay (<see cref="ImageBackdrop"/>),
/// for the bar Spine draws itself. Places are compared in the window, since the bar and the image
/// have no common ancestor to measure in that knows how far the page has scrolled.
/// </remarks>
internal sealed class HeaderBackdropTint(HeaderBarView bar)
{
    // A button counts as over the image while at least this share of it is.
    const double OverImage = 0.5;

    ViewModelBase? _page;
    Image? _image;
    ImageSource? _source;
    ImageBackdrop? _backdrop;
    bool _pending;
    readonly Dictionary<PageActionView, BackdropTone> _tones = [];

    /// <summary>Follows the page the header shows now.</summary>
    public void Watch(ViewModelBase? page)
    {
        if (ReferenceEquals(page, _page))
            return;

        if (_page is not null)
        {
            _page.HeaderBarBackdropMoved -= Schedule;
            _page.PropertyChanged -= OnPagePropertyChanged;
            _page.PageActions.CollectionChanged -= OnActionsChanged;
        }

        _page = page;

        if (page is not null)
        {
            page.HeaderBarBackdropMoved += Schedule;
            page.PropertyChanged += OnPagePropertyChanged;
            page.PageActions.CollectionChanged += OnActionsChanged;
        }

        Follow(page?.HeaderBarBackdrop);

        // The page's buttons are laid out after the header was handed the page.
        bar.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(250), Schedule);
    }

    void OnPagePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ViewModelBase.HeaderBarBackdrop))
            Follow(_page?.HeaderBarBackdrop);
        else if (e.PropertyName is nameof(ViewModelBase.HeaderBarBackdropColor))
            Schedule();
    }

    // A new button fades in and gets its size a moment after the action was added.
    void OnActionsChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) =>
        bar.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(250), Schedule);

    void Follow(Image? image)
    {
        if (!ReferenceEquals(image, _image))
        {
            if (_image is not null)
            {
                _image.SizeChanged -= OnImageChanged;
                _image.PropertyChanged -= OnImagePropertyChanged;
            }

            _image = image;

            if (image is not null)
            {
                image.SizeChanged += OnImageChanged;
                image.PropertyChanged += OnImagePropertyChanged;
            }
        }

        Schedule();
    }

    void OnImageChanged(object? sender, EventArgs e) => Schedule();

    void OnImagePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Image.Source) or nameof(Image.Aspect))
            Schedule();
    }

    // One update a frame, however many scroll events came.
    void Schedule()
    {
        if (_pending)
            return;

        _pending = true;
        bar.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(16), async () =>
        {
            _pending = false;
            await UpdateAsync();
        });
    }

    async Task UpdateAsync()
    {
        var image = _image;

        if (image is null || image.Source is null)
        {
            // A plain surface behind the whole bar (a hero without a photo): one tone for every button.
            if (_page?.HeaderBarBackdropColor is { } surface)
            {
                var foreground = surface.GetLuminosity() > 0.5 ? Colors.Black : Colors.White;
                foreach (var view in bar.ActionViews)
                {
                    _tones.Remove(view);
                    view.BackdropForeground = foreground;
                }
            }
            else
            {
                Clear();
            }

            return;
        }

        if (!ReferenceEquals(image.Source, _source))
        {
            _backdrop?.Dispose();
            _backdrop = null;
            _tones.Clear();
            _source = image.Source;
            _backdrop = await ImageBackdrop.LoadAsync(image.Source);

            // The page or its image may have changed while the image was read.
            if (!ReferenceEquals(image, _image) || !ReferenceEquals(image.Source, _source))
                return;
        }

        if (_backdrop is null || !SpineTargets.TryGetFrame(image, out var imageFrame))
        {
            Clear();
            return;
        }

        var (scaleX, scaleY) = ScaleOf(image);

        foreach (var view in bar.ActionViews)
        {
            if (!view.IsVisible || view.Width <= 0 || !SpineTargets.TryGetFrame(view, out var frame))
            {
                Leave(view);
                continue;
            }

            var (x, y, width, height) = BackdropArea.InImage(
                (frame.X, frame.Y, frame.Width, frame.Height), imageFrame.X, imageFrame.Y, scaleX, scaleY);
            var area = new Rect(x, y, width, height);

            if (ImageBackdrop.Cover(image, area) < OverImage)
            {
                Leave(view);
                continue;
            }

            var tone = _backdrop.ToneBehind(image, area, _tones.TryGetValue(view, out var last) ? last : null);
            _tones[view] = tone;
            view.BackdropForeground = tone == BackdropTone.Light ? Colors.Black : Colors.White;
        }
    }

    // How much larger than its layout the image is drawn: its own scale and that of everything above it.
    static (double X, double Y) ScaleOf(VisualElement image)
    {
        double x = 1, y = 1;

        for (Element? element = image; element is VisualElement visual; element = element.Parent)
        {
            x *= visual.Scale * visual.ScaleX;
            y *= visual.Scale * visual.ScaleY;
        }

        return (x, y);
    }

    void Leave(PageActionView view)
    {
        _tones.Remove(view);
        view.BackdropForeground = null;
    }

    void Clear()
    {
        foreach (var view in bar.ActionViews)
            Leave(view);
    }
}
