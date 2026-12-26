using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.Services;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// One header bar action. It draws the action on one of two faces: when the action is replaced by
/// another (Back by Cancel, Filter by Bell) the new face fades and grows in while the old one fades
/// and shrinks out, at the same time, as a navigation bar's items do.
/// </summary>
/// <remarks>
/// With Liquid Glass and <see cref="SpineOptions.ApplePlatformOptions.MorphHeaderActions"/> there is one
/// glass button for icons and text alike, and a replacement changes it inside a UIKit spring
/// animation, so the glass itself morphs from a circle to a capsule.
/// </remarks>
internal sealed class PageActionView : ContentView
{
    public static readonly BindableProperty ActionProperty = BindableProperty.Create(
        nameof(Action),
        typeof(PageAction),
        typeof(PageActionView),
        default(PageAction),
        propertyChanged: OnActionChanged);

    /// <summary>A fixed colour for the text and the icon, or <see langword="null"/> to follow the theme.</summary>
    public static readonly BindableProperty ForegroundProperty = BindableProperty.Create(
        nameof(Foreground), typeof(Color), typeof(PageActionView), null,
        propertyChanged: static (b, _, _) => ((PageActionView)b).ForEachFace(f => f.ApplyForeground()));

    public static readonly BindableProperty GlassProperty = BindableProperty.Create(
        nameof(Glass), typeof(HeaderBarGlass), typeof(PageActionView), HeaderBarGlass.Regular,
        propertyChanged: static (b, _, _) => ((PageActionView)b).ForEachFace(f => f.ApplyGlass()));

    /// <summary>Whether the bar lies over the page's content at rest: a hero, a photo or a map under an Overlay header.</summary>
    public static readonly BindableProperty OverContentProperty = BindableProperty.Create(
        nameof(OverContent), typeof(bool), typeof(PageActionView), false,
        propertyChanged: static (b, _, _) => ((PageActionView)b).ForEachFace(f => f.ApplyGlass()));

    /// <summary>How far the bar's own background has faded in, 0 to 1; a container behind the button fades out as it does.</summary>
    public static readonly BindableProperty BackgroundProgressProperty = BindableProperty.Create(
        nameof(BackgroundProgress), typeof(double), typeof(PageActionView), 0.0,
        propertyChanged: static (b, _, _) => ((PageActionView)b).ForEachFace(f => f.ApplyContainerFade()));

    /// <summary>Whether the action sits on its group's shared glass, with glass of its own only while pressed.</summary>
    public static readonly BindableProperty InGroupProperty = BindableProperty.Create(
        nameof(InGroup), typeof(bool), typeof(PageActionView), false,
        propertyChanged: static (b, _, _) => ((PageActionView)b).ForEachFace(f => f.ApplyGlass()));

    public bool InGroup
    {
        get => (bool)GetValue(InGroupProperty);
        set => SetValue(InGroupProperty, value);
    }

    public bool OverContent
    {
        get => (bool)GetValue(OverContentProperty);
        set => SetValue(OverContentProperty, value);
    }

    public double BackgroundProgress
    {
        get => (double)GetValue(BackgroundProgressProperty);
        set => SetValue(BackgroundProgressProperty, value);
    }

    /// <summary>
    /// Padding inside an icon button, between its slot and its glyph. Not the view's own
    /// <see cref="Microsoft.Maui.Controls.Layout.Padding"/>: that pads the slot as well, and the two together
    /// put a header bar's buttons twice the padding in from the edge.
    /// </summary>
    public static readonly BindableProperty ButtonPaddingProperty = BindableProperty.Create(
        nameof(ButtonPadding), typeof(Thickness), typeof(PageActionView), Thickness.Zero);

    public Thickness ButtonPadding
    {
        get => (Thickness)GetValue(ButtonPaddingProperty);
        set => SetValue(ButtonPaddingProperty, value);
    }

    public HeaderBarGlass Glass
    {
        get => (HeaderBarGlass)GetValue(GlassProperty);
        set => SetValue(GlassProperty, value);
    }

