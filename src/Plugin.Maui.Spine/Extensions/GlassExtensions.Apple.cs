#if IOS || MACCATALYST

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using CoreGraphics;
using Foundation;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using UIKit;

namespace Plugin.Maui.Spine.Extensions;

public static partial class SpineExtensions
{
    // Every MAUI mapper that repaints something the glass owns, so the glass is re-asserted after each of them.
    // Keys a handler does not have (Text on ImageButton) become harmless extra entries.
    static readonly string[] GlassKeys =
    [
        Glass.MapperKey,
        nameof(IView.Background),
        nameof(IButtonStroke.CornerRadius),
        nameof(IButtonStroke.StrokeThickness),
        nameof(IButtonStroke.StrokeColor),
        nameof(IPadding.Padding),
        nameof(IText.Text),
        nameof(ITextStyle.TextColor),
        nameof(ITextStyle.Font),
        nameof(ITextStyle.CharacterSpacing),
        nameof(Microsoft.Maui.IImage.Source),
        nameof(Button.ContentLayout),
    ];

    static void ConfigureGlassButtons()
    {
        foreach (var key in GlassKeys)
        {
            ButtonHandler.Mapper.AppendToMapping(key, ApplyGlass);
            ImageButtonHandler.Mapper.AppendToMapping(key, ApplyGlass);
        }
    }

    static void ApplyGlass(IElementHandler handler, IElement element)
    {
        if (handler.PlatformView is not UIButton button || element is not VisualElement view)
            return;

        var style = Glass.GetStyle(view);
        if (style == GlassStyle.None)
        {
            if (button.Configuration is not null)
                RestorePlainButton(handler, button, view);
            if (StillGlassViews.TryGetValue(button, out var surface))
                surface.RemoveFromSuperview();
            return;
        }

        if (OperatingSystem.IsIOSVersionAtLeast(26))
            ApplyGlassConfiguration(handler, button, view, style);
    }

    [SupportedOSPlatform("ios26.0")]
    [SupportedOSPlatform("maccatalyst26.0")]
    static void ApplyGlassConfiguration(IElementHandler handler, UIButton button, VisualElement view, GlassStyle style)
    {
        // MAUI painted these a moment ago, and paints them again on every visual-state change.
        button.BackgroundColor = UIColor.Clear;
        button.Layer.CornerRadius = 0;
        button.Layer.BorderWidth = 0;
        // The press highlight grows past the frame; ImageButtonHandler turns clipping on.
        button.ClipsToBounds = false;

        // UIKit runs this on every state change; it picks up an image that arrived after the
        // configuration did (a Button's image is loaded asynchronously and possibly resized).
        button.ConfigurationUpdateHandler ??= static btn =>
        {
            if (btn.Configuration is not { Image: null } current
                || btn.ImageForState(UIControlState.Normal) is not { } image)
                return;

            current.Image = image;
            btn.Configuration = current;
        };

        // Transient glass follows the touch and the pointer themselves. The configuration update handler is not a
        // reliable place for it: UIKit does not always run it when the highlight ends.
        if (OperatingSystem.IsMacCatalyst())
        {
            ApplyStillGlass(handler, button, view, style);
            return;
        }

        var shown = false;
        if (style == GlassStyle.Transient)
        {
            var tracker = TransientTrackers.GetValue(button, static b => new TransientGlassTracker(b));
            tracker.Apply = () => UIView.Animate(0.2, () => button.Configuration = BuildConfiguration(handler, button, view, style, tracker.Shown));
            shown = tracker.Shown;
        }
        // A tap can change the style (a grouped header action that turns prominent when selected): the touch
        // ends after that and would put the transient configuration back.
        else if (TransientTrackers.TryGetValue(button, out var tracker))
        {
            tracker.Apply = null;
        }

        button.Configuration = BuildConfiguration(handler, button, view, style, shown);
    }

    static readonly ConditionalWeakTable<UIButton, TransientGlassTracker> TransientTrackers = new();

    sealed class TransientGlassTracker
    {
        bool _pressed, _hovered;

        /// <summary>Whether transient glass shows: the button is pressed, or a pointer is over it.</summary>
        public bool Shown => _pressed || _hovered;

        public bool Pressed => _pressed;

        public Action? Apply { get; set; }

        public TransientGlassTracker(UIButton button)
        {
            button.TouchDown += (_, _) => Set(ref _pressed, true);
            button.TouchDragEnter += (_, _) => Set(ref _pressed, true);
            button.TouchDragExit += (_, _) => Set(ref _pressed, false);
            button.TouchUpInside += (_, _) => Set(ref _pressed, false);
            button.TouchUpOutside += (_, _) => Set(ref _pressed, false);
            button.TouchCancel += (_, _) => Set(ref _pressed, false);

            // A pointer over the button (the Mac, an iPad with a trackpad) shows the glass as a press does, the way a
            // toolbar's icon lights up under the pointer. A disabled button stays bare.
            button.AddGestureRecognizer(new UIHoverGestureRecognizer(hover => Set(ref _hovered,
                hover.State is UIGestureRecognizerState.Began or UIGestureRecognizerState.Changed
                && hover.View is UIButton { Enabled: true })));
        }

