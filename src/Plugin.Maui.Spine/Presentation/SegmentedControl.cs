using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>One choice in a <see cref="SegmentedControl"/>: a title, an SVG icon, or both.</summary>
public class Segment : Element
{
    /// <summary>Identifies the <see cref="Title"/> bindable property.</summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(Segment), null);

    /// <summary>Identifies the <see cref="Icon"/> bindable property.</summary>
    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(Segment), null);

    /// <summary>The former name of <see cref="IconProperty"/>: the same property, so <c>Svg="…"</c> in XAML sets the icon.</summary>
    [Obsolete("Use IconProperty.")]
    public static readonly BindableProperty SvgProperty = IconProperty;

    /// <summary>Identifies the <see cref="IsEnabled"/> bindable property.</summary>
    public static readonly BindableProperty IsEnabledProperty = BindableProperty.Create(
        nameof(IsEnabled), typeof(bool), typeof(Segment), true);

    /// <summary>The segment's text. Also what a screen reader says for an icon-only segment.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>The icon: an SVG resource name, e.g. <c>"person.svg"</c>, tinted like the title.</summary>
    public string? Icon
    {
        get => (string?)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>The former name of <see cref="Icon"/>. A change is announced as <see cref="Icon"/>.</summary>
    [Obsolete("Use Icon.")]
    public string? Svg
    {
        get => Icon;
        set => Icon = value;
    }

    /// <summary>Whether the segment can be picked.</summary>
    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }
}

/// <summary>Raised by a <see cref="SegmentedControl"/> when another segment is picked.</summary>
/// <param name="oldIndex">The segment picked before, or -1.</param>
/// <param name="newIndex">The segment picked now, or -1.</param>
/// <param name="isUserInitiated">Whether the user picked the segment in the control.</param>
public sealed class SegmentSelectedEventArgs(int oldIndex, int newIndex, bool isUserInitiated) : EventArgs
{
    /// <summary>A change that did not come from the user.</summary>
    /// <param name="oldIndex">The segment picked before, or -1.</param>
    /// <param name="newIndex">The segment picked now, or -1.</param>
    public SegmentSelectedEventArgs(int oldIndex, int newIndex) : this(oldIndex, newIndex, false) { }

    /// <summary>The segment picked before, or -1.</summary>
    public int OldIndex { get; } = oldIndex;

    /// <summary>The segment picked now, or -1.</summary>
    public int NewIndex { get; } = newIndex;

    /// <summary>
    /// <see langword="true"/> when the user picked the segment in the control (a tap, the keyboard, an assistive
    /// technology); <see langword="false"/> when a binding or code set the index.
    /// </summary>
    public bool IsUserInitiated { get; } = isUserInitiated;
}

/// <summary>
/// A row of mutually exclusive choices, drawn by the platform: <c>UISegmentedControl</c> on iOS
/// and Mac Catalyst (glass on iOS 26), Material segmented buttons on Android and a
/// <c>SelectorBar</c> on Windows.
/// </summary>
/// <remarks>
/// The segments are logical children, so a <see cref="Segment"/> binds against the control's
/// binding context. Changing a segment, or the list, updates the native control in place.
/// <para>
/// <see cref="SelectedSegmentColor"/> unset, the selected segment is the platform's own on Apple
/// (UIKit's neutral thumb) and the app's accent (<see cref="IThemeService.Accent"/>) on Android;
/// Windows draws its selection pill in the system accent.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;SegmentedControl SelectedIndex="{Binding Range}"&gt;
///     &lt;Segment Title="Day" /&gt;
///     &lt;Segment Title="Week" /&gt;
///     &lt;Segment Title="Month" Icon="calendar.svg" /&gt;
/// &lt;/SegmentedControl&gt;
/// </code>
/// </example>
[ContentProperty(nameof(Segments))]
public partial class SegmentedControl : View
{
    /// <summary>Identifies the <see cref="SelectedIndex"/> bindable property.</summary>
    public static readonly BindableProperty SelectedIndexProperty = BindableProperty.Create(
        nameof(SelectedIndex), typeof(int), typeof(SegmentedControl), 0, BindingMode.TwoWay,
        coerceValue: static (_, value) => Math.Max(-1, (int)value),
        propertyChanged: static (bindable, oldValue, newValue) => ((SegmentedControl)bindable).OnSelectedIndexChanged((int)oldValue, (int)newValue));

    /// <summary>Identifies the <see cref="SelectionChangedCommand"/> bindable property.</summary>
    public static readonly BindableProperty SelectionChangedCommandProperty = BindableProperty.Create(
        nameof(SelectionChangedCommand), typeof(ICommand), typeof(SegmentedControl));

