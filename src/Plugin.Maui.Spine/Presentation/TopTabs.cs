using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.Services;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// One tab of a <see cref="TopTabs"/>: its segment's title and icon, and the view shown while it is
/// picked, as <see cref="Content"/> or, built on first show, <see cref="ContentTemplate"/>.
/// </summary>
[ContentProperty(nameof(Content))]
public class TopTab : Element
{
    /// <summary>Identifies the <see cref="Title"/> bindable property.</summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(TopTab), null);

    /// <summary>Identifies the <see cref="Icon"/> bindable property.</summary>
    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(TopTab), null);

    /// <inheritdoc cref="Segment.SvgProperty"/>
    [Obsolete("Use IconProperty.")]
    public static readonly BindableProperty SvgProperty = IconProperty;

    /// <summary>Identifies the <see cref="IsEnabled"/> bindable property.</summary>
    public static readonly BindableProperty IsEnabledProperty = BindableProperty.Create(
        nameof(IsEnabled), typeof(bool), typeof(TopTab), true);

    /// <summary>Identifies the <see cref="Content"/> bindable property.</summary>
    public static readonly BindableProperty ContentProperty = BindableProperty.Create(
        nameof(Content), typeof(View), typeof(TopTab), null);

    /// <summary>Identifies the <see cref="ContentTemplate"/> bindable property.</summary>
    public static readonly BindableProperty ContentTemplateProperty = BindableProperty.Create(
        nameof(ContentTemplate), typeof(DataTemplate), typeof(TopTab), null);

    /// <inheritdoc cref="Segment.Title"/>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <inheritdoc cref="Segment.Icon"/>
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

    /// <inheritdoc cref="Segment.IsEnabled"/>
    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    /// <summary>
    /// The tab's view. It gets its handler, and so its native views, the first time the tab is
    /// shown; the view object itself is built with the page.
    /// </summary>
    public View? Content
    {
        get => (View?)GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Builds the tab's view the first time the tab is shown. Used when <see cref="Content"/> is not set.</summary>
    public DataTemplate? ContentTemplate
    {
        get => (DataTemplate?)GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    /// <summary>The view made for the tab, once it has been shown.</summary>
    internal View? Realized { get; set; }
}

/// <summary>
/// In-page tabs: a <see cref="SegmentedControl"/> over the content of the picked <see cref="TopTab"/>.
/// A tab's content is created when it is first picked and kept afterwards, so its scroll position
/// and state survive a switch.
/// </summary>
/// <remarks>
/// When the page has not set <see cref="HeaderBar.ScrollSourceProperty"/> itself, the header bar
/// follows the first <see cref="ScrollView"/> or <see cref="CollectionView"/> of the tab showing,
/// and a tab's list built after the page was set up gets the page's scroll inset.
/// </remarks>
/// <example>
/// <code>
/// &lt;TopTabs SelectedIndex="{Binding Section}"&gt;
///     &lt;TopTab Title="Class"&gt; … &lt;/TopTab&gt;
///     &lt;TopTab Title="Club"&gt; … &lt;/TopTab&gt;
///     &lt;TopTab Title="Me" Icon="person.svg"&gt;
///         &lt;TopTab.ContentTemplate&gt;
///             &lt;DataTemplate&gt; … &lt;/DataTemplate&gt;
///         &lt;/TopTab.ContentTemplate&gt;
///     &lt;/TopTab&gt;
/// &lt;/TopTabs&gt;
/// </code>
/// </example>
[ContentProperty(nameof(Tabs))]
public partial class TopTabs : ContentView
{
    /// <summary>Identifies the <see cref="SelectedIndex"/> bindable property.</summary>
    public static readonly BindableProperty SelectedIndexProperty = BindableProperty.Create(
        nameof(SelectedIndex), typeof(int), typeof(TopTabs), 0, BindingMode.TwoWay,
        coerceValue: static (_, value) => Math.Max(-1, (int)value),
        propertyChanged: static (bindable, oldValue, newValue) => ((TopTabs)bindable).OnSelectedIndexChanged((int)oldValue, (int)newValue));

    /// <summary>Identifies the <see cref="SelectionChangedCommand"/> bindable property.</summary>
    public static readonly BindableProperty SelectionChangedCommandProperty = BindableProperty.Create(
        nameof(SelectionChangedCommand), typeof(ICommand), typeof(TopTabs));

    /// <summary>Identifies the <see cref="SelectionCommandTrigger"/> bindable property.</summary>
    public static readonly BindableProperty SelectionCommandTriggerProperty = BindableProperty.Create(
        nameof(SelectionCommandTrigger), typeof(SelectionCommandTrigger), typeof(TopTabs), SelectionCommandTrigger.UserOnly);

    /// <summary>Identifies the <see cref="SelectedSegmentColor"/> bindable property.</summary>
    public static readonly BindableProperty SelectedSegmentColorProperty = BindableProperty.Create(
        nameof(SelectedSegmentColor), typeof(Color), typeof(TopTabs), null,
        propertyChanged: static (bindable, _, value) => ((TopTabs)bindable)._bar.SelectedSegmentColor = (Color?)value);

    /// <summary>Identifies the <see cref="BarMargin"/> bindable property.</summary>
    public static readonly BindableProperty BarMarginProperty = BindableProperty.Create(
        nameof(BarMargin), typeof(Thickness), typeof(TopTabs), new Thickness(HeaderBarConstants.PageMargin, 8),
        propertyChanged: static (bindable, _, value) => ((TopTabs)bindable)._bar.Margin = (Thickness)value);

    private readonly ObservableCollection<TopTab> _tabs = [];
    private readonly List<TopTab> _attached = [];
    private readonly SegmentedControl _bar;
    private readonly Grid _host = [];
    private View? _scrollSource;

    /// <summary>Tabs with no tabs yet.</summary>
    public TopTabs()
    {
        _bar = new SegmentedControl { Margin = BarMargin };
        _bar.SetBinding(SegmentedControl.SelectedIndexProperty, new Binding(nameof(SelectedIndex), BindingMode.TwoWay, source: this));

        Content = new Grid
        {
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
            Children = { _bar, _host },
        };
        Grid.SetRow(_host, 1);

        _tabs.CollectionChanged += OnTabsChanged;
    }

    /// <summary>The tabs, in order.</summary>
    public IList<TopTab> Tabs => _tabs;

    /// <summary>The index of the tab showing; -1 for none. Two-way.</summary>
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <inheritdoc cref="SegmentedControl.SelectedSegmentColor"/>
    public Color? SelectedSegmentColor
    {
        get => (Color?)GetValue(SelectedSegmentColorProperty);
        set => SetValue(SelectedSegmentColorProperty, value);
    }

    /// <summary>The space around the segment bar. Default <see cref="HeaderBarConstants.PageMargin"/> at the sides, 8 above and below.</summary>
    public Thickness BarMargin
    {
        get => (Thickness)GetValue(BarMarginProperty);
        set => SetValue(BarMarginProperty, value);
    }

    /// <summary>
    /// Run when the user picks a tab, with the new index as its parameter. A change from a binding or from code
    /// runs it only when <see cref="SelectionCommandTrigger"/> is <see cref="SelectionCommandTrigger.AnyChange"/>.
    /// </summary>
    public ICommand? SelectionChangedCommand
    {
        get => (ICommand?)GetValue(SelectionChangedCommandProperty);
        set => SetValue(SelectionChangedCommandProperty, value);
    }

    /// <inheritdoc cref="SegmentedControl.SelectionCommandTrigger"/>
    public SelectionCommandTrigger SelectionCommandTrigger
    {
        get => (SelectionCommandTrigger)GetValue(SelectionCommandTriggerProperty);
        set => SetValue(SelectionCommandTriggerProperty, value);
    }

    /// <summary>
    /// Raised when <see cref="SelectedIndex"/> changes, by the user or from code;
    /// <see cref="SegmentSelectedEventArgs.IsUserInitiated"/> tells which.
    /// </summary>
    public event EventHandler<SegmentSelectedEventArgs>? SelectionChanged;

    /// <inheritdoc/>
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        UpdateScrollSource();
    }

    private void OnSelectedIndexChanged(int oldIndex, int newIndex)
    {
        Show();

        // The bar writes the user's pick here through its binding, inside its own change.
        var byUser = _bar.IsUserSelecting;
        SelectionChanged?.Invoke(this, new SegmentSelectedEventArgs(oldIndex, newIndex, byUser));

        if ((byUser || SelectionCommandTrigger == SelectionCommandTrigger.AnyChange)
            && SelectionChangedCommand is { } command && command.CanExecute(newIndex))
            command.Execute(newIndex);
    }

    private void OnTabsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var tab in _attached.Except(_tabs).ToList())
        {
            if (tab.Realized is { } view)
                _host.Remove(view);

            tab.Realized = null;
            RemoveLogicalChild(tab);
            _attached.Remove(tab);
        }

        foreach (var tab in _tabs.Except(_attached).ToList())
        {
            AddLogicalChild(tab);
            _attached.Add(tab);
        }

        _bar.Segments.Clear();
        foreach (var tab in _tabs)
        {
            var segment = new Segment();
            segment.SetBinding(Segment.TitleProperty, new Binding(nameof(TopTab.Title), source: tab));
            segment.SetBinding(Segment.IconProperty, new Binding(nameof(TopTab.Icon), source: tab));
            segment.SetBinding(Segment.IsEnabledProperty, new Binding(nameof(TopTab.IsEnabled), source: tab));
            _bar.Segments.Add(segment);
        }

        Show();
    }

    /// <summary>Builds the picked tab's view if it has none yet, and shows it alone.</summary>
    private void Show()
    {
        var index = SelectedIndex;
        var picked = index >= 0 && index < _tabs.Count ? _tabs[index] : null;

        if (picked is { Realized: null } && (picked.Content ?? picked.ContentTemplate?.CreateContent() as View) is { } view)
        {
            picked.Realized = view;
            _host.Add(view);
            ApplyScrollInset(view);
        }

        foreach (var tab in _tabs)
        {
            if (tab.Realized is { } realized)
                realized.IsVisible = ReferenceEquals(tab, picked);
        }

        UpdateScrollSource();
    }

    /// <summary>
    /// Points the page's header bar at the tab showing, unless the page chose its scroll source
    /// itself.
    /// </summary>
    private void UpdateScrollSource()
    {
        if (Page() is not { } page)
            return;

        var current = HeaderBar.GetScrollSource(page);
        if (current is not null && !ReferenceEquals(current, _scrollSource))
            return;

        var index = SelectedIndex;
        var source = index >= 0 && index < _tabs.Count && _tabs[index].Realized is { } view
            ? FirstScrollable(view)
            : null;

        if (ReferenceEquals(source, current))
            return;

        _scrollSource = source;
        HeaderBar.SetScrollSource(page, source);
    }

    /// <summary>
    /// Spine gives the page's first list the page's scroll inset when the page is set up; a tab
    /// built later takes the same.
    /// </summary>
    private void ApplyScrollInset(View view)
    {
        if (Page() is { BindingContext: ViewModelBase { ScrollInset: var inset } } && inset != Core.SafeAreaEdges.None
            && FirstScrollable(view) is { } scrollable
            && !scrollable.IsSet(SafeArea.ScrollInsetProperty))
        {
            SafeArea.SetScrollInset(scrollable, inset);
        }
    }

    private static View? FirstScrollable(View view) =>
        view is ScrollView or CollectionView ? view : NavigableMeta.FindFirstScrollable(view);

    private Element? Page()
    {
        for (var element = Parent; element is not null; element = element.Parent)
        {
            if (element is INavigable)
                return element;
        }

        return null;
    }
}
