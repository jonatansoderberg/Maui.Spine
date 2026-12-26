using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using System.Windows.Input;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;

namespace Plugin.Maui.Spine.Controls;

/// <summary>
/// A group of <see cref="SpineRow"/>s with an optional header and footer, drawn the way the
/// platform's own settings are: an inset group with separators on iOS, plain rows under
/// an accent-coloured header on Android, a card for each row on Windows.
/// </summary>
/// <remarks>
/// <para>
/// The section puts a separator between visible rows, never after the last, starting where the
/// row's text starts (after its icon) and ending 16 points before the edge, as iOS's Settings and
/// inset grouped lists do. Rows can be any view; a separator before a view that is not a
/// <see cref="SpineRow"/> starts at the row padding.
/// </para>
/// <para>
/// Rows and separators are laid out on whole physical pixels from the top of the group, so every
/// separator covers the same pixel rows (<see cref="SpineSectionStyleOptions.SeparatorThickness"/>)
/// whatever the heights of the rows between them.
/// </para>
/// <para>
/// A section can also make its rows from a list: <see cref="ItemsSource"/> with an <see cref="ItemTemplate"/>, kept in
/// step with an <see cref="INotifyCollectionChanged"/> list, and <see cref="ItemCommand"/> run with the item a row was
/// made for. <c>BindableLayout</c> does not work on a section, which is not a layout.
/// </para>
/// <para>
/// On iOS the groups belong on the grouped background: give the page
/// <c>BackgroundColor="{AppThemeBinding Light={x:Static SpineSection.PageBackgroundLight}, Dark={x:Static SpineSection.PageBackgroundDark}}"</c>.
/// The section cannot colour the page itself.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;SpineSection Header="Connections" Footer="Wi-Fi turns on again tomorrow."&gt;
///     &lt;SpineRow Icon="wireless.svg" Title="Wi-Fi" Value="Home" Command="{Binding WiFiCommand}" /&gt;
///     &lt;SpineRow Icon="bluetooth.svg" Title="Bluetooth" Value="On" Command="{Binding BluetoothCommand}" /&gt;
/// &lt;/SpineSection&gt;
/// </code>
/// </example>
[ContentProperty(nameof(Rows))]
public class SpineSection : ContentView
{
    /// <summary>
    /// The page behind grouped sections in light mode: <c>systemGroupedBackground</c> on iOS and Mac
    /// Catalyst; transparent elsewhere, so the page keeps the background behind it.
    /// </summary>
    public static Color PageBackgroundLight { get; } = SpineColors.GroupedBackground(AppTheme.Light);

    /// <summary>The page behind grouped sections in dark mode; see <see cref="PageBackgroundLight"/>.</summary>
    public static Color PageBackgroundDark { get; } = SpineColors.GroupedBackground(AppTheme.Dark);

    /// <summary>
    /// Space before a section's header and footer text, from the section's edge:
    /// <see cref="SpineSectionStyleOptions.TextInset"/> of the app-wide <c>DefaultSpineSectionStyleOptions</c>
    /// resource when the app has one, the platform's otherwise (16; 12 on the Mac; 1 on Windows).
    /// </summary>
    public static double DefaultTextInset => SpineSectionStyleOptions.Resolve(null).TextInset;

    /// <summary>
    /// Lines a view that sits between sections up with their header and footer text: its left and right margin
    /// become <see cref="DefaultTextInset"/>. For the loose text of a form (an intro, an "empty" line, a note under
    /// a section) in place of a hand-written <c>Margin="16,0"</c>. The view keeps its own top and bottom margin,
    /// and nothing else of it is touched: the colour, the size and the font stay the view's.
    /// </summary>
    public static readonly BindableProperty TextInsetProperty = BindableProperty.CreateAttached(
        "TextInset", typeof(bool), typeof(SpineSection), false,
        propertyChanged: static (bindable, _, _) => OnTextInsetChanged(bindable));

    /// <summary>Gets whether <paramref name="view"/> takes the sections' text inset as its left and right margin.</summary>
    public static bool GetTextInset(BindableObject view) => (bool)view.GetValue(TextInsetProperty);

    /// <summary>Sets whether <paramref name="view"/> takes the sections' text inset as its left and right margin.</summary>
    public static void SetTextInset(BindableObject view, bool value) => view.SetValue(TextInsetProperty, value);

    static readonly BindableProperty TextInsetTrackedProperty = BindableProperty.CreateAttached(
        "TextInsetTracked", typeof(bool), typeof(SpineSection), false);