    /// <summary>Identifies the <see cref="SelectionCommandTrigger"/> bindable property.</summary>
    public static readonly BindableProperty SelectionCommandTriggerProperty = BindableProperty.Create(
        nameof(SelectionCommandTrigger), typeof(SelectionCommandTrigger), typeof(SegmentedControl), SelectionCommandTrigger.UserOnly);

    /// <summary>Identifies the <see cref="SelectedSegmentColor"/> bindable property.</summary>
    public static readonly BindableProperty SelectedSegmentColorProperty = BindableProperty.Create(
        nameof(SelectedSegmentColor), typeof(Color), typeof(SegmentedControl), null);

    private readonly ObservableCollection<Segment> _segments = [];
    private readonly List<Segment> _attached = [];

    /// <summary>A control with no segments yet.</summary>
    public SegmentedControl()
    {
        _segments.CollectionChanged += OnSegmentsChanged;
        SpineTheme.Track(this, () => Handler?.UpdateValue(nameof(SelectedSegmentColor)));
    }

    /// <summary>The choices, in order.</summary>
    public IList<Segment> Segments => _segments;

    /// <summary>The index of the picked segment; -1 for none. Two-way.</summary>
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>
    /// The fill of the picked segment, its text black or white to read on it. Unset, the platform's
    /// own on Apple and the app's accent on Android.
    /// </summary>
    public Color? SelectedSegmentColor
    {
        get => (Color?)GetValue(SelectedSegmentColorProperty);
        set => SetValue(SelectedSegmentColorProperty, value);
    }

    /// <summary>
    /// Run when the user picks a segment, with the new index as its parameter. A change from a binding or from
    /// code runs it only when <see cref="SelectionCommandTrigger"/> is
    /// <see cref="SelectionCommandTrigger.AnyChange"/>.
    /// </summary>
    public ICommand? SelectionChangedCommand
    {
        get => (ICommand?)GetValue(SelectionChangedCommandProperty);
        set => SetValue(SelectionChangedCommandProperty, value);
    }

    /// <summary>
    /// When <see cref="SelectionChangedCommand"/> runs: for the user's own picks
    /// (<see cref="SelectionCommandTrigger.UserOnly"/>, the default) or for every change of
    /// <see cref="SelectedIndex"/>. <see cref="SelectionChanged"/> is raised for every change either way.
    /// </summary>
    public SelectionCommandTrigger SelectionCommandTrigger
    {
        get => (SelectionCommandTrigger)GetValue(SelectionCommandTriggerProperty);
        set => SetValue(SelectionCommandTriggerProperty, value);
    }

    /// <summary>True while the user's pick is being written to <see cref="SelectedIndex"/>.</summary>
    internal bool IsUserSelecting { get; private set; }

    /// <summary>
    /// Raised when <see cref="SelectedIndex"/> changes, by the user or from code;
    /// <see cref="SegmentSelectedEventArgs.IsUserInitiated"/> tells which.
    /// </summary>
    public event EventHandler<SegmentSelectedEventArgs>? SelectionChanged;

    internal static AppTheme CurrentTheme => Application.Current?.RequestedTheme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light;

    private void OnSelectedIndexChanged(int oldIndex, int newIndex)
    {
        var byUser = IsUserSelecting;
        SelectionChanged?.Invoke(this, new SegmentSelectedEventArgs(oldIndex, newIndex, byUser));

        if ((byUser || SelectionCommandTrigger == SelectionCommandTrigger.AnyChange)
            && SelectionChangedCommand is { } command && command.CanExecute(newIndex))
            command.Execute(newIndex);
    }

    /// <summary>Called by the platform view when the user picks a segment.</summary>
    internal void OnUserSelected(int index)
    {
        if (index == SelectedIndex)
            return;

        IsUserSelecting = true;
        try
        {
            SelectedIndex = index;
        }
        finally
        {
            IsUserSelecting = false;
        }

        Haptics.Play(Haptics.Options.Haptics.TabSwitch);
    }

    private void OnSegmentsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var segment in _attached.Except(_segments).ToList())
        {
            segment.PropertyChanged -= OnSegmentPropertyChanged;
            RemoveLogicalChild(segment);
            _attached.Remove(segment);
        }

        foreach (var segment in _segments.Except(_attached).ToList())
        {
            AddLogicalChild(segment);
            segment.PropertyChanged += OnSegmentPropertyChanged;
            _attached.Add(segment);
        }

        Handler?.UpdateValue(nameof(Segments));
    }

    private void OnSegmentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Segment.Title) or nameof(Segment.Icon) or nameof(Segment.IsEnabled))
            Handler?.UpdateValue(nameof(Segments));
    }
}
