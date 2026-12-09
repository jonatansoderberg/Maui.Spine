using Android.Content;
using Android.Content.Res;
using Android.Widget;
using AndroidX.AppCompat.Widget;
using AndroidX.Core.Widget;
using AView = Android.Views.View;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// Gives plain controls the theme's own colours again after a theme change on Android.
/// </summary>
/// <remarks>
/// MAUI's activity handles <c>uiMode</c> itself, so a change recreates nothing and a native view keeps what it
/// read from the theme when it was created: a label's text colour, a text field's underline, a switch's track.
/// MAUI reads the text colour of an entry again and nothing else, and Spine repaints the window, so plain text
/// ended up dark on dark. Recreating the activity is the platform's own answer, but it starts the app's navigation
/// over. So every view whose colour the app has not set gets what a new view of its kind reads from the theme now.
/// </remarks>
internal sealed class PlainControlTheme
{
    private readonly Dictionary<Type, TextView?> _text = [];
    private readonly Dictionary<Context, Context> _contexts = [];
    private readonly HashSet<IVisualTreeElement> _seen = [];

    private PlainControlTheme()
    {
    }

    public static void Refresh(params IVisualTreeElement?[] roots)
    {
        var pass = new PlainControlTheme();
        foreach (var root in roots)
        {
            if (root is not null)
                pass.Visit(root);
        }
    }

    private void Visit(IVisualTreeElement element)
    {
        if (!_seen.Add(element))
            return;

        if (element is IView { Handler: { PlatformView: AView platformView } handler } view)
        {
            try
            {
                Apply(view, handler, platformView);
            }
            catch (Java.Lang.Exception)
            {
                // A view that cannot be made again keeps what it has.
            }
        }

        foreach (var child in element.GetVisualChildren())
            Visit(child);
    }

    private void Apply(IView view, IViewHandler handler, AView platformView)
    {
        if (platformView.Context is not { } context)
            return;

        if (platformView is TextView text && view is ITextStyle { TextColor: null })
        {
            var kind = Kind(text);
            if (!_text.TryGetValue(kind, out var fresh))
                _text[kind] = fresh = New(text, context);

            if (fresh?.TextColors is { } colors)
                text.SetTextColor(colors);
            if (view is not IPlaceholder { PlaceholderColor: not null } && fresh?.HintTextColors is { } hints)
                text.SetHintTextColor(hints);
        }

        // The underline is the field's background, tinted from the theme when the field was made. One drawable
        // belongs to one view, so each field gets its own. A field whose underline was taken away has none to renew.
        if (platformView is EditText { Background: not null } field && view.Background is null && New(field, context)?.Background is { } underline)
        {
            var (left, top, right, bottom) = (field.PaddingLeft, field.PaddingTop, field.PaddingRight, field.PaddingBottom);
            field.Background = underline;
            field.SetPadding(left, top, right, bottom);
        }

        // MAUI puts a radio button on a fill in the window's colour, read once: mapping the background drops the
        // fill and mapping the stroke makes it again.
        if (view is IRadioButton { Background: null })
        {
            handler.UpdateValue(nameof(IRadioButton.Background));
            handler.UpdateValue(nameof(IRadioButton.StrokeColor));
        }

        // Drawables tinted from the theme when the view was made. MAUI puts the app's colours on as filters and
        // tints, so those are mapped again afterwards.
        switch (platformView)
        {
            case Android.Widget.RadioButton radio when New(radio, context) is CompoundButton fresh:
                radio.SetButtonDrawable(CompoundButtonCompat.GetButtonDrawable(fresh));
                break;

            // Material 3's switch is tinted by lists, and MAUI keeps the first list as "no colour": so the lists
            // are replaced only where the app has set no colour, and nothing is mapped again.
            case Google.Android.Material.MaterialSwitch.MaterialSwitch material when view is ISwitch plain:
                var freshMaterial = new Google.Android.Material.MaterialSwitch.MaterialSwitch(Apart(context));
                if (plain.TrackColor is null)
                {
                    material.TrackTintList = freshMaterial.TrackTintList;
                    material.TrackDecorationTintList = freshMaterial.TrackDecorationTintList;
                }

                if (plain.ThumbColor is null)
                    material.ThumbTintList = freshMaterial.ThumbTintList;
                break;

            case SwitchCompat toggle when view is ISwitch && toggle.GetType() == typeof(SwitchCompat):
                var freshToggle = new SwitchCompat(Apart(context));
                toggle.ThumbDrawable = freshToggle.ThumbDrawable;
                toggle.TrackDrawable = freshToggle.TrackDrawable;
                toggle.RefreshDrawableState();
                toggle.JumpDrawablesToCurrentState();
                handler.UpdateValue(nameof(ISwitch.TrackColor));
                handler.UpdateValue(nameof(ISwitch.ThumbColor));
                break;

            case SeekBar seek when view is ISlider:
                seek.ProgressDrawable = new SeekBar(Apart(context)).ProgressDrawable;
                handler.UpdateValue(nameof(ISlider.MinimumTrackColor));
                handler.UpdateValue(nameof(ISlider.MaximumTrackColor));
                break;

            case Android.Widget.ProgressBar bar when view is IProgress:
                bar.ProgressDrawable = new Android.Widget.ProgressBar(Apart(context), null, Android.Resource.Attribute.ProgressBarStyleHorizontal).ProgressDrawable;
                handler.UpdateValue(nameof(IProgress.ProgressColor));
                break;

            case AndroidX.AppCompat.Widget.SearchView search when Plate(search) is { Background: not null } plate
                && Plate(new AndroidX.AppCompat.Widget.SearchView(Apart(context)))?.Background is { } line:
                plate.Background = line;
                break;
        }
    }

