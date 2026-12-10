using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Services;

internal sealed class ThemeService(SpineOptions options) : IThemeService
{
    private const string PreferenceKey = "Spine.Theme";
    private const string AccentPreferenceKey = "Spine.Accent";

    private readonly ResourceDictionary _tokens = [];
    private Application? _app;
    private SpineAccent? _accent;

    // The accent the app's own resources declare, read before the token dictionary shadows them,
    // so setting the accent back to null restores it.
    private SpineAccent? _ownAccent;
    private bool _merged;

    // Spine's colour keys that the app does not define itself, in its resources or its token dictionaries.
    private string[] _colorKeys = [];

    // The accent keys the app does not define itself; only looked at when the app has no accent at all.
    private readonly HashSet<string> _freeAccentKeys = [];

    // Application.RequestedThemeChanged is a weak event: a handler held only by the event manager
    // is collected and silently stops running. The field roots it for the service's lifetime.
    private EventHandler<AppThemeChangedEventArgs>? _handler;

    public AppTheme Current
    {
        get => _app?.UserAppTheme ?? AppTheme.Unspecified;
        set
        {
            if (options.Theme.Persist)
                Preferences.Default.Set(PreferenceKey, (int)value);

            if (_app is not null)
                _app.UserAppTheme = value;
        }
    }

    public AppTheme Effective => _app?.RequestedTheme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light;

    public SpineAccent? Accent
    {
        get => _accent;
        set
        {
            if (options.Theme.Persist)
            {
                if (value is null)
                    Preferences.Default.Remove(AccentPreferenceKey);
                else
                    Preferences.Default.Set(AccentPreferenceKey, value.Serialize());
            }

            if (Equals(_accent, value))
                return;

            _accent = value;

            if (_merged)
                Announce();
        }
    }

    public int Version => ThemeTracker.Version;

    public event EventHandler? Changed;

    public void Track(VisualElement view, Action onChanged) => ThemeTracker.Track(view, onChanged);

    /// <summary>
    /// Applies the stored choice and starts following the theme. Called from the application's
    /// constructor, before the platform application handler connects, so Android's night mode is
    /// set before the activity inflates its window.
    /// </summary>
    internal void Initialize(Application app)
    {
        _app = app;
        SpineTheme.AccentKeys = () => (options.Theme.AccentLightKey, options.Theme.AccentDarkKey);
        ThemeTracker.TakeOver();

        if (options.Theme.Persist
            && Preferences.Default.Get(PreferenceKey, (int)AppTheme.Unspecified) is var stored
            && stored != (int)AppTheme.Unspecified)
        {
            app.UserAppTheme = (AppTheme)stored;
        }

        if (options.Theme.Persist)
            _accent = SpineAccent.Deserialize(Preferences.Default.Get<string?>(AccentPreferenceKey, null));

        CopyTokens();

        _handler = (_, _) =>
        {
#if IOS || MACCATALYST
            ApplyWindowStyle();
#endif
            Announce();
        };
        app.RequestedThemeChanged += _handler;
    }

    /// <summary>
    /// Merges the token dictionary and resets the repaint registry for a new window. Called from
    /// <c>CreateWindow</c>, after the app's <c>InitializeComponent</c> has installed its resources.
    /// </summary>
    internal void Attach()
    {
        if (_app is not null && !_merged)
        {
            _ownAccent = ReadOwnAccent(_app.Resources);
            AddSpineResources(_app.Resources);
            _app.Resources.MergedDictionaries.Add(_tokens);
            _merged = true;
        }

        ApplyAccent();
        ApplyColors();
        ThemeTracker.Reset();
    }

#if IOS || MACCATALYST
    // MAUI gives a new UserAppTheme to the topmost view controller only. With a sheet up that is the sheet, and the
    // page under it keeps the old style for everything UIKit draws from its traits (a segmented control, a switch,
    // the keyboard), also after the sheet has closed. Every window's root gets the style here.
    private void ApplyWindowStyle()
    {
        var style = _app?.UserAppTheme switch
        {
            AppTheme.Dark => UIKit.UIUserInterfaceStyle.Dark,
            AppTheme.Light => UIKit.UIUserInterfaceStyle.Light,
            _ => UIKit.UIUserInterfaceStyle.Unspecified,
        };

        foreach (var scene in UIKit.UIApplication.SharedApplication.ConnectedScenes)
        {
            if (scene is not UIKit.UIWindowScene windowScene)
                continue;

            foreach (var window in windowScene.Windows)
            {
                if (window.RootViewController is { } root && root.OverrideUserInterfaceStyle != style)
                    root.OverrideUserInterfaceStyle = style;
            }
        }
    }
#endif

