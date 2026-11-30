using Plugin.Maui.Spine.Svg;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Plugin.Maui.Spine.Controls;

public partial class HeroCollectionView
{
    // ────────────────────────────────────────────────────────────────────────
    // Adaptive overlay — colour-sampling state
    // ────────────────────────────────────────────────────────────────────────

    private ImageBackdrop? _adaptiveBitmap;
    private ImageSource? _adaptiveLastImageSource;
    private bool _adaptivePending;
    private bool _adaptiveHooked;
    private readonly Dictionary<VisualElement, Color> _adaptiveLastColors = new();
    private Color? _lastCaptionColor;

    // ────────────────────────────────────────────────────────────────────────
    // Hook / registration
    // ────────────────────────────────────────────────────────────────────────

    private void HookAdaptive()
    {
        if (_adaptiveHooked) return;
        _adaptiveHooked = true;

        Scrolled += (_, _) => ScheduleAdaptiveUpdate();

        AutoRegisterTargets(HeaderTopContent);
        AutoRegisterTargets(HeaderBottomContent);
    }

    // The buttons and labels anywhere in the header content, which ApplyColor tints. A Border is one target:
    // the glass buttons on one capsule share the colour the image behind the whole capsule asks for.
    private void AutoRegisterTargets(IVisualTreeElement? element)
    {
        switch (element)
        {
            case ImageButton or Label or Border:
                RegisterTarget((VisualElement)element);
                break;
            case not null:
                foreach (var child in element.GetVisualChildren())
                    AutoRegisterTargets(child);
                break;
        }
    }

    private void RegisterTarget(VisualElement ve)
    {
        if (AdaptiveTargets.Contains(ve))
            return;

        AdaptiveTargets.Add(ve);
        // A target inside a Border or a stack gets its size after the first sample, which skips it then.
        ve.SizeChanged += (_, _) => ScheduleAdaptiveUpdate();
    }

    // ────────────────────────────────────────────────────────────────────────
    // Update scheduling
    // ────────────────────────────────────────────────────────────────────────

    private void ScheduleAdaptiveUpdate()
    {
        if (_adaptivePending) return;

        _adaptivePending = true;

        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(16), async () =>
        {
            _adaptivePending = false;
            await UpdateAdaptiveAsync();
        });
    }

    // ────────────────────────────────────────────────────────────────────────
    // Core update
    // ────────────────────────────────────────────────────────────────────────

    private async Task UpdateAdaptiveAsync()
    {
        if (!EnableAdaptiveOverlay)
            return;

        var image = HeaderImage;
        if (image == null || image.Width <= 0 || image.Height <= 0)
            return;

        if (!ReferenceEquals(image.Source, _adaptiveLastImageSource))
        {
            _adaptiveBitmap?.Dispose();
            _adaptiveBitmap = null;
            _adaptiveLastColors.Clear();
            _lastCaptionColor = null;
            _adaptiveLastImageSource = image.Source;
        }

        if (_adaptiveBitmap == null)
        {
            _adaptiveBitmap = await ImageBackdrop.LoadAsync(image.Source);
            if (_adaptiveBitmap == null)
                return;
        }

        var imageOrigin = GetBoundsRelativeTo(image, Parent as VisualElement);

        foreach (var target in AdaptiveTargets)
        {
            if (target.Width <= 0 || target.Height <= 0)
                continue;

            var targetBounds = GetBoundsRelativeTo(target, Parent as VisualElement);
            var relative = new Rect(
                targetBounds.X - imageOrigin.X,
                targetBounds.Y - imageOrigin.Y,
                targetBounds.Width,
                targetBounds.Height);

            _adaptiveLastColors.TryGetValue(target, out var lastColor);
            var color = SampleColor(_adaptiveBitmap, image, relative, lastColor);

            if (lastColor != color)
            {
                _adaptiveLastColors[target] = color;
                ApplyColor(target, color);
            }
        }

        if (AdaptiveCaptionButtons && CaptionButtonColorRequested is { } callback)
        {
            // Caption buttons: 3 × 48 px wide × 32 px tall, pinned to the top-right of
            // the native window (y = 0, x = parentWidth − 144 in wrapper coordinates).
            const double captionButtonsWidth  = 144; // 3 × 48
            const double captionButtonsHeight = 32;

            double parentWidth = (Parent as VisualElement)?.Width ?? image.Width;
            var captionRelative = new Rect(
                parentWidth - captionButtonsWidth - imageOrigin.X,
                -imageOrigin.Y,
                captionButtonsWidth,
                captionButtonsHeight);

            var captionColor = SampleColor(_adaptiveBitmap, image, captionRelative, _lastCaptionColor);

            if (captionColor != _lastCaptionColor)
            {
                _lastCaptionColor = captionColor;
                callback(captionColor);
            }
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    // Layout mapping helpers
    // ────────────────────────────────────────────────────────────────────────

    private static Rect GetBoundsRelativeTo(VisualElement element, VisualElement? ancestor)
    {
        double x = element.Bounds.X + element.TranslationX;
        double y = element.Bounds.Y + element.TranslationY;
        var parent = element.Parent as VisualElement;

        while (parent != null && parent != ancestor)
        {
            x += parent.Bounds.X + parent.TranslationX;
            y += parent.Bounds.Y + parent.TranslationY;
            parent = parent.Parent as VisualElement;
        }

        return new Rect(x, y, element.Width, element.Height);
    }

    // ────────────────────────────────────────────────────────────────────────
    // Sampling / colour application
    // ────────────────────────────────────────────────────────────────────────

    // The image decides light or dark (ImageBackdrop, which keeps a tone near the boundary); the two
    // colours are the control's own.
    private Color SampleColor(ImageBackdrop backdrop, Image image, Rect area, Color? current)
    {
        BackdropTone? tone = current is null ? null
            : current == AdaptiveDarkColor ? BackdropTone.Light
            : BackdropTone.Dark;

        return backdrop.ToneBehind(image, area, tone) == BackdropTone.Light ? AdaptiveDarkColor : AdaptiveLightColor;
    }

    private static void ApplyColor(VisualElement target, Color color)
    {
        switch (target)
        {
            case ImageButton btn:
                var svgBehavior = btn.Behaviors.OfType<SvgImageSourceBehavior>().FirstOrDefault();
                if (svgBehavior is not null)
                    svgBehavior.TintColor = color;
                else
                    btn.BackgroundColor = color;
                break;

            case Label lbl:
                lbl.TextColor = color;
                break;

            case Border border:
                foreach (var child in border.GetVisualTreeDescendants().OfType<VisualElement>())
                {
                    if (child is ImageButton or Label)
                        ApplyColor(child, color);
                }
                break;
        }
    }
}
