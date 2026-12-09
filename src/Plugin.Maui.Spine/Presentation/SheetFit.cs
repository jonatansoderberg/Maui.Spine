using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.Services;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// The height a sheet needs to show its page without scrolling (<see cref="SheetDetent.FitContent"/>): what the
/// region has around the page's content (the header bar, the top padding, a footer, the safe area) plus the content
/// at its natural height. Measured once the region has been laid out, and again when the content or the page changes.
/// </summary>
internal sealed class SheetFit : IDisposable
{
    private readonly NavigationRegion _region;
    private VisualElement? _body;
    private bool _pending;
    private double? _around;
    private double _regionHeight, _hostHeight;

    /// <summary>The height in points, or <see langword="null"/> before the first layout and for a page without a natural height.</summary>
    public double? Height { get; private set; }

    public event Action? Changed;

    public SheetFit(NavigationRegion region)
    {
        _region = region;
        if (_region.BindingContext is System.ComponentModel.INotifyPropertyChanged vm)
            vm.PropertyChanged += OnPageChanged;
        Watch();
    }

    public void Dispose()
    {
        if (_region.BindingContext is System.ComponentModel.INotifyPropertyChanged vm)
            vm.PropertyChanged -= OnPageChanged;
        Unwatch();
    }

    /// <summary>Measures after the layout pass under way; raises <see cref="Changed"/> when the height differs from the last one.</summary>
    public void Invalidate() => OnInvalidated(this, EventArgs.Empty);

    private void Refresh()
    {
        Watch();

        if (Measure() is not { } height || (Height is { } last && Math.Abs(height - last) < 0.5))
            return;

        Height = height;
        Changed?.Invoke();
    }

    private View? Page =>
        (_region.BindingContext as NavigationRegionViewModel)?.CurrentRegionViewModel?.PageView?.TryGetTarget(out var page) == true ? page : null;

    private double? Measure()
    {
        var regionHeight = RegionHeight();
        if (Page is not { Width: > 0, Height: > 0 } page || regionHeight <= 0)
            return null;

        // A scroll view's content is measured without the scroll view; the insets and the space after the last row
        // are part of its scrollable range, not of the content.
        if (NavigableMeta.FindFirstScrollable(page) is { } scrollable)
        {
            if (scrollable is not ScrollView { Content: { } content, Width: > 0, Height: > 0 } scroll)
                return null;

            var inset = SafeArea.GetResolvedInset(scroll);
            var natural = ((IView)content).Measure(scroll.Width - scroll.Padding.HorizontalThickness - inset.HorizontalThickness,
                double.PositiveInfinity).Height;
            return Around(regionHeight, scroll.Height) + scroll.Padding.VerticalThickness + inset.Top + inset.Bottom + natural
                + SafeArea.GetBottomSpace(scroll);
        }

        return Around(regionHeight, page.Height) + ((IView)page).Measure(page.Width, double.PositiveInfinity).Height;
    }

    /// <summary>
    /// What the region has around the page's content: its height less the content's. The platform resizes the region
    /// first and MAUI arranges the content after it, so a region that changed around content that did not is a
    /// layout half done; the last answer stands until the content has followed.
    /// </summary>
    private double Around(double regionHeight, double hostHeight)
    {
        if (_around is null || regionHeight == _regionHeight || hostHeight != _hostHeight)
            _around = Math.Max(0, regionHeight - hostHeight);

        _regionHeight = regionHeight;
        _hostHeight = hostHeight;
        return _around.Value;
    }

    // The region is the sheet's root view and is sized by the platform, not by a MAUI layout: its own Height stays unset.
    private double RegionHeight()
    {
#if IOS || MACCATALYST
        return _region.Handler?.PlatformView is UIKit.UIView view ? (double)view.Bounds.Height : 0;
#elif ANDROID
        // An Android sheet is laid out at full height and slid down: what is on screen is the region less its overhang.
        return _region.Handler?.PlatformView is Android.Views.View { Context: { } context } view
            ? Microsoft.Maui.Platform.ContextExtensions.FromPixels(context, view.Height) - _region.SheetOverhang
            : 0;
#elif WINDOWS
        return _region.Handler?.PlatformView is Microsoft.UI.Xaml.FrameworkElement element ? element.ActualHeight : 0;
#else
        return _region.Height;
#endif
    }

    private void Watch()
    {
        var body = Page is { } page
            ? NavigableMeta.FindFirstScrollable(page) is ScrollView { Content: { } content } ? content : page
            : null;

        if (ReferenceEquals(body, _body))
            return;

        Unwatch();
        _body = body;
        _around = null;

        if (_body is not null)
        {
            _body.MeasureInvalidated += OnInvalidated;
            _body.SizeChanged += OnInvalidated;
        }
    }

    private void Unwatch()
    {
        if (_body is null)
            return;

        _body.MeasureInvalidated -= OnInvalidated;
        _body.SizeChanged -= OnInvalidated;
        _body = null;
    }

    // The region's view model says when another page comes to the front (a push inside the sheet).
    private void OnPageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => OnInvalidated(sender, e);

    // Once per turn of the main loop, after the layout pass that follows the change.
    private void OnInvalidated(object? sender, EventArgs e)
    {
        if (_pending)
            return;

        _pending = true;
        _region.Dispatcher.Dispatch(() =>
        {
            _pending = false;
            Refresh();
        });
    }
}
