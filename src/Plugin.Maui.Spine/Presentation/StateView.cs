using System.ComponentModel;
using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.Svg;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// Shows its content, or the loading, error or empty state of a <see cref="TaskState"/> in its
/// place. The content is an ordinary child with the page's binding context; bind it to the state's
/// <c>Value</c>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><b>Loading</b> (and not started): <see cref="LoadingTemplate"/>, or the content when the state
/// has a placeholder, so a skeleton can be drawn over it. The same content view then shows the result;
/// nothing is rebuilt.</item>
/// <item><b>Refreshing</b> and <b>Success</b>: the content.</item>
/// <item><b>Empty</b>: <see cref="EmptyTemplate"/>. <b>Error</b>: <see cref="ErrorTemplate"/>.</item>
/// <item><b>A refresh that failed</b> while a result is shown (<see cref="TaskState.HasRefreshError"/>): a
/// line above the content, which stays until a load succeeds (<see cref="RefreshErrorText"/>,
/// <see cref="ShowRefreshError"/>).</item>
/// </list>
/// The state templates get the <see cref="TaskState"/> as binding context (<c>ErrorMessage</c>,
/// <c>LoadCommand</c>). A template not set on the view is taken from the application resource
/// <c>DefaultStateViewLoadingTemplate</c>, <c>DefaultStateViewErrorTemplate</c> or
/// <c>DefaultStateViewEmptyTemplate</c>, and otherwise drawn by Spine: a spinner in the app's
/// accent, the error's message with a retry button, and an empty state of <see cref="EmptyIcon"/>,
/// <see cref="EmptyTitle"/>, <see cref="EmptyText"/> and one action, which is a line of text when only the text is set.
/// </remarks>
/// <example>
/// <code>
/// &lt;StateView State="{Binding Competitions}"&gt;
///     &lt;CollectionView ItemsSource="{Binding Competitions.Value}" /&gt;
/// &lt;/StateView&gt;
/// </code>
/// </example>
public class StateView : ContentView
{
    /// <summary>The load whose state is shown.</summary>
    public static readonly BindableProperty StateProperty = BindableProperty.Create(
        nameof(State), typeof(TaskState), typeof(StateView),
        propertyChanged: static (bindable, oldValue, newValue) => ((StateView)bindable).OnStateChanged((TaskState?)oldValue, (TaskState?)newValue));