    private static AView? Plate(AndroidX.AppCompat.Widget.SearchView search) =>
        search.Resources?.GetIdentifier("search_plate", "id", search.Context?.PackageName) is int id and not 0 ? search.FindViewById(id) : null;

    private static Type Kind(TextView view) => view switch
    {
        EditText => typeof(EditText),
        Android.Widget.RadioButton => typeof(Android.Widget.RadioButton),
        Android.Widget.CheckBox => typeof(Android.Widget.CheckBox),
        Android.Widget.Button => typeof(Android.Widget.Button),
        _ => typeof(TextView),
    };

    // A plain view of the same kind. A button is left out: its text sits on the accent in both themes.
    private TextView? New(TextView like, Context context) => like switch
    {
        EditText => new AppCompatEditText(Apart(context)),
        Android.Widget.RadioButton => new AppCompatRadioButton(Apart(context)),
        Android.Widget.CheckBox => new AppCompatCheckBox(Apart(context)),
        Android.Widget.Button => null,
        _ => new AppCompatTextView(Apart(context)),
    };

    /// <summary>
    /// A context with <paramref name="context"/>'s own theme and resources of its own, fixed at the configuration
    /// as it now stands.
    /// </summary>
    /// <remarks>
    /// AndroidX keeps the tints and colour lists it has read per context and per resources object, and neither
    /// store is emptied when the activity's own resources change mode in place: a view made in the activity itself
    /// can come out in the old theme's tints. Resources that never change mode cannot go stale. The theme is the
    /// activity's own object: a copy into other resources loses attributes.
    /// </remarks>
    private Context Apart(Context context)
    {
        if (_contexts.TryGetValue(context, out var apart))
            return apart;

        try
        {
            if (context.Resources?.Configuration is { } now && context.Theme is { } theme
                && context.CreateConfigurationContext(new Configuration(now)) is { } made)
            {
                return _contexts[context] = new Android.Views.ContextThemeWrapper(made, theme);
            }
        }
        catch (Java.Lang.Exception)
        {
            // No resources of its own: the wrapper below at least has tints of its own.
        }

        // Not a ContextThemeWrapper with a style: that puts the device's default theme on top.
        return _contexts[context] = new ContextWrapper(context);
    }
}