    public Color? Foreground
    {
        get => (Color?)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>
    /// The colour the image behind this button asks for (HeaderBar.Backdrop), or <see langword="null"/>
    /// when it is not over one. Set per button, where <see cref="Foreground"/> is the whole bar's.
    /// </summary>
    internal Color? BackdropForeground
    {
        get;
        set
        {
            if (Equals(field, value))
                return;

            field = value;
            ForEachFace(f => f.ApplyForeground());
        }
    }

    Color? EffectiveForeground => BackdropForeground ?? Foreground;

    public static readonly BindableProperty HideDisabledProperty = BindableProperty.Create(
        nameof(HideDisabled),
        typeof(bool),
        typeof(PageActionView),
        false,
        propertyChanged: static (b, _, _) => ((PageActionView)b).ForEachFace(f => f.ApplyHideDisabled()));

    /// <summary>
    /// Width of the slot an icon action takes. A text action sizes to its text; the view itself
    /// always sizes to its content, so a face that is fading out keeps its own size.
    /// </summary>
    public static readonly BindableProperty IconWidthProperty = BindableProperty.Create(
        nameof(IconWidth), typeof(double), typeof(PageActionView), HeaderBarConstants.Height,
        propertyChanged: static (b, _, _) => ((PageActionView)b)._front.ApplyIconWidth());

    public PageAction? Action
    {
        get => (PageAction?)GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }

    public bool HideDisabled
    {
        get => (bool)GetValue(HideDisabledProperty);
        set => SetValue(HideDisabledProperty, value);
    }

    public double IconWidth
    {
        get => (double)GetValue(IconWidthProperty);
        set => SetValue(IconWidthProperty, value);
    }

    // Held weakly: every view that can show an action, so SpineTargets can find the one that shows it.
    static readonly List<WeakReference<PageActionView>> Live = [];

    readonly bool _glass;
    readonly bool _morph;
    Face _front;
    Face _back;

    public PageActionView()
    {
        _glass = UseGlassHeaderActions;
        _morph = _glass && OperatingSystem.IsIOSVersionAtLeast(26)
            && IPlatformApplication.Current?.Services.GetService<SpineOptions>()?.Apple.MorphHeaderActions == true;
        _front = new Face(this);
        _back = new Face(this) { Opacity = 0, IsVisible = false, InputTransparent = true };

        Content = new Grid { Children = { _back, _front } };
        Live.Add(new WeakReference<PageActionView>(this));

        // Keep the colours in sync when the user switches the theme or the accent at runtime.
        SpineTheme.Track(this, () => ForEachFace(f => f.ApplyForeground()));

        _front.Apply(null);
    }

    /// <summary>The view on screen that shows <paramref name="action"/>, if any.</summary>
    internal static PageActionView? Showing(PageAction action)
    {
        PageActionView? showing = null;
        for (var i = Live.Count - 1; i >= 0; i--)
        {
            if (!Live[i].TryGetTarget(out var view))
                Live.RemoveAt(i);
            else if (ReferenceEquals(view.Action, action) && action.IsVisible && view.IsVisible && view.Opacity > 0 && view.IsLoaded)
                showing ??= view;
        }

        return showing;
    }

    // The option is read here rather than passed down: HeaderBarView and PageActionView are built by
    // pages, not by DI, and the attached property is a no-op off Apple anyway.
    internal static bool UseGlassHeaderActions =>
        OperatingSystem.IsIOS()
        && IPlatformApplication.Current?.Services.GetService<SpineOptions>()?.Apple.GlassHeaderActions == true;

    /// <summary>Raised when the assigned action's <see cref="PageAction.IsVisible"/> changes in place.</summary>
    public event Action? VisibilityChanged;

    /// <summary>
    /// How long a header bar action takes to swap, show or hide: close to UIKit's navigation bar on
    /// Apple, Material 3's fade-through on Android. Short and without movement under Reduce Motion.
    /// </summary>
    internal static uint TransitionDuration => ReducedMotion.IsOn ? 150u
        : DeviceInfo.Platform == DevicePlatform.Android ? 150u
        : DeviceInfo.Platform == DevicePlatform.WinUI ? 200u
        : 300u;

    /// <summary>How long an action takes to go away: half as long as it takes to arrive.</summary>
    internal static uint RemovalDuration => TransitionDuration / 2;

    /// <summary>The scale an action grows from and shrinks to; 1 (none) under Reduce Motion.</summary>
    internal static double TransitionScale => ReducedMotion.IsOn ? 1 : 0.85;

    internal static readonly Easing TransitionEasing = Easing.CubicOut;

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        // A compact bar (a Mac title bar row) gives its actions a smaller height: the circle and the glyph follow.
        if (propertyName == HeightRequestProperty.PropertyName && _front is not null)
            ForEachFace(face => face.ApplySize());
    }

    void ForEachFace(Action<Face> apply)
    {
        apply(_front);
        apply(_back);
    }

    static void OnActionChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = (PageActionView)bindable;

        if (oldValue is PageAction oldAction)
            oldAction.PropertyChanged -= view.OnActionPropertyChanged;
        if (newValue is PageAction newAction)
            newAction.PropertyChanged += view.OnActionPropertyChanged;

        var oldSvg = (oldValue as PageAction)?.Icon;
        var newSvg = (newValue as PageAction)?.Icon;
        var sameGlyph = !string.IsNullOrWhiteSpace(oldSvg) && oldSvg == newSvg;