    private void Announce()
    {
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(Announce);
            return;
        }

        ThemeTracker.BeginChange();
        CopyTokens();
        ApplyAccent();
        ApplyColors();
        Changed?.Invoke(this, EventArgs.Empty);
        ThemeTracker.Notify();
    }

    private void CopyTokens()
    {
        var source = Effective == AppTheme.Dark ? options.Theme.DarkTokens : options.Theme.LightTokens;
        if (source is null)
            return;

        foreach (var (key, value) in source())
            _tokens[key] = value;
    }

    // Spine's colours and styles by name (SpineColors, SpineStyles, SpineIconButtonStyles), under the app's own: a key the app already
    // has, in its resources or in its token dictionaries, stays the app's. Called before the token dictionary
    // is merged, so what is found is the app's.
    private void AddSpineResources(ResourceDictionary resources)
    {
        var tokens = options.Theme.LightTokens?.Invoke();

        bool IsFree(string key) => !resources.TryGetValue(key, out _) && tokens?.ContainsKey(key) != true;

        _colorKeys = [.. SpineColors.Resources(Effective).Select(pair => pair.Key).Where(IsFree)];

        foreach (var key in new[] { options.Theme.AccentKey, options.Theme.OnAccentKey })
        {
            if (key is not null && IsFree(key))
                _freeAccentKeys.Add(key);
        }

        foreach (var (key, style) in SpineStyles.Resources().Concat(SpineIconButtonStyles.Resources()))
        {
            if (IsFree(key))
                _tokens[key] = style;
        }
    }

    private void ApplyColors()
    {
        foreach (var (key, color) in SpineColors.Resources(Effective))
        {
            if (Array.IndexOf(_colorKeys, key) >= 0)
                Write(key, color);
        }
    }

    private void ApplyAccent()
    {
        if ((_accent ?? _ownAccent) is not { } accent)
        {
            // No accent of the app's: the accent keys still resolve, to the system blue, for the styles on them.
            var fallback = SpineColors.Accent(Effective);
            if (options.Theme.AccentKey is { } accentKey && _freeAccentKeys.Contains(accentKey))
                Write(accentKey, fallback);
            if (options.Theme.OnAccentKey is { } onAccentKey && _freeAccentKeys.Contains(onAccentKey))
                Write(onAccentKey, SpineAccent.TextOn(fallback));
            return;
        }

        var theme = options.Theme;
        var effective = accent.For(Effective);

        Write(theme.AccentLightKey, accent.Light);
        Write(theme.AccentDarkKey, accent.Dark);
        Write(theme.AccentKey, effective);
        Write(theme.OnAccentKey, SpineAccent.TextOn(effective));
    }

    private void Write(string? key, Color color)
    {
        // Skipping an unchanged value spares every DynamicResource on the key a re-apply.
        if (key is not null && !(_tokens.TryGetValue(key, out var current) && Equals(current, color)))
            _tokens[key] = color;
    }

    private SpineAccent? ReadOwnAccent(ResourceDictionary resources)
    {
        if (SpineTheme.ReadColor(resources, options.Theme.AccentLightKey) is not { } light)
            return null;

        return new SpineAccent(light, SpineTheme.ReadColor(resources, options.Theme.AccentDarkKey) ?? light);
    }
}
