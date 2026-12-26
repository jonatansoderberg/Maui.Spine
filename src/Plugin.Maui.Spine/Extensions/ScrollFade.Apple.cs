#if IOS || MACCATALYST

using CoreAnimation;
using CoreGraphics;
using Foundation;
using UIKit;

namespace Plugin.Maui.Spine.Extensions;

internal sealed partial class ScrollFadeState
{
    /// <summary>The steps of the fade: soft at both ends, as a straight ramp shows as a line where it begins.</summary>
    const int Steps = 6;

    readonly List<IDisposable> _observers = [];
    UIScrollView? _scroll;
    CAGradientLayer? _mask;
    (double Before, double After, double Length, CGSize Size) _drawn;

    partial void Connect()
    {
        if (Length <= 0)
        {
            Disconnect();
            return;
        }

        if (_view.Handler?.PlatformView is not UIView platformView
            || (platformView as UIScrollView ?? SpineExtensions.FindScrollView(platformView)) is not { } scroll)
            return;

        if (!ReferenceEquals(scroll, _scroll))
        {
            Disconnect();
            _scroll = scroll;

            var self = new WeakReference<ScrollFadeState>(this);
            foreach (var key in (string[])["contentOffset", "contentSize", "bounds"])
            {
                _observers.Add(scroll.AddObserver(key, NSKeyValueObservingOptions.New, _ =>
                {
                    if (self.TryGetTarget(out var state))
                        state.Draw();
                }));
            }
        }

        _drawn = default;
        Draw();
    }

    partial void Disconnect()
    {
        foreach (var observer in _observers)
            observer.Dispose();
        _observers.Clear();

        if (_scroll is not null && _mask is not null && ReferenceEquals(_scroll.Layer.Mask, _mask))
            _scroll.Layer.Mask = null;
        _mask = null;
        _scroll = null;
    }

    void Draw()
    {
        if (_scroll is not { } scroll || scroll.Bounds.Width <= 0 || scroll.Bounds.Height <= 0)
            return;

        var bounds = scroll.Bounds;
        var inset = scroll.AdjustedContentInset;
        var horizontal = ScrollFade.IsHorizontal(_view);
        double side = horizontal ? bounds.Width : bounds.Height;
        double past = horizontal ? bounds.X + inset.Left : bounds.Y + inset.Top;
        double left = horizontal
            ? scroll.ContentSize.Width + inset.Right - bounds.X - bounds.Width
            : scroll.ContentSize.Height + inset.Bottom - bounds.Y - bounds.Height;

        var length = Math.Min(Length, side / 3);
        var (before, after) = (ScrollFade.Strength(past, length), ScrollFade.Strength(left, length));

        if (before <= 0 && after <= 0)
        {
            if (_mask is not null)
                scroll.Layer.Mask = _mask = null;
            return;
        }

        CATransaction.Begin();
        CATransaction.DisableActions = true;

        if (_mask is null || !ReferenceEquals(scroll.Layer.Mask, _mask))
        {
            scroll.Layer.Mask = _mask = new CAGradientLayer
            {
                StartPoint = horizontal ? new(0, 0.5) : new(0.5, 0),
                EndPoint = horizontal ? new(1, 0.5) : new(0.5, 1),
            };
            _drawn = default;
        }

        // The layer lies in the list's own coordinates, and so goes along with the scroll.
        _mask.Frame = bounds;

        if (_drawn != (before, after, length, bounds.Size))
        {
            _drawn = (before, after, length, bounds.Size);
            var colours = new CGColor[2 * Steps + 2];
            var stops = new NSNumber[colours.Length];
            for (var i = 0; i <= Steps; i++)
            {
                var along = (double)i / Steps;
                var ease = along * along * (3 - 2 * along);
                colours[i] = new CGColor(0, 0, 0, (nfloat)(1 - before * (1 - ease)));
                stops[i] = NSNumber.FromDouble(along * length / side);
                colours[^(i + 1)] = new CGColor(0, 0, 0, (nfloat)(1 - after * (1 - ease)));
                stops[^(i + 1)] = NSNumber.FromDouble(1 - along * length / side);
            }

            _mask.Colors = colours;
            _mask.Locations = stops;
        }

        CATransaction.Commit();
    }
}

#endif