        // The same icon under another action (a page's Save after the previous page's Save) is not
        // a change the user sees; anything else crosses over.
        if (sameGlyph || view.Opacity == 0 || !view.IsVisible)
            view._front.Apply((PageAction?)newValue);
        else if (view._morph)
            view.Morph((PageAction?)newValue);
        else
            _ = view.SwapAsync((PageAction?)newValue);
    }

    void OnActionPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PageAction.Icon) when _morph:
                Morph(Action);
                break;
            case nameof(PageAction.Icon):
                _ = SwapAsync(Action);
                break;
            case nameof(PageAction.IsVisible):
                _front.Apply(Action);
                VisibilityChanged?.Invoke();
                break;
            default:
                _front.Apply(Action);
                break;
        }
    }

    /// <summary>
    /// Changes the one glass button to <paramref name="action"/> and lays the bar out again inside a
    /// spring animation: UIKit animates the new frame and the button's content, and the glass
    /// reshapes with it.
    /// </summary>
    void Morph(PageAction? action)
    {
#if IOS || MACCATALYST
        if (Window?.Handler?.PlatformView is UIKit.UIWindow window)
        {
            var reduced = ReducedMotion.IsOn;

            // MAUI measures and arranges in the window's layout pass, so that is the pass to run
            // inside the spring. Whatever else is pending (a page arriving, its title) is laid out
            // first, without animation, so only this action's change is animated.
            UIKit.UIView.PerformWithoutAnimation(window.LayoutIfNeeded);

            // Everything starts at once, so this action moves together with the other one and
            // with the page: the new content goes in invisible and fades in while the glass
            // grows or shrinks to it inside the spring.
            UIKit.UIView.PerformWithoutAnimation(() => _front.Apply(action));
            GlassAppearance.SetContentAlpha(_front, 0);
            ((IView)this).InvalidateMeasure();

            UIKit.UIView.AnimateNotify(
                reduced ? 0.2 : 0.45, 0, reduced ? 1f : 0.82f, 0,
                UIKit.UIViewAnimationOptions.BeginFromCurrentState | UIKit.UIViewAnimationOptions.AllowUserInteraction,
                window.LayoutIfNeeded,
                null);

            // The glass starts moving at once; the content follows a beat later, when the
            // capsule is wide enough not to clip it.
            _ = GlassAppearance.FadeContentAsync(_front, show: true, reduced ? 150u : 250u, delay: reduced ? 0 : 0.1);
            return;
        }
#endif
        _front.Apply(action);
    }

    /// <summary>Crosses from what the front face shows to <paramref name="action"/> on the other face.</summary>
    async Task SwapAsync(PageAction? action)
    {
        var outgoing = _front;
        var incoming = _back;

        this.AbortAnimation("Swap");

        _front = incoming;
        _back = outgoing;

        // The outgoing face keeps the size it has now, whatever the slot does next.
        outgoing.Freeze();
        outgoing.InputTransparent = true;

        incoming.Apply(action);
        incoming.InputTransparent = false;
        incoming.IsVisible = true;
        incoming.Opacity = 0;
        incoming.Scale = TransitionScale;

        // Drawn above the outgoing face, so a tap during the swap reaches the new action.
        incoming.ZIndex = 1;
        outgoing.ZIndex = 0;

        var duration = TransitionDuration;
        var shrink = TransitionScale;

#if IOS || MACCATALYST
        // Glass turns flat grey when its alpha fades: materialize and dissolve it instead.
        if (_glass && GlassAppearance.Applies(this))
        {
            incoming.Opacity = 1;
            outgoing.Opacity = 1;

            await Task.WhenAll(
                GlassAppearance.AnimateAsync(incoming, show: true, duration),
                incoming.ScaleToAsync(1, duration, TransitionEasing),
                GlassAppearance.AnimateAsync(outgoing, show: false, RemovalDuration),
                outgoing.ScaleToAsync(shrink, RemovalDuration, TransitionEasing));

            if (ReferenceEquals(_back, outgoing))
            {
                outgoing.IsVisible = false;
                outgoing.Scale = 1;
                outgoing.Apply(null);
            }
            return;
        }
#endif

        var tcs = new TaskCompletionSource();

        new Animation
        {
            { 0, 1, new Animation(v => incoming.Opacity = v, 0, 1) },
            { 0, 1, new Animation(v => incoming.Scale = v, shrink, 1) },
            // The old face is gone halfway, well before the new one has settled.
            { 0, 0.5, new Animation(v => outgoing.Opacity = v, outgoing.Opacity, 0) },
            { 0, 0.5, new Animation(v => outgoing.Scale = v, 1, shrink) },
        }.Commit(this, "Swap", 16, duration, TransitionEasing, (_, cancelled) =>
        {
            if (!cancelled && ReferenceEquals(_back, outgoing))
            {
                outgoing.IsVisible = false;
                outgoing.Scale = 1;
                outgoing.Apply(null);
            }

            incoming.Opacity = 1;
            incoming.Scale = 1;
            tcs.TrySetResult();
        });

        await tcs.Task;
    }

    /// <summary>One way of drawing the action: a text button, an icon button and a badge.</summary>
    sealed class Face : Grid
    {
        readonly PageActionView _owner;

        readonly Button _textButton;
        readonly ImageButton _imageButton;
        readonly Border _badge;
        readonly Label _badgeLabel;
        // The icon of a morphing action, drawn over its glass circle; taps go to the button under it.
        readonly Image _morphIcon = new()
        {
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
            IsVisible = false,
        };
        // An action's own view (PageAction.Content), drawn over its circle; taps go to the button under it.
        readonly ContentView _content = new()
        {
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true,
            IsVisible = false,
        };
        // A status (PageAction.IsStatus): a small glyph and secondary text, no button
        readonly HorizontalStackLayout _status;
        readonly Image _statusIcon = new() { WidthRequest = StatusGlyphSize, HeightRequest = StatusGlyphSize, VerticalOptions = LayoutOptions.Center };
        readonly Label _statusText = new() { FontSize = 13, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.NoWrap };
        const double StatusGlyphSize = 13;
        string? _currentSvg;
        PageAction? _action;
        // A confirm action leads the screen: tinted glass on iOS 26, a filled accent circle elsewhere. A selected
        // action (a toggle that is on) is filled the same way, with the foreground instead of the accent. A selected
        // Tinted action is washed instead: its tint at a low alpha under a glyph in the tint.
        bool _prominent;
        bool _selected;
        bool _washed;
        Color? _appliedTint;

        public Face(PageActionView owner)
        {
            _owner = owner;

            // Primary actions sit at the leading edge and secondary ones at the trailing edge; two
            // faces of different widths overlap at that edge.
            SetBinding(HorizontalOptionsProperty, new Binding(nameof(HorizontalOptions), source: owner));

            _textButton = new Button
            {
                BackgroundColor = Colors.Transparent,
                BorderWidth = 0,
                Margin = new Thickness(12, 0, 12, 0),
            };

            ButtonExtensions.SetCompact(_textButton, true);

            // Re-apply in HandlerChanged because the implicit Button style is applied when the
            // view enters the visual tree and can race with the initial assignment.
            // Direct SetValue (not a binding) definitively wins over any style setter.
            _textButton.HandlerChanged += (_, _) =>
            {
                if (_textButton.Handler is not null)
                    ApplyForeground();
            };

            _imageButton = new ImageButton
            {
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Center,
                BackgroundColor = Colors.Transparent,
                BorderWidth = 0,
                BorderColor = Colors.Transparent,
                CornerRadius = DeviceInfo.Platform == DevicePlatform.Android ? 24 : 0,
                // The button is the slot's size. MAUI's template style gives every ImageButton a 44-point minimum,
                // which in Windows' 32-point row made the button taller than the row, top-aligned, its glyph 6 points
                // below the caption buttons'.
                MinimumHeightRequest = 0,
                MinimumWidthRequest = 0,
            };
            _imageButton.ApplyCommonVisualStates(owner.HideDisabled);

            if (Circles)
            {
                _imageButton.HeightRequest = FilledSize;
                _imageButton.CornerRadius = (int)(FilledSize / 2);
                _imageButton.HorizontalOptions = LayoutOptions.Center;
                _imageButton.Margin = new Thickness(CircleInset, 0);
            }
            else
            {
                _imageButton.SetBinding(VisualElement.HeightRequestProperty, new Binding(nameof(HeightRequest), source: owner));
                _imageButton.SetBinding(ImageButton.PaddingProperty, new Binding(nameof(ButtonPadding), source: owner));
            }
            ApplyIconWidth();

            if (owner._glass)
            {
                // Compact zeroed the padding; the capsule needs some room around the text, and it
                // sits centred in the 44-point row rather than filling it. The capsule is the
                // button's edge, so it lines up with the page margin like an icon's circle; the
                // plain text button's inset would push it 12 points further in.
                _textButton.Margin = new Thickness(0);
                _textButton.Padding = new Thickness(14, 8);
                _textButton.VerticalOptions = LayoutOptions.Center;

                // The glass makes the slot visible, so the icon becomes a circle centred in it
                // rather than a pill hugging the screen edge.
                _imageButton.HorizontalOptions = LayoutOptions.Center;
                ApplyGlass();
            }

            _badgeLabel = new Label
            {
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.NoWrap,
            };

            // The same red the native tab badges use, so a count reads the same everywhere.
            _badge = new Border
            {
                Content = _badgeLabel,
                BackgroundColor = Color.FromArgb("#FF3B30"),
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                Padding = new Thickness(4, 0),
                MinimumWidthRequest = 16,
                HeightRequest = 16,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Start,
                // On the glass capsule the pill sits inside the slot's corner; on a plain text button
                // it sits past the text, which ends 12 points short of the edge.
                Margin = owner._glass ? new Thickness(0, 2, 6, 0) : new Thickness(0, 0, 0, 0),
                InputTransparent = true,
                IsVisible = false,
            };

            _status = new HorizontalStackLayout
            {
                Spacing = 6,
                Padding = new Thickness(8, 0),
                VerticalOptions = LayoutOptions.Center,
                IsVisible = false,
                Children = { _statusIcon, _statusText },
            };
            var statusTap = new TapGestureRecognizer();
            statusTap.Tapped += (_, _) =>
            {
                if (_action is { Command: { } command } action && command.CanExecute(action.CommandParameter))
                    command.Execute(action.CommandParameter);
            };
            _status.GestureRecognizers.Add(statusTap);

            Children.Add(_textButton);
            Children.Add(_imageButton);
            Children.Add(_morphIcon);
            Children.Add(_content);
            Children.Add(_badge);
            Children.Add(_status);

            ApplyForeground();
        }

        /// <summary>A status: the glyph in the action's tint and the text in the secondary label colour, nothing to press.</summary>
        void ApplyStatus(PageAction action)
        {
            Spin(null, action);
            _textButton.IsVisible = false;
            _imageButton.IsVisible = false;
            _morphIcon.IsVisible = false;
            _badge.IsVisible = false;
            _status.IsVisible = true;
            _status.Opacity = action.IsEnabled ? 1 : 0.4;
            _statusText.Text = action.Text ?? string.Empty;
            _statusText.FontSize = action.FontSize > 0 ? action.FontSize : 13;
            _statusText.FontFamily = action.FontFamily;
            ToolTipProperties.SetText(_status, action.Description);
            SemanticProperties.SetDescription(_status, action.Description ?? action.Text);
            ApplyStatusColors();
        }

        void ApplyStatusColors()
        {
            if (_action is not { IsStatus: true } action)
                return;

            var secondary = _owner.EffectiveForeground?.WithAlpha(0.6f) ?? (IsDark ? Color.FromArgb("#AEAEB2") : Color.FromArgb("#6C6C70"));
            _statusText.TextColor = secondary;
            var names = IPlatformApplication.Current?.Services.GetService<ResourceNameCache>();
            _statusIcon.IsVisible = !string.IsNullOrWhiteSpace(action.Icon) && names?.Resolve(action.Icon!) is not null;
            if (_statusIcon.IsVisible)
                _statusIcon.Source = SvgBitmapLoader.LoadFromEmbedded(names!.Resolve(action.Icon!)!, StatusGlyphSize, StatusGlyphSize,
                    Tint() ?? secondary, Thickness.Zero, lineWidthScale: (float)HeaderBarConstants.GlyphLineWidthScale, roundLineEnds: true);
        }

        /// <summary>
        /// The one glass button draws icons too: an icon action is an empty circle as tall as the
        /// row with the SVG drawn over it, a text action a capsule around its text.
        /// </summary>
        void ApplyMorphing(PageAction action, bool hasSvg)
        {
            var enabled = action.IsEnabled && !action.IsBusy;
            _imageButton.IsVisible = false;
            _textButton.IsVisible = true;
            _textButton.IsEnabled = enabled;
            _textButton.Opacity = enabled ? 1 : 0.4;
            // The glyph is not part of the glass button, so it dims on its own.
            _morphIcon.Opacity = enabled ? 1 : 0.4;

            ApplyBadge(action);
            SemanticProperties.SetDescription(_textButton, action.Description ?? (hasSvg ? null : action.Text));
            MenuButton.SetItems(_textButton, action.Menu);
            MenuButton.SetShowsSelection(_textButton, action.MenuShowsSelection);
            Haptics.SetOnTap(_textButton, action.Haptic);

            _currentSvg = hasSvg && !HasContent ? action.Icon : null;
            ApplyProminence(action);

            // The icon is not the glass button's image: a glass configuration that has held an
            // image draws later titles in the label colour, not the accent.
            _morphIcon.IsVisible = hasSvg && !HasContent;

            if (hasSvg || HasContent)
            {
                // Not an empty title: a glass button whose title goes empty draws its next one in
                // the label colour rather than the accent.
                _textButton.Text = "\u200B";
                _textButton.Padding = new Thickness(0);
                _textButton.WidthRequest = _owner.HeightRequest;
                _textButton.HeightRequest = _owner.HeightRequest;
                ApplyMorphingImage();
            }
            else
            {
                _textButton.Padding = new Thickness(14, 8);
                _textButton.WidthRequest = -1;
                _textButton.HeightRequest = -1;
                _textButton.Text = action.Text ?? string.Empty;
            }

            _textButton.Command = CommandGuards.Wrap(action.Command);
            _textButton.CommandParameter = action.CommandParameter;
            Spin(action.IsBusy && action.SpinsWhenBusy && hasSvg ? _morphIcon : null, action);
        }

        // The glyph at the size and weight a UIBarButtonItem's symbol has, tinted like the icon buttons.
        void ApplyMorphingImage()
        {
            var names = IPlatformApplication.Current?.Services.GetService<ResourceNameCache>();
            if (_currentSvg is not { } svg || names?.Resolve(svg) is not { } resource)
                return;

            var dark = Application.Current?.RequestedTheme == AppTheme.Dark;
            var tint = GlyphTint() ?? (dark ? Colors.White : Colors.Black);
            var size = GlyphSize(svg);
            _morphIcon.WidthRequest = size;
            _morphIcon.HeightRequest = size;
            _morphIcon.Source = SvgBitmapLoader.LoadFromEmbedded(resource, size, size, tint, Thickness.Zero, lineWidthScale: (float)LineWidthScale(svg), roundLineEnds: true);
        }

        public void ApplySize()
        {
            // With glass morphing the circle is the text button, sized when the action was applied.
            if ((_morphIcon.IsVisible && _currentSvg is not null) || HasContent && _owner._morph)
            {
                _textButton.WidthRequest = _owner.HeightRequest;
                _textButton.HeightRequest = _owner.HeightRequest;
            }
            ApplyIconWidth();
            ApplyShape();
            ApplyMorphingImage();
        }

        /// <summary>A glass icon is a circle as tall as the row; otherwise it fills the slot the bar gives it.</summary>
        public void ApplyIconWidth()
        {
            _imageButton.RemoveBinding(VisualElement.WidthRequestProperty);
            _imageButton.WidthRequest = _owner._glass ? _owner.HeightRequest : Filled || Circles ? FilledSide : _owner.IconWidth;
            if (!Filled && !Circles)
                _imageButton.CornerRadius = SubtleCornerRadius;
        }

        // WinUI's buttons are rounded rectangles with ControlCornerRadius, filled (AccentButtonStyle) or subtle; Fluent
        // has no round button. A slot wider than it is tall is a caption-row button, square like minimise and close.
        static readonly bool Fluent = DeviceInfo.Platform == DevicePlatform.WinUI;
        const int FluentCornerRadius = 4;

        int SubtleCornerRadius => Fluent && _owner.IconWidth <= _owner.HeightRequest ? FluentCornerRadius : 0;

        const double FilledSize = 40;

        // A filled circle no taller than its row: Windows' 32-point row clipped the 40-point circle to 40 by 32, and
        // WinUI drew its 20-point corners on that as a lopsided blob.
        double FilledSide => Circles || _owner.HeightRequest <= 0 ? FilledSize : Math.Min(FilledSize, _owner.HeightRequest);

        // How far a filled circle's outer edge sits inside its slot.
        const double GlyphInset = 5;

        // The back button's chevron has a size and weight of its own, as UIKit's back indicator does. A compact
        // button (shorter than the row) has a toolbar item's smaller glyph.
        double GlyphSize(string? svg) =>
            _owner.HeightRequest > 0 && _owner.HeightRequest < HeaderBarConstants.Height
                ? svg == HeaderBarConstants.BackGlyph ? HeaderBarConstants.CompactBackGlyphSize : HeaderBarConstants.CompactGlyphSize
            : svg == HeaderBarConstants.BackGlyph ? HeaderBarConstants.BackGlyphSize : HeaderBarConstants.GlyphSize;

        static double LineWidthScale(string? svg) =>
            svg == HeaderBarConstants.BackGlyph ? HeaderBarConstants.BackGlyphLineWidthScale : HeaderBarConstants.GlyphLineWidthScale;

        // The inset that centres the glyph at its size in the glass circle, the 40-point circle or the bare slot.
        Thickness GlyphPadding(string? svg)
        {
            var side = _owner._glass ? _owner.HeightRequest
                : Filled || Circles ? FilledSide
                : Math.Min(_owner.HeightRequest, _owner.IconWidth);
            return new Thickness(Math.Max(0, (side - GlyphSize(svg)) / 2));
        }

        // Material 3's icon button: a 40-point circle (the state layer, or the fill) centred in a 48-point
        // touch target, with a 24-point icon. Every icon button on Android has that shape, filled or not, so
        // they all sit the same way: the circle 8 points from the edge and the icon at the page margin.
        static readonly bool Circles = DeviceInfo.Platform == DevicePlatform.Android;
        const double CircleInset = 4;

        // Over a photo or a camera a bare icon disappears against light parts of the picture. Where there is no
        // glass to clear it, a clear-glass bar puts each button on a dark translucent circle, as Google's camera
        // and scanner apps do and Material asks for icon buttons over imagery.
        static readonly Color ScrimFill = Colors.Black.WithAlpha(0.4f);

        bool Scrim => !_owner._glass && !_prominent && _owner.Glass == HeaderBarGlass.Clear;

        // Under an Overlay header with regular glass, the button is a filled tonal icon button instead: a circle
        // in the surface container's tone, which reads over the picture as iOS 26's frosted glass does, where a
        // bare icon would not. Not on Android: Material 3's top app bar has standard icon buttons, with no
        // container, and a circle there stood further out than the page's content.
        bool Tonal => !_owner._glass && !_prominent && !Circles && _owner.Glass == HeaderBarGlass.Regular && _owner.OverContent;

        bool Filled => _prominent || _washed || Scrim || Tonal;

        // Slightly translucent, so the picture still shows through a little, as through glass.
        static readonly Color TonalLight = Color.FromRgba(0.95f, 0.95f, 0.96f, 0.88f);
        static readonly Color TonalDark = Color.FromRgba(0.17f, 0.17f, 0.18f, 0.88f);

        // The tone that contrasts with the icon: a light circle under a dark icon and the other way round, so a
        // white foreground chosen for a dark photo does not land on a light circle.
        Color TonalFill()
        {
            var icon = _owner.EffectiveForeground ?? (IsDark ? Colors.White : Colors.Black);
            return icon.GetLuminosity() > 0.5f ? TonalDark : TonalLight;
        }

        // A container stands in for the bar's background while the bar has none: as the background fades
        // in on scroll it fades out, and the button is a plain icon button on the bar.
        Color ContainerFill(Color fill)
        {
            var fade = Math.Round(1 - Math.Clamp(_owner.BackgroundProgress, 0, 1), 2);
            return fill.WithAlpha(fill.Alpha * (float)fade);
        }

        Color? _appliedFill;

        public void ApplyContainerFade()
        {
            if (Scrim || Tonal)
                ApplyForeground();
        }

        bool _filledShape;
        double _filledShapeSide;

        /// <summary>
        /// Without glass, a 40-point circle inside the slot for a filled button (Material 3's filled icon button),
        /// clear of the sheet's edge; otherwise the icon fills the slot.
        /// </summary>
        void ApplyShape()
        {
            var filled = Filled;
            var side = FilledSide;
            if (filled == _filledShape && side == _filledShapeSide)
                return;

            _filledShape = filled;
            _filledShapeSide = side;
            // An Android circle keeps its size and its glyph; only its fill changes
            if (!Circles && filled)
            {
                // The circle's outer edge goes where a bare glyph's would be, on whichever side the slot is,
                // so a circle and an icon line up with each other and with the page's content. Fluent's filled
                // button fills the slot instead, the same square a subtle button's hover fills.
                var leading = _owner.HorizontalOptions.Alignment == LayoutAlignment.Start;
                var outer = (leading ? _owner.ButtonPadding.Left : _owner.ButtonPadding.Right) + (Fluent ? 0 : GlyphInset);
                _imageButton.HorizontalOptions = leading ? LayoutOptions.Start : LayoutOptions.End;
                _imageButton.RemoveBinding(VisualElement.HeightRequestProperty);
                _imageButton.RemoveBinding(ImageButton.PaddingProperty);
                _imageButton.HeightRequest = side;
                _imageButton.Padding = new Thickness(0);
                _imageButton.Margin = leading ? new Thickness(outer, 0, 0, 0) : new Thickness(0, 0, outer, 0);
            }
            else if (!Circles)
            {
                _imageButton.HorizontalOptions = LayoutOptions.End;
                _imageButton.Margin = new Thickness(0);
                _imageButton.SetBinding(VisualElement.HeightRequestProperty, new Binding(nameof(HeightRequest), source: _owner));
                _imageButton.SetBinding(ImageButton.PaddingProperty, new Binding(nameof(ButtonPadding), source: _owner));
            }
            _imageButton.CornerRadius = Circles ? (int)(side / 2)
                : filled ? Fluent ? FluentCornerRadius : (int)(side / 2)
                : SubtleCornerRadius;
            _textButton.CornerRadius = !filled ? -1 : Fluent ? FluentCornerRadius : (int)Math.Round(_owner.HeightRequest / 2);
            if (!filled)
            {
                _imageButton.ApplyCommonVisualStates(_owner.HideDisabled);
                _appliedFill = null;
            }

            if (_imageButton.Behaviors.OfType<SvgImageSourceBehavior>().FirstOrDefault() is { } svg)
                svg.Padding = GlyphPadding(svg.Svg);
        }

        /// <summary>
        /// The prominent look of a confirm: the glass tinted with the accent (iOS 26's prominent bar button), or
        /// without glass a filled accent circle; the glyph or text in the colour that reads on the accent. A selected
        /// action takes the same look in the foreground colour, a tinted one in its tint. A selected Tinted action is
        /// washed with its tint.
        /// </summary>
        void ApplyProminence(PageAction action)
        {
            var selected = action.IsSelected;
            var washed = selected && action.SelectedStyle == PageActionSelectedStyle.Tinted;
            var prominent = action.Role == PageActionRole.Confirm || selected && !washed;
            var tint = Tint();
            if (prominent == _prominent && washed == _washed && selected == _selected && Equals(tint, _appliedTint))
                return;

            _selected = selected;
            _appliedTint = tint;
            if (prominent == _prominent && washed == _washed)
            {
                ApplyForeground();
                return;
            }

            _prominent = prominent;
            _washed = washed;
            if (_owner._glass)
                ApplyGlass();
            else
                ApplyShape();
            ApplyIconWidth();
            ApplyForeground();
        }

        // The common states set the background, and a state's value outranks the fill set on the button,
        // so a filled button gets states of its own: the fill, lighter while pressed, dimmed when disabled
        void ApplyFilledStates(Color fill)
        {
            var group = new VisualStateGroup { Name = "CommonStates" };
            void Add(string name, Color background, double opacity)
            {
                var state = new VisualState { Name = name };
                state.Setters.Add(new Setter { Property = VisualElement.BackgroundColorProperty, Value = background });
                state.Setters.Add(new Setter { Property = VisualElement.OpacityProperty, Value = opacity });
                group.States.Add(state);
            }
            Add("Normal", fill, 1);
            Add("PointerOver", fill, 1);
            // A container faded out with the bar's background leaves Material's state layer as the only press feedback
            var pressed = fill.Alpha < 0.1f
                ? (IsDark ? Colors.White : Colors.Black).WithAlpha(0.1f)
                : fill.WithAlpha(fill.Alpha * 0.75f);
            Add("Pressed", pressed, 1);
            Add("Disabled", fill, _owner.HideDisabled ? 0 : 0.4);
            VisualStateManager.SetVisualStateGroups(_imageButton, [group]);
        }

        static bool IsDark => Application.Current?.RequestedTheme == AppTheme.Dark
            || (Application.Current?.RequestedTheme != AppTheme.Light
                && Application.Current?.PlatformAppTheme == AppTheme.Dark);

        static Color Accent() => SpineColors.Accent(IsDark ? AppTheme.Dark : AppTheme.Light);

        Color? Tint() => _action is null ? null : IsDark ? _action.DarkTint ?? _action.Tint : _action.Tint;

        Color Fill() => Tint() ?? (_selected
            ? _owner.EffectiveForeground ?? (IsDark ? Colors.White : Colors.Black)
            : Accent());

        Color OnFill() => SpineAccent.TextOn(Fill());

        // Light enough that the glass or the bar still reads as itself, strong enough to tell on from off.
        const float WashAlpha = 0.15f;

        Color Wash() => (Tint() ?? Accent()).WithAlpha(WashAlpha);

        // Null leaves an icon to the bar's own light or dark glyph.
        Color? GlyphTint() => _prominent ? OnFill() : _washed ? Tint() ?? Accent() : Tint() ?? _owner.EffectiveForeground;

        /// <summary>Holds the face at its current size while it fades out.</summary>
        public void Freeze()
        {
            if (Width > 0)
                WidthRequest = Width;
        }

        public void ApplyHideDisabled()
        {
            if (!Filled || _owner._glass)
            {
                _imageButton.ApplyCommonVisualStates(_owner.HideDisabled);
                return;
            }

            // The filled states dim a disabled button by HideDisabled too
            _appliedFill = null;
            ApplyForeground();
        }

        public void ApplyGlass()
        {
            if (!_owner._glass)
            {
                ApplyShape();
                ApplyIconWidth();
                ApplyForeground();
                return;
            }

            var style = (_prominent || _washed, _owner.Glass) switch
            {
                (false, _) when _owner.InGroup => GlassStyle.Transient,
                (true, HeaderBarGlass.Clear) => GlassStyle.ProminentClear,
                (true, _) => GlassStyle.Prominent,
                (false, HeaderBarGlass.Clear) => GlassStyle.Clear,
                (false, HeaderBarGlass.Transient) => GlassStyle.Transient,
                _ => GlassStyle.Regular,
            };
            Extensions.Glass.SetStyle(_imageButton, style);
            Extensions.Glass.SetStyle(_textButton, style);
        }

        /// <summary>
        /// The pill with the badge's text, or a dot when the action asks for one and has no text.
        /// </summary>
        void ApplyBadge(PageAction action)
        {
            bool text = !string.IsNullOrEmpty(action.Badge);
            bool dot = !text && action.ShowsDot;

            _badgeLabel.Text = text ? action.Badge : string.Empty;
            _badgeLabel.IsVisible = text;
            _badge.BackgroundColor = BadgeFill();
            _badge.Padding = dot ? Thickness.Zero : new Thickness(4, 0);
            _badge.MinimumWidthRequest = dot ? DotSize : 16;
            _badge.WidthRequest = dot ? DotSize : -1;
            _badge.HeightRequest = dot ? DotSize : 16;
            _badge.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = dot ? DotSize / 2 : 8 };
            // The dot's centre where the pill's would be, so it sits in the same corner.
            _badge.Margin = (_owner._glass, dot) switch
            {
                (true, true) => new Thickness(0, 5, 9, 0),
                (true, false) => new Thickness(0, 2, 6, 0),
                (false, true) => new Thickness(0, 3, 3, 0),
                _ => Thickness.Zero,
            };
            _badge.IsVisible = text || dot;
        }

        const double DotSize = 10;

        Color BadgeFill() =>
            (_action is null ? null : IsDark ? _action.DarkBadgeColor ?? _action.BadgeColor : _action.BadgeColor)
            ?? Color.FromArgb("#FF3B30");

        public void ApplyForeground()
        {
            _badge.BackgroundColor = BadgeFill();

            // Read again on every theme or accent change, so the prominent fill follows the accent
            var fill = _prominent ? Fill()
                : Scrim ? ContainerFill(ScrimFill)
                : Tonal ? ContainerFill(TonalFill())
                : _washed ? Wash()
                : Colors.Transparent;
            _imageButton.BackgroundColor = fill;
            _textButton.BackgroundColor = fill;

            // The states are rebuilt only when the fill changes: a fade calls this on every scroll frame
            if (Filled && !_owner._glass && !fill.Equals(_appliedFill))
            {
                _appliedFill = fill;
                ApplyFilledStates(fill);
            }

            _textButton.TextColor = GlyphTint() ?? Accent();

            if (_imageButton.Behaviors.OfType<SvgImageSourceBehavior>().FirstOrDefault() is { } svg)
            {
                svg.TintColor = GlyphTint();
                svg.UpdateImage();
            }

            if (_owner._morph && _morphIcon.IsVisible)
                ApplyMorphingImage();
            ApplyStatusColors();
        }

        // The glyph turning for a busy action that spins, or null; any other busy action only dims.
        View? _spinning;
        PageAction? _spinningFor;

        bool HasContent => _content.Content is not null;

        /// <summary>
        /// Puts the action's own view on this face. A view has one parent, so it leaves the other face
        /// first: during a swap the same action can be applied to both.
        /// </summary>
        void ApplyContent(View? view, PageAction? action)
        {
            if (ReferenceEquals(_content.Content, view))
            {
                _content.IsVisible = view is not null;
                _content.Opacity = action is { IsEnabled: true, IsBusy: false } ? 1 : 0.4;
                return;
            }

            if (view?.Parent is ContentView other && !ReferenceEquals(other, _content))
                other.Content = null;

            _content.Content = view;
            _content.IsVisible = view is not null;
            _content.Opacity = action is { IsEnabled: true, IsBusy: false } ? 1 : 0.4;
        }

        void Spin(View? glyph, PageAction? action)
        {
            if (ReducedMotion.IsOn)
                glyph = null;
            if (glyph == _spinning && action == _spinningFor)
                return;
            // The face is reused for the next page's action (often Back): its glyph stops at once rather than
            // finishing a turn that is no longer its own.
            BusySpin.Set(_spinning, false, finish: action == _spinningFor);
            // Not yet realised: left unset so the next Apply tries again.
            _spinning = BusySpin.Set(glyph, true) ? glyph : null;
            _spinningFor = _spinning is null ? null : action;
        }

        public void Apply(PageAction? action)
        {
            _action = action;
            WidthRequest = -1;
            ApplyIconWidth();

            ApplyContent(action is { IsVisible: true, IsStatus: false } ? action.Content : null, action);

            if (action is null || !action.IsVisible)
            {
                Spin(null, action);
                _textButton.IsVisible = false;
                _imageButton.IsVisible = false;
                _badge.IsVisible = false;
                _status.IsVisible = false;

                // A hidden button would keep the page of the action it last had.
                if (action is null)
                {
                    _textButton.Command = null;
                    _imageButton.Command = null;
                }

                return;
            }

            if (action.IsStatus)
            {
                ApplyStatus(action);
                return;
            }
            _status.IsVisible = false;

            var hasSvg = !string.IsNullOrWhiteSpace(action.Icon);

            if (_owner._morph)
            {
                ApplyMorphing(action, hasSvg);
                return;
            }

            var enabled = action.IsEnabled && !action.IsBusy;
            var circle = hasSvg || HasContent;
            _imageButton.IsVisible = circle;
            _textButton.IsVisible = !circle;
            _imageButton.IsEnabled = enabled;
            _textButton.IsEnabled = enabled;
            // The app's Disabled visual state may not reach a button whose colour is set directly.
            _imageButton.Opacity = enabled ? 1 : 0.4;
            _textButton.Opacity = enabled ? 1 : 0.4;
            Spin(action.IsBusy && action.SpinsWhenBusy && hasSvg && !HasContent ? _imageButton : null, action);

            SemanticProperties.SetDescription(_imageButton, action.Description);
            SemanticProperties.SetDescription(_textButton, action.Description);
            ApplyProminence(action);

            MenuButton.SetItems(_imageButton, action.Menu);
            MenuButton.SetItems(_textButton, action.Menu);
            MenuButton.SetShowsSelection(_textButton, action.MenuShowsSelection);
            Haptics.SetOnTap(_imageButton, action.Haptic);
            Haptics.SetOnTap(_textButton, action.Haptic);
            ApplyBadge(action);

            if (HasContent)
            {
                // An empty circle: the view is drawn over it.
                if (_currentSvg is not null)
                {
                    _imageButton.Behaviors.Clear();
                    _imageButton.Source = null;
                    _currentSvg = null;
                }

                _imageButton.Command = CommandGuards.Wrap(action.Command);
                _imageButton.CommandParameter = action.CommandParameter;
            }
            else if (hasSvg)
            {
                if (action.Icon != _currentSvg)
                {
                    _imageButton.Behaviors.Clear();
                    var behavior = new SvgImageSourceBehavior
                    {
                        Svg = action.Icon!,
                        LightTintColor = Colors.Black,
                        DarkTintColor = Colors.White,
                        TintColor = GlyphTint(),
                        Padding = GlyphPadding(action.Icon),
                        LineWidthScale = LineWidthScale(action.Icon),
                        RoundLineEnds = true,
                    };
                    _imageButton.Behaviors.Add(behavior);
                    _currentSvg = action.Icon;
                }

                _imageButton.Command = CommandGuards.Wrap(action.Command);
                _imageButton.CommandParameter = action.CommandParameter;
            }
            else
            {
                if (_currentSvg is not null)
                {
                    _imageButton.Behaviors.Clear();
                    _currentSvg = null;
                }

                _textButton.Text = action.Text ?? string.Empty;
                _textButton.Command = CommandGuards.Wrap(action.Command);
                _textButton.CommandParameter = action.CommandParameter;
            }
        }
    }
}
