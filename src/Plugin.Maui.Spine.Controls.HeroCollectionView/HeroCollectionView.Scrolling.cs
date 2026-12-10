using System;

namespace Plugin.Maui.Spine.Controls;

public partial class HeroCollectionView
{
    // Collapsing is done entirely via TranslationY (pure GPU compositor
    // transform — zero layout/measure passes per frame).  An anchor is
    // planted on every direction change so all height calculations are
    // derived deterministically and never accumulated (no floating-point
    // drift).  At the top boundary the header snaps back to fully expanded
    // and state is reset.

    private const double LayoutEpsilon          = 0.5;
    private const double DirectionChangeMinDelta = 3.0;

    // The share of the collapse that passes before the overlay starts to fade in, so the image
    // stays untouched while the header has only just begun to shrink.
    private const double OverlayFadeStart = 0.3;

    private double _lastAcceptedOffset = -1;

    // How far the list is pulled past its top; the header is stretched by the same amount.
    private double _stretch;

    // Android pulls the list past its top by moving it rather than scrolling it (see the edge effect).
    private double _topPull;

    private void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        if (_headerBorder == null) return;

        var offset       = e.VerticalOffset;
        var delta        = e.VerticalDelta;
#if IOS || MACCATALYST
        var overshoot = BottomOvershoot();
        if (overshoot > 0)
        {
            offset -= overshoot;
            delta   = 0;
        }
#endif
        var maxH         = _maxHeight;
        var minH         = _minHeight;
        var collapseZone = _collapseZone;

        // Top edge: snap to fully expanded and reset state. Past it (iOS bounce) the
        // header stretches so its bottom stays on the first item.
        if (offset <= 0)
        {
            if (_currentHeight >= 0 && _currentHeight < maxH)
            {
                _currentHeight      = maxH;
                _scrollDirection    = 0;
                _anchorOffset       = -1;
                _lastAcceptedOffset = -1;
                _lastOverlayOpacity = 0;

                void ResetHeader()
                {
                    _headerBorder!.TranslationY = 0;
                    if (_headerImage != null) _headerImage.TranslationY = 0;
                    if (_headerBottomActionsLayout != null) _headerBottomActionsLayout.TranslationY = 0;
                    if (_overlayView != null) _overlayView.Opacity = 0;
                }

                ResetHeader();
                UpdateHeaderHeight();
                ScheduleDragRegionUpdate();
                UpdateWindowButtonClearance();
            }

            ApplyStretch(Math.Max(0, -offset) + _topPull);
            return;
        }

        ApplyStretch(_topPull);

        if (_currentHeight < 0)
            _currentHeight = maxH;

        // Derive direction: prefer the delta; fall back to offset comparison
        // when the platform reports 0 (common on Android mid-fling).
        int newDirection;
        if (delta > 0)
            newDirection = 1;
        else if (delta < 0)
            newDirection = -1;
        else if (_lastAcceptedOffset >= 0)
            newDirection = offset > _lastAcceptedOffset + LayoutEpsilon ? 1
                         : offset < _lastAcceptedOffset - LayoutEpsilon ? -1
                         : 0;
        else
            newDirection = 0;

        // Direction-change hysteresis: suppress micro-oscillations (~1-3 DIPs)
        // that RecyclerView reports during fling deceleration.
        if (newDirection != 0 && newDirection != _scrollDirection && _scrollDirection != 0
            && _lastAcceptedOffset >= 0
            && Math.Abs(offset - _lastAcceptedOffset) < DirectionChangeMinDelta)
        {
            return;
        }

        // Plant a new anchor on direction change.
        if (newDirection != 0 && newDirection != _scrollDirection)
        {
            _scrollDirection = newDirection;
            _anchorOffset    = offset;
            _anchorHeight    = _currentHeight;
        }

        _lastAcceptedOffset = offset;

        if (_anchorOffset < 0) return;

        // Deterministic height — computed from anchor, never accumulated.
        double travelled    = offset - _anchorOffset;
        double targetHeight = _scrollDirection > 0
            ? Math.Max(minH, _anchorHeight - travelled)
            : Math.Min(maxH, _anchorHeight - travelled);

        targetHeight = Math.Clamp(targetHeight, minH, maxH);

        // Prevent a visual gap between the header bottom and the first list
        // item: enforce targetHeight >= maxH - min(offset, collapseZone).
        targetHeight = Math.Max(targetHeight, maxH - Math.Min(offset, collapseZone));

        if (Math.Abs(targetHeight - _currentHeight) < LayoutEpsilon) return;

        _currentHeight = targetHeight;

        // TranslationY: 0 = fully expanded, -(maxH - minH) = fully collapsed.
        double translation    = -(maxH - _currentHeight);
        double progress       = Math.Clamp((maxH - _currentHeight) / collapseZone, 0, 1);
        double fade           = Math.Max(0, (progress - OverlayFadeStart) / (1 - OverlayFadeStart));
        // Eased out, so the overlay is clear well before the header closes rather than reaching
        // full strength only then.
        double t              = Math.Round(1 - Math.Pow(1 - fade, 3), 2);
        bool   opacityChanged = t != _lastOverlayOpacity;
        if (opacityChanged) _lastOverlayOpacity = t;

        _headerBorder.TranslationY = translation;
        ApplyImageOffset();
        if (_headerBottomActionsLayout != null) _headerBottomActionsLayout.TranslationY = translation;
        if (_overlayView != null && opacityChanged) _overlayView.Opacity = t;
        UpdateHeaderHeight();
        ScheduleDragRegionUpdate();
        UpdateWindowButtonClearance();
    }

    private void UpdateHeaderHeight()
    {
        SetValue(HeaderHeightPropertyKey, (_currentHeight >= 0 ? _currentHeight : _maxHeight) + _stretch);
        UpdateCollapse();
    }

    // The border clips the image, which moves back down by half the collapse so its middle stays
    // in the middle of what is left showing.
    private void ApplyImageOffset()
    {
        if (_headerImage != null)
            _headerImage.TranslationY = _centerImage && _currentHeight >= 0 ? (_maxHeight - _currentHeight) / 2 : 0;
    }

    // Scales the whole header uniformly from its top edge, so the image keeps its aspect ratio while
    // growing to maxH + stretch. The title is scaled back to its own size and kept on the bottom edge.
    private void ApplyStretch(double stretch)
    {
        if (stretch == _stretch) return;
        _stretch = stretch;

        double scale = (_maxHeight + stretch) / _maxHeight;
        _headerBorder!.Scale = scale;
        if (_headerBottomActionsLayout != null) _headerBottomActionsLayout.TranslationY = stretch;
        UpdateHeaderHeight();

        if (_titleLabel == null) return;

        double pivotX  = _headerBorder.Width / 2;
        double x       = _titleLabel.X;
        double bottom  = _titleLabel.Y + _titleLabel.Height;
        _titleLabel.Scale        = 1 / scale;
        _titleLabel.TranslationX = (x - pivotX) / scale + pivotX - x;
        _titleLabel.TranslationY = (bottom + stretch) / scale - bottom;
    }
}