    static void OnTextInsetChanged(BindableObject bindable)
    {
        if (bindable is not View view)
            return;

        if (GetTextInset(view) && !(bool)view.GetValue(TextInsetTrackedProperty))
        {
            view.SetValue(TextInsetTrackedProperty, true);

            // A Margin set after the attached property, by a later attribute or a style, would take the sides back.
            view.PropertyChanged += static (sender, e) =>
            {
                if (e.PropertyName == nameof(Margin) && sender is View changed && GetTextInset(changed))
                    ApplyTextInset(changed);
            };
            SpineTheme.Track(view, () => ApplyTextInset(view));
        }

        ApplyTextInset(view);
    }

    static void ApplyTextInset(View view)
    {
        var inset = GetTextInset(view) ? DefaultTextInset : 0;
        var margin = view.Margin;

        if (margin.Left != inset || margin.Right != inset)
            view.Margin = new Thickness(inset, margin.Top, inset, margin.Bottom);
    }

    public static readonly BindableProperty HeaderProperty = BindableProperty.Create(
        nameof(Header), typeof(string), typeof(SpineSection), null,
        propertyChanged: static (b, _, _) => ((SpineSection)b).ApplyText());

    public static readonly BindableProperty FooterProperty = BindableProperty.Create(
        nameof(Footer), typeof(string), typeof(SpineSection), null,
        propertyChanged: static (b, _, _) => ((SpineSection)b).ApplyText());

    public static readonly BindableProperty StyleOptionsProperty = BindableProperty.Create(
        nameof(StyleOptions), typeof(SpineSectionStyleOptions), typeof(SpineSection), null,
        propertyChanged: static (b, _, _) => ((SpineSection)b).Repaint());