    /// <summary>What is shown while there is nothing to show yet.</summary>
    public static readonly BindableProperty LoadingTemplateProperty = BindableProperty.Create(
        nameof(LoadingTemplate), typeof(DataTemplate), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).Rebuild(ref ((StateView)bindable)._loadingView));

    /// <summary>What is shown when the load failed with nothing earlier to show.</summary>
    public static readonly BindableProperty ErrorTemplateProperty = BindableProperty.Create(
        nameof(ErrorTemplate), typeof(DataTemplate), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).Rebuild(ref ((StateView)bindable)._errorView));

    /// <summary>What is shown when the result is empty.</summary>
    public static readonly BindableProperty EmptyTemplateProperty = BindableProperty.Create(
        nameof(EmptyTemplate), typeof(DataTemplate), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).Rebuild(ref ((StateView)bindable)._emptyView));

    /// <summary>The text of Spine's own empty state.</summary>
    public static readonly BindableProperty EmptyTextProperty = BindableProperty.Create(
        nameof(EmptyText), typeof(string), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).ApplyEmpty());

    /// <summary>The title of Spine's own empty state.</summary>
    public static readonly BindableProperty EmptyTitleProperty = BindableProperty.Create(
        nameof(EmptyTitle), typeof(string), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).ApplyEmpty());

    /// <summary>The icon of Spine's own empty state.</summary>
    public static readonly BindableProperty EmptyIconProperty = BindableProperty.Create(
        nameof(EmptyIcon), typeof(string), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).ApplyEmpty());

    /// <summary>The text of the button in Spine's own empty state.</summary>
    public static readonly BindableProperty EmptyActionTextProperty = BindableProperty.Create(
        nameof(EmptyActionText), typeof(string), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).ApplyEmpty());

    /// <summary>What the button in Spine's own empty state runs.</summary>
    public static readonly BindableProperty EmptyActionCommandProperty = BindableProperty.Create(
        nameof(EmptyActionCommand), typeof(ICommand), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).ApplyEmpty());

    /// <summary>The parameter of <see cref="EmptyActionCommand"/>.</summary>
    public static readonly BindableProperty EmptyActionCommandParameterProperty = BindableProperty.Create(
        nameof(EmptyActionCommandParameter), typeof(object), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).ApplyEmpty());

    /// <summary>The text of the line shown when a refresh failed.</summary>
    public static readonly BindableProperty RefreshErrorTextProperty = BindableProperty.Create(
        nameof(RefreshErrorText), typeof(string), typeof(StateView),
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).ApplyRefreshErrorText());

    /// <summary>Whether a refresh that failed shows a line above the content.</summary>
    public static readonly BindableProperty ShowRefreshErrorProperty = BindableProperty.Create(
        nameof(ShowRefreshError), typeof(bool), typeof(StateView), true,
        propertyChanged: static (bindable, _, _) => ((StateView)bindable).Update());

    /// <summary>The load whose state is shown.</summary>
    public TaskState? State
    {
        get => (TaskState?)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    /// <summary>What is shown while there is nothing to show yet, with the <see cref="TaskState"/> as binding context.</summary>
    public DataTemplate? LoadingTemplate
    {
        get => (DataTemplate?)GetValue(LoadingTemplateProperty);
        set => SetValue(LoadingTemplateProperty, value);
    }

    /// <summary>
    /// What is shown when the load failed with nothing earlier to show, with the <see cref="TaskState"/>
    /// as binding context: <c>ErrorMessage</c> for the text, <c>LoadCommand</c> for a retry button.
    /// </summary>
    public DataTemplate? ErrorTemplate
    {
        get => (DataTemplate?)GetValue(ErrorTemplateProperty);
        set => SetValue(ErrorTemplateProperty, value);
    }

    /// <summary>What is shown when the result is empty, with the <see cref="TaskState"/> as binding context.</summary>
    public DataTemplate? EmptyTemplate
    {
        get => (DataTemplate?)GetValue(EmptyTemplateProperty);
        set => SetValue(EmptyTemplateProperty, value);
    }

    /// <summary>
    /// The text of Spine's own empty state, when there is no <see cref="EmptyTemplate"/>: the one line it
    /// has, or the line under <see cref="EmptyTitle"/>. With neither set the state shows
    /// <c>Spine.State.Empty.Title</c> from the strings.
    /// </summary>
    public string? EmptyText
    {
        get => (string?)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    /// <summary>The main line of Spine's own empty state, in the platform's title style: "No matches".</summary>
    public string? EmptyTitle
    {
        get => (string?)GetValue(EmptyTitleProperty);
        set => SetValue(EmptyTitleProperty, value);
    }

    /// <summary>
    /// The icon over Spine's own empty state: the file name of an SVG among the app's embedded SVG files
    /// (<c>"search.svg"</c>), drawn in the secondary text colour.
    /// </summary>
    public string? EmptyIcon
    {
        get => (string?)GetValue(EmptyIconProperty);
        set => SetValue(EmptyIconProperty, value);
    }

    /// <summary>The text of the one button under Spine's own empty state; no button when unset.</summary>
    public string? EmptyActionText
    {
        get => (string?)GetValue(EmptyActionTextProperty);
        set => SetValue(EmptyActionTextProperty, value);
    }

    /// <summary>What the empty state's button runs. It keeps the binding context of the <see cref="StateView"/>, the page's.</summary>
    public ICommand? EmptyActionCommand
    {
        get => (ICommand?)GetValue(EmptyActionCommandProperty);
        set => SetValue(EmptyActionCommandProperty, value);
    }

    /// <summary>The parameter of <see cref="EmptyActionCommand"/>.</summary>
    public object? EmptyActionCommandParameter
    {
        get => GetValue(EmptyActionCommandParameterProperty);
        set => SetValue(EmptyActionCommandParameterProperty, value);
    }

    /// <summary>
    /// The text of the line above the content when a refresh failed while a result is shown. Default
    /// <c>Spine.State.RefreshError</c> from the strings.
    /// </summary>
    public string? RefreshErrorText
    {
        get => (string?)GetValue(RefreshErrorTextProperty);
        set => SetValue(RefreshErrorTextProperty, value);
    }

    /// <summary>
    /// Whether a refresh that failed while a result is shown draws a line above the content, until a load
    /// succeeds. Default <see langword="true"/>; a page that shows <see cref="TaskState.HasRefreshError"/>
    /// in its own way turns it off.
    /// </summary>
    public bool ShowRefreshError
    {
        get => (bool)GetValue(ShowRefreshErrorProperty);
        set => SetValue(ShowRefreshErrorProperty, value);
    }

    private ContentPresenter? _presenter;
    private ContentView? _stateHost;
    private View? _loadingView;
    private View? _errorView;
    private View? _emptyView;
    private Image? _emptyIcon;
    private Label? _emptyTitle;
    private Label? _emptyText;
    private Button? _emptyAction;
    private ContentView? _refreshErrorHost;
    private Grid? _refreshError;
    private Label? _refreshErrorLabel;
    private View? _insetSource;
    private TaskState? _subscribed;
    private TaskStateStatus? _lastStatus;

    /// <summary>Creates the view.</summary>
    public StateView()
    {
        ControlTemplate = new ControlTemplate(() =>
        {
            // A reapplied template must not leave a state view parented to the old host.
            _stateHost?.Content = null;

            _refreshErrorHost?.Content = null;

            _presenter = new ContentPresenter();
            _stateHost = new ContentView { BindingContext = State };
            _refreshErrorHost = new ContentView { IsVisible = false };
            Grid.SetRow(_presenter, 1);
            Grid.SetRow(_stateHost, 1);
            Update();

            return new Grid
            {
                RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
                Children = { _refreshErrorHost, _presenter, _stateHost },
            };
        });

        Loaded += (_, _) => Subscribe(State);
        SizeChanged += (_, _) => ApplyRefreshErrorInset();
        Unloaded += (_, _) =>
        {
            Subscribe(null);
            FollowInset(null);
        };
    }

    private void OnStateChanged(TaskState? oldValue, TaskState? newValue)
    {
        if (_subscribed is not null || IsLoaded)
            Subscribe(newValue);

        _stateHost?.BindingContext = newValue;
        Update();
    }

    private void Subscribe(TaskState? state)
    {
        if (ReferenceEquals(_subscribed, state))
            return;

        _subscribed?.PropertyChanged -= OnStatePropertyChanged;
        _subscribed = state;
        _subscribed?.PropertyChanged += OnStatePropertyChanged;
        Update();
    }

    private void OnStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(TaskState.Status) or nameof(TaskState.HasRefreshError) or null or ""))
            return;

        if (Dispatcher is { IsDispatchRequired: true } dispatcher)
            dispatcher.Dispatch(Update);
        else
            Update();
    }

    private void Rebuild(ref View? view)
    {
        view = null;
        Update();
    }

    private void Update()
    {
        if (_presenter is null || _stateHost is null)
            return;

        var state = State;
        var showContent = state?.Status switch
        {
            null or TaskStateStatus.Success or TaskStateStatus.Refreshing => true,
            TaskStateStatus.NotStarted or TaskStateStatus.Loading => state.HasPlaceholder,
            _ => false,
        };

        var stateView = showContent ? null : state!.Status switch
        {
            TaskStateStatus.Empty => _emptyView ??= Create(EmptyTemplate, "DefaultStateViewEmptyTemplate", CreateDefaultEmpty),
            TaskStateStatus.Error => _errorView ??= Create(ErrorTemplate, "DefaultStateViewErrorTemplate", CreateDefaultError),
            _ => _loadingView ??= Create(LoadingTemplate, "DefaultStateViewLoadingTemplate", CreateDefaultLoading),
        };

        _presenter.IsVisible = showContent;

        if (!ReferenceEquals(_stateHost.Content, stateView))
            _stateHost.Content = stateView;

        _stateHost.IsVisible = stateView is not null;

        // The line comes and goes once the refresh is over, and not in the same turn: a RefreshView ends its
        // refresh on the same change. On iOS the refresh control holds a part of the list's inset until then and
        // animates the list back to its top afterwards, and an inset handed over meanwhile is left wrong.
        var refreshEnded = _lastStatus == TaskStateStatus.Refreshing;
        _lastStatus = state?.Status;

        if (state?.Status != TaskStateStatus.Refreshing && WantsRefreshError != _refreshErrorHost.IsVisible)
        {
            var apple = DeviceInfo.Platform == DevicePlatform.iOS || DeviceInfo.Platform == DevicePlatform.MacCatalyst;
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(refreshEnded && apple ? 600 : 1), () =>
            {
                if (State?.Status != TaskStateStatus.Refreshing)
                    UpdateRefreshError(WantsRefreshError);
            });
        }
    }

    private bool WantsRefreshError => ShowRefreshError && _subscribed is not null && State is { HasRefreshError: true };

    private void UpdateRefreshError(bool show)
    {
        if (_refreshErrorHost is not { } host || show == host.IsVisible)
            return;

        if (show)
        {
            host.Content ??= _refreshError ??= CreateRefreshError();
            FollowInset(FindInsetSource(this));
        }
        else
        {
            FollowInset(null);
        }

        host.IsVisible = show;
        ApplyRefreshErrorInset();
    }

    // The page's scroll view under this view keeps clear of the header bar it scrolls under. While the
    // line shows above it, the line does that in its place, or it would sit behind the bar.
    private void FollowInset(View? source)
    {
        if (ReferenceEquals(_insetSource, source))
            return;

        if (_insetSource is { } old)
        {
            old.PropertyChanged -= OnInsetSourcePropertyChanged;
            old.SetValue(SafeArea.TopTakenProperty, false);
        }

        _insetSource = source;

        if (source is not null)
        {
            source.PropertyChanged += OnInsetSourcePropertyChanged;
            source.SetValue(SafeArea.TopTakenProperty, true);
        }
    }

    private void OnInsetSourcePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == SafeArea.PageTopInsetProperty.PropertyName)
            ApplyRefreshErrorInset();
    }

    private void ApplyRefreshErrorInset()
    {
        if (_refreshError is not { } line)
            return;

        // A view that reaches the page's sides holds a list that keeps the page margin inside itself;
        // anywhere else the line starts where the view does.
        var side = ReachesPageSides() ? HeaderBarConstants.PageMargin : 0;
        var top = _insetSource is { } source ? (double)source.GetValue(SafeArea.PageTopInsetProperty) : 0;
        line.Padding = new Thickness(side, top + 8, side, 8);
    }

    private bool ReachesPageSides()
    {
        var x = 0d;

        for (Element? element = this; element is VisualElement visual; element = element.Parent)
        {
            if (element is INavigable)
                return Width > 0 && Math.Abs(x) < 0.5 && Math.Abs(visual.Width - Width) < 0.5;

            x += visual.X;
        }

        return false;
    }

    private static View? FindInsetSource(Element element)
    {
        foreach (var child in ((IVisualTreeElement)element).GetVisualChildren())
        {
            if (child is View view && view is ScrollView or ItemsView && SafeArea.GetScrollInset(view) != PageEdges.None)
                return view;

            if (child is Element nested && FindInsetSource(nested) is { } found)
                return found;
        }

        return null;
    }

    private Grid CreateRefreshError()
    {
        var mark = new Microsoft.Maui.Controls.Shapes.Path
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M25 8L44 42L6 42Z M25 20L25 31 M25 36.4L25 36.6")!,
            StrokeThickness = 1.4,
            StrokeLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Aspect = Stretch.Uniform,
            WidthRequest = 15,
            HeightRequest = 15,
            VerticalOptions = LayoutOptions.Center,
        };

        _refreshErrorLabel = new Label
        {
            Style = SpineStyles.Label(SpineTextStyle.Footnote),
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 2,
        };
        Grid.SetColumn(_refreshErrorLabel, 1);
        ApplyRefreshErrorText();

        var line = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 6,
            Children = { mark, _refreshErrorLabel },
        };

        void ApplyInk()
        {
            var ink = SpineColors.SecondaryText(Application.Current?.RequestedTheme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light);
            mark.Stroke = new SolidColorBrush(ink);
            _refreshErrorLabel.TextColor = ink;
        }

        ApplyInk();
        SpineTheme.Track(line, ApplyInk);

        return line;
    }

    private void ApplyRefreshErrorText()
    {
        if (_refreshErrorLabel is not { } label)
            return;

        if (RefreshErrorText is { } text)
        {
            label.RemoveBinding(Label.TextProperty);
            label.Text = text;
        }
        else
        {
            label.SetBinding(Label.TextProperty, SpineString("Spine.State.RefreshError"));
        }
    }

    private static View Create(DataTemplate? template, string resourceKey, Func<View> fallback)
    {
        template ??= Application.Current?.Resources.TryGetValue(resourceKey, out var resource) == true
            ? resource as DataTemplate
            : null;

        return template?.CreateContent() as View ?? fallback();
    }

    private static View CreateDefaultLoading()
    {
        var indicator = new ActivityIndicator
        {
            IsRunning = true,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(24),
        };

        indicator.SetBinding(SemanticProperties.DescriptionProperty, SpineString("Spine.State.Loading"));
        ApplyAccent(indicator);
        SpineTheme.Track(indicator, () => ApplyAccent(indicator));

        return indicator;
    }

    private static void ApplyAccent(ActivityIndicator indicator)
    {
        var theme = Application.Current?.RequestedTheme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light;

        if (SpineTheme.GetAccent(theme) is { } accent)
            indicator.Color = accent;
    }

    private static View CreateDefaultError()
    {
        var title = new Label
        {
            FontSize = PlatformValue.IsMacIdiom ? 13 : 17,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center,
        };
        title.SetBinding(Label.TextProperty, SpineString("Spine.State.Error.Title"));

        var message = new Label
        {
            FontSize = 14,
            Opacity = 0.6,
            HorizontalTextAlignment = TextAlignment.Center,
        };
        message.SetBinding(Label.TextProperty, nameof(TaskState.ErrorMessage));
        message.SetBinding(IsVisibleProperty, nameof(TaskState.HasError));

        var retry = new Button
        {
            Style = ActionStyle,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 10, 0, 0),
        };
        retry.SetBinding(Button.TextProperty, SpineString("Spine.State.Error.Retry"));
        retry.SetBinding(Button.CommandProperty, nameof(TaskState.LoadCommand));

        return new VerticalStackLayout
        {
            Spacing = 6,
            Padding = new Thickness(24),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { title, message, retry },
        };
    }

    // The button under a state: the platform's quiet button, text in the accent on Apple's platforms and tonal elsewhere.
    private static Style ActionStyle => SpineStyles.Button(
        DeviceInfo.Platform == DevicePlatform.iOS || DeviceInfo.Platform == DevicePlatform.MacCatalyst ? SpineButtonRole.Plain : SpineButtonRole.Tonal);

    private View CreateDefaultEmpty()
    {
        _emptyIcon = new Image
        {
            WidthRequest = PlatformValue.IsMacIdiom ? 36 : 48,
            HeightRequest = PlatformValue.IsMacIdiom ? 36 : 48,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 0, 0, 6),
        };
        AutomationProperties.SetIsInAccessibleTree(_emptyIcon, false);

        _emptyTitle = new Label
        {
            Style = SpineStyles.Label(SpineTextStyle.Title),
            HorizontalTextAlignment = TextAlignment.Center,
        };
        SemanticProperties.SetHeadingLevel(_emptyTitle, SemanticHeadingLevel.Level2);

        _emptyText = new Label
        {
            FontSize = 15,
            Opacity = 0.6,
            HorizontalTextAlignment = TextAlignment.Center,
        };

        _emptyAction = new Button
        {
            Style = ActionStyle,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 10, 0, 0),
        };

        var icon = _emptyIcon;
        SpineTheme.Track(icon, () => ApplyEmptyIconInk(icon));
        ApplyEmpty();

        return new VerticalStackLayout
        {
            Spacing = 6,
            Padding = new Thickness(24),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { _emptyIcon, _emptyTitle, _emptyText, _emptyAction },
        };
    }

    private static void ApplyEmptyIconInk(Image icon)
    {
        SvgImageSource.SetLightTintColor(icon, SpineColors.SecondaryText(AppTheme.Light));
        SvgImageSource.SetDarkTintColor(icon, SpineColors.SecondaryText(AppTheme.Dark));
    }

    private void ApplyEmpty()
    {
        if (_emptyIcon is not { } icon || _emptyTitle is not { } title || _emptyText is not { } text || _emptyAction is not { } action)
            return;

        icon.IsVisible = !string.IsNullOrEmpty(EmptyIcon);

        if (icon.IsVisible)
        {
            ApplyEmptyIconInk(icon);

            if (SvgImageSource.GetSvg(icon) != EmptyIcon)
                SvgImageSource.SetSvg(icon, EmptyIcon!);
        }

        title.Text = EmptyTitle;
        title.IsVisible = !string.IsNullOrEmpty(EmptyTitle);

        // With nothing set the state is the one line it always was; under a title only the app's own text shows.
        text.RemoveBinding(Label.TextProperty);
        text.IsVisible = true;

        if (EmptyText is { } own)
            text.Text = own;
        else if (title.IsVisible)
            text.IsVisible = false;
        else
            text.SetBinding(Label.TextProperty, SpineString("Spine.State.Empty.Title"));

        action.Text = EmptyActionText;
        action.Command = EmptyActionCommand;
        action.CommandParameter = EmptyActionCommandParameter;
        action.IsVisible = !string.IsNullOrEmpty(EmptyActionText);
    }

    private static BindingBase SpineString(string key) => new StringExtension { Key = key }.ProvideValue(null!);
}
