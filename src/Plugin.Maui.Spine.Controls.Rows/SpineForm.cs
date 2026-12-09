using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Presentation;

namespace Plugin.Maui.Spine.Controls;

/// <summary>
/// A page of grouped sections: a settings page, a detail page, a form. It scrolls, sits on the
/// grouped background, keeps its content inside the page margin and no wider than is comfortable to
/// read, and spaces the sections evenly.
/// </summary>
/// <remarks>
/// <para>
/// The form is the page's scroll view, so it is what the header bar follows and what scrolls under
/// the bottom bar; it reaches the page's sides and puts the page margin
/// (<see cref="HeaderBarConstants.PagePadding"/>) inside.
/// </para>
/// <para>
/// The background is <see cref="SpineSection.PageBackgroundLight"/> / <see cref="SpineSection.PageBackgroundDark"/>:
/// the grouped background on iOS and Mac Catalyst, nothing elsewhere. A Mac window with a
/// translucent backdrop keeps its backdrop. Set <see cref="VisualElement.BackgroundColor"/> for a
/// colour of your own.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;SpinePage x:Class="MyApp.Pages.SettingsPage" x:TypeArguments="SettingsPageViewModel"&gt;
///     &lt;SpineForm&gt;
///         &lt;SpineSection Header="Display"&gt;
///             &lt;SpineRow Icon="theme.svg" Title="Appearance" Menu="{Binding ThemeMenu}" /&gt;
///         &lt;/SpineSection&gt;
///         &lt;SpineSection Header="About"&gt;
///             &lt;SpineRow Icon="info.svg" Title="Version" Value="{Binding Version}" /&gt;
///         &lt;/SpineSection&gt;
///     &lt;/SpineForm&gt;
/// &lt;/SpinePage&gt;
/// </code>
/// </example>
[ContentProperty(nameof(Sections))]
public class SpineForm : ScrollView
{
    /// <summary>The space between sections unless <see cref="Spacing"/> says otherwise.</summary>
    public const double DefaultSpacing = 28;

    /// <summary>The widest the content gets unless <see cref="MaximumContentWidth"/> says otherwise.</summary>
    public const double DefaultMaximumContentWidth = 640;

    /// <summary>The space above the first section, under the header bar.</summary>
    public const double TopSpace = 12;

    /// <summary>
    /// The space under the last section: <see cref="HeaderBarConstants.PageBottomSpace"/>, which the form keeps as
    /// its <see cref="Extensions.SafeArea.BottomSpaceProperty"/> wherever it is, also on a page with a footer.
    /// </summary>
    public const double BottomSpace = HeaderBarConstants.PageBottomSpace;

    public static readonly BindableProperty SpacingProperty = BindableProperty.Create(
        nameof(Spacing), typeof(double), typeof(SpineForm), DefaultSpacing,
        propertyChanged: static (b, _, value) => ((SpineForm)b)._stack.Spacing = (double)value);

    public static readonly BindableProperty MaximumContentWidthProperty = BindableProperty.Create(
        nameof(MaximumContentWidth), typeof(double), typeof(SpineForm), DefaultMaximumContentWidth,
        propertyChanged: static (b, _, value) => ((SpineForm)b)._stack.MaximumWidthRequest = (double)value);

    readonly VerticalStackLayout _stack = new()
    {
        Padding = HeaderBarConstants.PagePadding,
        Margin = new Thickness(0, TopSpace, 0, 0),
        Spacing = DefaultSpacing,
        MaximumWidthRequest = DefaultMaximumContentWidth,
    };

    public SpineForm()
    {
        Content = _stack;
        Extensions.SafeArea.SetBottomSpace(this, BottomSpace);

        if (!HasWindowBackdrop())
            this.SetAppThemeColor(BackgroundColorProperty, SpineSection.PageBackgroundLight, SpineSection.PageBackgroundDark);
    }

    /// <summary>The sections from the top, and anything else the page shows between them.</summary>
    public IList<IView> Sections => _stack.Children;

    /// <summary>The space between sections. 28 by default, the distance between two groups in Settings.</summary>
    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>
    /// The widest the content gets, centred in a wider page, so rows do not stretch across a Mac
    /// window or an iPad in landscape. 640 by default; <see cref="double.PositiveInfinity"/> for no limit.
    /// </summary>
    public double MaximumContentWidth
    {
        get => (double)GetValue(MaximumContentWidthProperty);
        set => SetValue(MaximumContentWidthProperty, value);
    }

    static bool HasWindowBackdrop()
    {
        if (DeviceInfo.Platform != DevicePlatform.MacCatalyst)
            return false;

        var options = IPlatformApplication.Current?.Services.GetService<SpineOptions>();
        return (options?.MacOS.Backdrop ?? options?.Desktop.Backdrop ?? WindowBackdrop.None) is not WindowBackdrop.None;
    }
}