    public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
        nameof(ItemsSource), typeof(IEnumerable), typeof(SpineSection), null,
        propertyChanged: static (b, o, n) => ((SpineSection)b).OnItemsSourceChanged(o as IEnumerable, n as IEnumerable));

    public static readonly BindableProperty ItemTemplateProperty = BindableProperty.Create(
        nameof(ItemTemplate), typeof(DataTemplate), typeof(SpineSection), null,
        propertyChanged: static (b, _, _) => ((SpineSection)b).FillFromItems());

    public static readonly BindableProperty ItemCommandProperty = BindableProperty.Create(
        nameof(ItemCommand), typeof(ICommand), typeof(SpineSection), null,
        propertyChanged: static (b, _, _) => ((SpineSection)b).FillFromItems());

    /// <summary>Text above the group.</summary>
    public string? Header
    {
        get => (string?)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>Text under the group: an explanation of its settings.</summary>
    public string? Footer
    {
        get => (string?)GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public SpineSectionStyleOptions? StyleOptions
    {
        get => (SpineSectionStyleOptions?)GetValue(StyleOptionsProperty);
        set => SetValue(StyleOptionsProperty, value);
    }

    /// <summary>
    /// A list to make the rows from, one row per item with <see cref="ItemTemplate"/> (a <see cref="DataTemplateSelector"/>
    /// picks per item). While it is set the rows are the items': rows placed in <see cref="Rows"/> are replaced. A list
    /// that raises <see cref="INotifyCollectionChanged.CollectionChanged"/> adds, removes and moves rows as it changes;
    /// the section listens weakly, so a list that lives longer than the page does not keep the page.
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>The row made for each item of <see cref="ItemsSource"/>, with the item as its binding context.</summary>
    public DataTemplate? ItemTemplate
    {
        get => (DataTemplate?)GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>
    /// Run with the item when its row is tapped: the <see cref="SpineRow.Command"/> of a <see cref="SpineRow"/> whose
    /// template gives it none, <see cref="Tap"/>'s command on any other view. Saves the template a binding to the page.
    /// </summary>
    public ICommand? ItemCommand
    {
        get => (ICommand?)GetValue(ItemCommandProperty);
        set => SetValue(ItemCommandProperty, value);
    }

    /// <summary>The rows, in order. Separators are added between them.</summary>
    public IList<View> Rows => _rows;

    readonly ObservableCollection<View> _rows = [];
    readonly Label _header = new() { Margin = new Thickness(0, 0, 0, 6) };
    readonly Label _footer = new() { Margin = new Thickness(0, 6, 0, 0) };
    readonly PixelStack _stack = new();
    readonly List<BoxView> _separators = [];
    // With SeparateRows (Windows): each row in a card of its own instead of separators.
    readonly List<Border> _cards = [];
    bool _separated;
    bool _filling;
    readonly Border _group;
    CollectionListener? _listener;

    public SpineSection()
    {
        _group = new Border { StrokeThickness = 0, Padding = 0, Content = _stack };
        _group.SizeChanged += (_, _) => ApplyShape();
        Content = new VerticalStackLayout { Children = { _header, _group, _footer } };

        _rows.CollectionChanged += OnRowsChanged;

        ApplyText();
        Repaint();
        SpineTheme.Track(this, Repaint);
    }

    void OnItemsSourceChanged(IEnumerable? oldItems, IEnumerable? newItems)
    {
        if (oldItems is INotifyCollectionChanged oldObservable && _listener is not null)
            oldObservable.CollectionChanged -= _listener.OnChanged;
        _listener = null;

        if (newItems is INotifyCollectionChanged observable)
        {
            _listener = new CollectionListener(this);
            observable.CollectionChanged += _listener.OnChanged;
        }

        FillFromItems();
    }

    void FillFromItems()
    {
        if (ItemsSource is not { } items)
            return;

        // One rebuild for the whole list, not one per row: each rebuild re-adds every row, and seventy rows
        // added one by one held the UI thread for seconds.
        _filling = true;
        try
        {
            _rows.Clear();
            foreach (var item in items)
                _rows.Add(RowFor(item));
        }
        finally
        {
            _filling = false;
        }

        Rebuild();
    }

    void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        // A change from another thread, or one whose indices do not match the rows, is shown by making them again.
        if (Dispatcher.IsDispatchRequired)
        {
            Dispatcher.Dispatch(FillFromItems);
            return;
        }

        var oldCount = e.OldItems?.Count ?? 0;
        var inRange = e.OldStartingIndex >= 0 && e.OldStartingIndex + oldCount <= _rows.Count;
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add when e.NewStartingIndex >= 0 && e.NewStartingIndex <= _rows.Count:
                for (var i = 0; i < e.NewItems!.Count; i++)
                    _rows.Insert(e.NewStartingIndex + i, RowFor(e.NewItems[i]));
                break;
            case NotifyCollectionChangedAction.Remove when inRange:
                for (var i = 0; i < oldCount; i++)
                    _rows.RemoveAt(e.OldStartingIndex);
                break;
            case NotifyCollectionChangedAction.Replace when inRange && e.NewItems?.Count == oldCount:
                for (var i = 0; i < oldCount; i++)
                    _rows[e.OldStartingIndex + i] = RowFor(e.NewItems[i]);
                break;
            case NotifyCollectionChangedAction.Move when inRange && oldCount == 1 && e.NewStartingIndex >= 0 && e.NewStartingIndex < _rows.Count:
                _rows.Move(e.OldStartingIndex, e.NewStartingIndex);
                break;
            default:
                FillFromItems();
                break;
        }
    }

    View RowFor(object? item)
    {
        var template = ItemTemplate is DataTemplateSelector selector ? selector.SelectTemplate(item, this) : ItemTemplate;
        var row = template?.CreateContent() switch
        {
            View view => view,
            ViewCell cell => cell.View,
            _ => new Label { Text = item?.ToString() },
        };
        row.BindingContext = item;

        if (ItemCommand is { } command)
        {
            if (row is SpineRow spineRow)
            {
                if (!spineRow.IsSet(SpineRow.CommandProperty))
                {
                    spineRow.Command = command;
                    spineRow.CommandParameter = item;
                }
            }
            else if (!row.IsSet(Tap.CommandProperty))
            {
                Tap.SetCommand(row, command);
                Tap.SetCommandParameter(row, item);
            }
        }

        return row;
    }

    // Holds the section weakly: the list may live longer than the page.
    sealed class CollectionListener(SpineSection section)
    {
        readonly WeakReference<SpineSection> _section = new(section);

        public void OnChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_section.TryGetTarget(out var section))
                section.OnItemsChanged(e);
            else if (sender is INotifyCollectionChanged observable)
                observable.CollectionChanged -= OnChanged;
        }
    }

    void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var row in e.OldItems?.OfType<View>() ?? [])
        {
            row.PropertyChanged -= OnRowPropertyChanged;
            if (row is ColorSwatches swatches)
                swatches.SectionInset = null;
        }

        foreach (var row in e.NewItems?.OfType<View>() ?? [])
            row.PropertyChanged += OnRowPropertyChanged;

        if (_filling)
            return;

        // Rows added in code one at a time are the common case: each is placed where it goes. A rebuild per
        // added row re-added every row before it, n² views moved for a section of n rows.
        if (e.Action == NotifyCollectionChangedAction.Add && e.NewItems is { } added && e.NewStartingIndex >= 0
            && (_separated ? _cards.Count : _separators.Count) == _rows.Count - added.Count)
        {
            Insert(e.NewStartingIndex, added.OfType<View>().ToList());
            return;
        }

        Rebuild();
    }

    void Insert(int index, IReadOnlyList<View> rows)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            var at = index + i;
            if (_separated)
            {
                var card = new Border { Padding = 0, Content = rows[i] };
                _cards.Insert(at, card);
                _stack.Insert(at, card);
                continue;
            }

            var separator = new BoxView { InputTransparent = true };
            _separators.Insert(at, separator);
            _stack.Insert(2 * at, separator);
            _stack.Insert(2 * at + 1, rows[i]);
        }

        if (_separated)
            PaintCards(SpineSectionStyleOptions.Resolve(StyleOptions));
        UpdateSeparators();
    }

    // Only the separators follow a row: re-parenting the rows would reset their bindings, whose
    // changes land here again.
    void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IsVisible) or nameof(SpineRow.Icon) or nameof(SpineRow.IconBackground) or nameof(SpineRow.StyleOptions))
            UpdateSeparators();
    }

    // Each row gets a separator before it; UpdateSeparators shows the ones between visible rows.
    void Rebuild()
    {
        _stack.Clear();
        foreach (var card in _cards)
            card.Content = null;
        _cards.Clear();
        _separators.Clear();
        _separated = SpineSectionStyleOptions.Resolve(StyleOptions).SeparateRows;

        foreach (var row in _rows)
        {
            if (_separated)
            {
                var card = new Border { Padding = 0, Content = row };
                _cards.Add(card);
                _stack.Add(card);
                continue;
            }

            var separator = new BoxView { InputTransparent = true };
            _separators.Add(separator);
            _stack.Add(separator);
            _stack.Add(row);
        }

        PaintCards(SpineSectionStyleOptions.Resolve(StyleOptions));
        UpdateSeparators();
    }

    void PaintCards(SpineSectionStyleOptions style)
    {
        foreach (var card in _cards)
        {
            card.BackgroundColor = style.BackgroundColor;
            // A Color converts to a brush even when null, and WinUI throws on a brush without a colour.
            card.Stroke = style.BorderColor is { } border ? new SolidColorBrush(border) : null;
            card.StrokeThickness = style.BorderColor is null ? 0 : 1;
            if (card.StrokeShape is not RoundRectangle { CornerRadius: var current } || current != new CornerRadius(style.CornerRadius))
                card.StrokeShape = new RoundRectangle { CornerRadius = style.CornerRadius };
        }
    }

    void UpdateSeparators()
    {
        for (var i = 0; i < _rows.Count; i++)
        {
            if (_rows[i] is ColorSwatches swatches)
                swatches.SectionInset = TextInsetAround(i);
        }

        if (_separated)
        {
            for (var i = 0; i < _cards.Count; i++)
                _cards[i].IsVisible = _rows[i].IsVisible;
            return;
        }

        var style = SpineSectionStyleOptions.Resolve(StyleOptions);
        var thickness = PixelStack.Snap(style.SeparatorThickness ?? SpineSectionStyleOptions.DefaultSeparatorThickness);
        var anyVisibleAbove = false;

        for (var i = 0; i < _separators.Count; i++)
        {
            var row = _rows[i];
            var separator = _separators[i];

            separator.IsVisible = style.ShowSeparators && row.IsVisible && anyVisibleAbove;
            separator.HeightRequest = thickness;
            separator.Color = style.SeparatorColor;
            // The background too: the MAUI template's implicit BoxView style gives every BoxView a near-black
            // BackgroundColor, which showed instead of the colour on an iPhone. A local value beats a style.
            separator.BackgroundColor = style.SeparatorColor;

            var leading = row switch
            {
                SpineRow spineRow => spineRow.TextInset,
                ColorSwatches { SectionInset: { } inset } => inset,
                _ => SpineRowStyleOptions.Resolve(null).Padding.Left,
            };
            separator.Margin = new Thickness(leading, 0, style.SeparatorTrailingInset, 0);

            anyVisibleAbove |= row.IsVisible;
        }
    }

    // Where the titles of the rows around a view that is not a row start: of the nearest visible row above it, else
    // below it, else of a hidden one, so discs under a row line up with that row's title.
    double TextInsetAround(int index)
    {
        SpineRow? Nearest(bool visible)
        {
            for (var i = index - 1; i >= 0; i--)
            {
                if (_rows[i] is SpineRow row && row.IsVisible == visible)
                    return row;
            }

            for (var i = index + 1; i < _rows.Count; i++)
            {
                if (_rows[i] is SpineRow row && row.IsVisible == visible)
                    return row;
            }

            return null;
        }

        return (Nearest(visible: true) ?? Nearest(visible: false))?.TextInset ?? SpineRowStyleOptions.Resolve(null).Padding.Left;
    }

    void ApplyText()
    {
        _header.Text = Header;
        _header.IsVisible = !string.IsNullOrEmpty(Header);
        _footer.Text = Footer;
        _footer.IsVisible = !string.IsNullOrEmpty(Footer);
    }

    // A group lower than twice the radius, such as one short row, is a capsule as in iOS Settings;
    // a larger radius would make the arcs overlap.
    void ApplyShape()
    {
        var radius = SpineSectionStyleOptions.Resolve(StyleOptions).CornerRadius;

        if (_group.Height > 0)
            radius = Math.Min(radius, _group.Height / 2);

        if (_group.StrokeShape is RoundRectangle { CornerRadius: var current } && current == new CornerRadius(radius))
            return;

        _group.StrokeShape = new RoundRectangle { CornerRadius = radius };
    }

    void Repaint()
    {
        var style = SpineSectionStyleOptions.Resolve(StyleOptions);

        if (style.SeparateRows != _separated)
            Rebuild();

        _group.BackgroundColor = _separated ? Colors.Transparent : style.BackgroundColor;
        _group.Stroke = !_separated && style.BorderColor is { } border ? new SolidColorBrush(border) : null;
        _group.StrokeThickness = _separated || style.BorderColor is null ? 0 : 1;
        _stack.Spacing = _separated ? style.RowSpacing : 0;
        PaintCards(style);
        ApplyShape();

        _header.TextColor = style.HeaderColor;
        _header.FontSize = style.HeaderFontSize;
        _header.FontAttributes = style.HeaderFontAttributes;
        _header.FontFamily = style.FontFamily;
        _header.Padding = new Thickness(style.TextInset, 0);

        _footer.TextColor = style.FooterColor;
        _footer.FontSize = style.FooterFontSize;
        _footer.FontFamily = style.FontFamily;
        _footer.Padding = new Thickness(style.TextInset, 0);

        UpdateSeparators();
    }

    // Pixels per point the views are drawn at. Mac Catalyst with the iPad idiom draws at 2 and then shrinks the whole
    // window to 77 %, which blurs every line; the Mac idiom draws 1:1 and stays sharp.
    internal static double PixelScale => Math.Max(1, DeviceDisplay.Current.MainDisplayInfo.Density);

    // A vertical stack that gives each child a whole number of physical pixels. Row heights such as 52.4 points would
    // otherwise put each separator at a different sub-pixel offset, some drawn on one pixel row and others smeared
    // over two.
    sealed class PixelStack : VerticalStackLayout, ILayoutManager
    {
        // Up to whole pixels, so a row is never cut; a value a rounding error above a pixel stays on it.
        public static double Snap(double value) => value <= 0 ? 0 : Math.Max(1, Math.Ceiling(value * PixelScale - 0.01)) / PixelScale;

        protected override ILayoutManager CreateLayoutManager() => this;

        Size ILayoutManager.Measure(double widthConstraint, double heightConstraint)
        {
            var width = widthConstraint - Padding.HorizontalThickness;
            double widest = 0, height = 0;
            var any = false;

            foreach (var child in this)
            {
                if (child.Visibility == Visibility.Collapsed)
                    continue;

                var size = child.Measure(width, double.PositiveInfinity);
                widest = Math.Max(widest, size.Width);
                height += Snap(size.Height) + (any ? Snap(Spacing) : 0);
                any = true;
            }

            return new Size(
                double.IsInfinity(widthConstraint) ? widest + Padding.HorizontalThickness : widthConstraint,
                height + Padding.VerticalThickness);
        }

        Size ILayoutManager.ArrangeChildren(Rect bounds)
        {
            var left = bounds.Left + Padding.Left;
            var width = bounds.Width - Padding.HorizontalThickness;
            var top = bounds.Top + Padding.Top;
            var any = false;

            foreach (var child in this)
            {
                if (child.Visibility == Visibility.Collapsed)
                    continue;

                if (any)
                    top += Snap(Spacing);

                var height = Snap(child.DesiredSize.Height);
                child.Arrange(new Rect(left, top, width, height));
                top += height;
                any = true;
            }

            return bounds.Size;
        }
    }
}