        void Set(ref bool field, bool value)
        {
            if (field == value)
                return;

            var before = (Shown, Pressed);
            field = value;
            // Off the Mac a press on glass that already shows is UIKit's own to draw.
            if (Shown != before.Shown || OperatingSystem.IsMacCatalyst() && Pressed != before.Pressed)
                Apply?.Invoke();
        }
    }

    [SupportedOSPlatform("ios26.0")]
    [SupportedOSPlatform("maccatalyst26.0")]
    static UIButtonConfiguration BuildConfiguration(IElementHandler handler, UIButton button, VisualElement view, GlassStyle style, bool shown)
    {
        // The Mac's glass is a view of Spine's own behind a plain button (see StillGlassView).
        var config = style switch
        {
            _ when OperatingSystem.IsMacCatalyst() => UIButtonConfiguration.PlainButtonConfiguration,
            GlassStyle.Prominent => UIButtonConfiguration.ProminentGlassButtonConfiguration,
            GlassStyle.Clear => UIButtonConfiguration.ClearGlassButtonConfiguration,
            GlassStyle.ProminentClear => UIButtonConfiguration.ProminentClearGlassButtonConfiguration,
            GlassStyle.Transient when !shown => UIButtonConfiguration.PlainButtonConfiguration,
            _ => UIButtonConfiguration.GlassButtonConfiguration,
        };

        if (ProminentTint(view, style) is { } tint)
            config.BaseBackgroundColor = tint;

        switch (view)
        {
            case Button b:
                ApplyGlassButton(handler, button, b, config);
                break;
            case ImageButton:
                // The bitmap carries its own inset (SvgImageSource.Padding); the capsule adds none.
                config.ContentInsets = new NSDirectionalEdgeInsets(0, 0, 0, 0);
                break;
        }

        // The state image MAUI set with SetImage is folded into a configuration only when it
        // arrives after the configuration exists; an in-memory bitmap arrives before, so take it now.
        config.Image = button.ImageForState(UIControlState.Normal);

        return config;
    }

    // The colour a prominent style is tinted with: the button's own fill, when it has one.
    static UIColor? ProminentTint(VisualElement view, GlassStyle style) =>
        style is GlassStyle.Prominent or GlassStyle.ProminentClear
        && (view.BackgroundColor ?? (view.Background as SolidColorBrush)?.Color) is { Alpha: > 0 } fill
            ? fill.ToPlatform()
            : null;

    /// <summary>The share of its own size a glass button on the Mac grows by while it is pressed.</summary>
    const double MacPressGrowth = 0.12;

    static readonly ConditionalWeakTable<UIButton, StillGlassView> StillGlassViews = new();

    // UIKit's glass button swells by a fixed number of points while it is pressed, an amount made for a finger on a
    // 44-point button: a toolbar's 25-point button became a 40-point one under the pointer and reached past the
    // window's edge. The swell belongs to the glass button configurations and cannot be turned down, so on the Mac the
    // button is a plain one with a glass view of Spine's own behind it, which grows by a share of the button's size.
    [SupportedOSPlatform("ios26.0")]
    [SupportedOSPlatform("maccatalyst26.0")]
    static void ApplyStillGlass(IElementHandler handler, UIButton button, VisualElement view, GlassStyle style)
    {
        var tracker = TransientTrackers.GetValue(button, static b => new TransientGlassTracker(b));
        var surface = StillGlassViews.GetValue(button, static _ => new StillGlassView());

        var prominent = style is GlassStyle.Prominent or GlassStyle.ProminentClear;
        var glass = style is GlassStyle.Clear or GlassStyle.ProminentClear ? UIGlassEffectStyle.Clear : UIGlassEffectStyle.Regular;
        var tint = prominent ? ProminentTint(view, style) ?? button.TintColor : null;

        surface.FollowsPointer = style == GlassStyle.Transient;

        void Show(bool animated) =>
            surface.Show(button, glass, tint, style != GlassStyle.Transient || tracker.Shown, tracker.Pressed, animated);

        tracker.Apply = () => Show(animated: true);
        button.Configuration = BuildConfiguration(handler, button, view, style, shown: false);
        Show(animated: false);
    }

    /// <summary>Glass that keeps still under the pointer, at the back of a plain button.</summary>
    internal sealed class StillGlassView : UIVisualEffectView
    {
        UIGlassEffectStyle _style;
        UIColor? _tint;
        bool _shown;

        /// <summary>
        /// Whether the glass is there only under the pointer and a press (transient glass). The header bar then shows
        /// and hides the button as the bare icon it is at rest, and leaves this view to the pointer.
        /// </summary>
        public bool FollowsPointer { get; set; }

        public StillGlassView() : base((UIVisualEffect?)null)
        {
            UserInteractionEnabled = false;
            AutoresizingMask = UIViewAutoresizing.FlexibleWidth | UIViewAutoresizing.FlexibleHeight;
        }

        [SupportedOSPlatform("ios26.0")]
        [SupportedOSPlatform("maccatalyst26.0")]
        public void Show(UIButton button, UIGlassEffectStyle style, UIColor? tint, bool shown, bool pressed, bool animated)
        {
            // A new effect is a new piece of glass, which UIKit materialises: only when something about it changed.
            var rebuild = shown && (Effect is null || style != _style || !Equals(tint, _tint));
            (_style, _tint, _shown) = (style, tint, shown);

            if (shown && Superview != button)
            {
                Transform = CGAffineTransform.MakeIdentity();
                Frame = button.Bounds;
                button.InsertSubview(this, 0);
            }
            else if (Superview == button)
            {
                button.SendSubviewToBack(this);
            }

            var scale = (nfloat)(shown && pressed ? 1 + MacPressGrowth : 1);
            void Change()
            {
                if (rebuild)
                {
                    var glass = UIGlassEffect.Create(style);
                    glass.TintColor = tint;
                    Effect = glass;
                }
                else if (!shown)
                {
                    Effect = null;
                }

                Transform = CGAffineTransform.MakeScale(scale, scale);
            }

            if (!animated)
            {
                UIView.PerformWithoutAnimation(Change);
                Leave();
                return;
            }

            UIView.AnimateNotify(
                0.2, 0,
                UIViewAnimationOptions.BeginFromCurrentState | UIViewAnimationOptions.CurveEaseOut | UIViewAnimationOptions.AllowUserInteraction,
                Change, _ => Leave());
        }

        void Leave()
        {
            if (!_shown)
                RemoveFromSuperview();
        }

        public override void LayoutSubviews()
        {
            base.LayoutSubviews();
            // Glass keeps its edge highlights only when UIKit shapes it.
            if (OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26))
                CornerConfiguration = UICornerConfiguration.CreateCapsule((nfloat)(Math.Min(Bounds.Width, Bounds.Height) / 2));
        }
    }

    static void ApplyGlassButton(IElementHandler handler, UIButton platformButton, Button button, UIButtonConfiguration config)
    {
        // MAUI measures a Button as its own title plus Padding, so the configuration must lay out
        // with exactly that font and exactly those insets or the title wraps inside the capsule.
        // The transformer, rather than an attributed title, because UIKit swaps in the title that
        // SetTitle set whenever a later mapper calls it again.
        var font = handler.GetRequiredService<IFontManager>().GetFont(((ITextStyle)button).Font);
        var kerning = button.CharacterSpacing;

        config.Title = platformButton.Title(UIControlState.Normal) ?? string.Empty;
        config.TitleTextAttributesTransformer = attributes =>
        {
            var result = new NSMutableDictionary(attributes);
            result[UIStringAttributeKey.Font] = font;
            if (kerning != 0)
                result[UIStringAttributeKey.KerningAdjustment] = NSNumber.FromDouble(kerning);
            return result;
        };

        if (button.TextColor is { } textColor)
            config.BaseForegroundColor = textColor.ToPlatform();

        // A Button without a Padding setter carries NaN, which MAUI itself replaces with the handler default.
        var padding = button.Padding.IsNaN ? ButtonHandler.DefaultPadding : button.Padding;
        config.ContentInsets = new NSDirectionalEdgeInsets(
            (nfloat)padding.Top, (nfloat)padding.Left, (nfloat)padding.Bottom, (nfloat)PopupTrailingInset(button, padding.Right));

        if (button.ImageSource is not null)
        {
            config.ImagePlacement = button.ContentLayout.Position switch
            {
                Button.ButtonContentLayout.ImagePosition.Top => NSDirectionalRectEdge.Top,
                Button.ButtonContentLayout.ImagePosition.Bottom => NSDirectionalRectEdge.Bottom,
                Button.ButtonContentLayout.ImagePosition.Right => NSDirectionalRectEdge.Trailing,
                _ => NSDirectionalRectEdge.Leading,
            };
            config.ImagePadding = (nfloat)button.ContentLayout.Spacing;
        }
    }

    // Glass was turned off at runtime: drop the configuration and let MAUI's own mappers paint again.
    static void RestorePlainButton(IElementHandler handler, UIButton button, VisualElement view)
    {
        button.Configuration = null;
        button.ConfigurationUpdateHandler = null;
        button.ClipsToBounds = view is ImageButton;

        foreach (var key in GlassKeys)
        {
            if (key != Glass.MapperKey)
                handler.UpdateValue(key);
        }
    }
}

#endif
