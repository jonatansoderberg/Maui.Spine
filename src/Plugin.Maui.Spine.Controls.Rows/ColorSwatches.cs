using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Microsoft.Maui.Controls.Shapes;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using Plugin.Maui.Spine.Layouts;

namespace Plugin.Maui.Spine.Controls;

/// <summary>
/// A choice of colour as discs, a ring around the one in use: the colours a settings page offers for an accent, a
/// tint or a label. The discs wrap over as many lines as they need.
/// </summary>
/// <remarks>
/// <para>
/// Inside a <see cref="SpineSection"/> the first disc starts where the rows' titles start, whatever the rows' icons
/// and style are, and the separator above the discs starts there too. Outside a section there is no indent.
/// </para>
/// <para>
/// <see cref="SelectedColor"/> and <see cref="SelectedItem"/> say the same thing and follow each other. A colour that
/// is none of the discs' shows no ring, so the control stands beside a <c>ColorWell</c> row that picks any colour:
/// bind both to the same colour.
/// </para>
/// <para>
/// Each disc is one element to a screen reader, a button that says its <see cref="ColorSwatch.Name"/> and whether it
/// is selected, and a pointer over it shows the name.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// &lt;SpineSection Header="Colour"&gt;
///     &lt;SpineRow Icon="palette.svg" Title="Colour" Command="{Binding PickAnyColourCommand}"&gt;
///         &lt;SpineRow.Accessory&gt;&lt;ColorWell SelectedColor="{Binding Colour}" /&gt;&lt;/SpineRow.Accessory&gt;
///     &lt;/SpineRow&gt;
///     &lt;ColorSwatches ItemsSource="{Binding Colours}" SelectedColor="{Binding Colour}" /&gt;
/// &lt;/SpineSection&gt;
/// </code>
/// </example>
public class ColorSwatches : ContentView
{
    /// <summary>Identifies the <see cref="ItemsSource"/> bindable property.</summary>
    public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
        nameof(ItemsSource), typeof(IEnumerable), typeof(ColorSwatches), null,
        propertyChanged: static (b, o, n) => ((ColorSwatches)b).OnItemsSourceChanged(o as IEnumerable, n as IEnumerable));

    /// <summary>Identifies the <see cref="SelectedItem"/> bindable property.</summary>
    public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(
        nameof(SelectedItem), typeof(ColorSwatch), typeof(ColorSwatches), null, BindingMode.TwoWay,
        propertyChanged: static (b, o, n) => ((ColorSwatches)b).OnSelectedItemChanged((ColorSwatch?)o, (ColorSwatch?)n));

    /// <summary>Identifies the <see cref="SelectedColor"/> bindable property.</summary>
    public static readonly BindableProperty SelectedColorProperty = BindableProperty.Create(
        nameof(SelectedColor), typeof(Color), typeof(ColorSwatches), null, BindingMode.TwoWay,
        propertyChanged: static (b, o, n) => ((ColorSwatches)b).OnSelectedColorChanged((Color?)o, (Color?)n));

    /// <summary>Identifies the <see cref="SelectionChangedCommand"/> bindable property.</summary>
    public static readonly BindableProperty SelectionChangedCommandProperty = BindableProperty.Create(
        nameof(SelectionChangedCommand), typeof(ICommand), typeof(ColorSwatches));

    /// <summary>Identifies the <see cref="SelectionCommandTrigger"/> bindable property.</summary>
    public static readonly BindableProperty SelectionCommandTriggerProperty = BindableProperty.Create(
        nameof(SelectionCommandTrigger), typeof(SelectionCommandTrigger), typeof(ColorSwatches), SelectionCommandTrigger.UserOnly);

    /// <summary>Identifies the <see cref="StyleOptions"/> bindable property.</summary>
    public static readonly BindableProperty StyleOptionsProperty = BindableProperty.Create(
        nameof(StyleOptions), typeof(ColorSwatchesStyleOptions), typeof(ColorSwatches), null,
        propertyChanged: static (b, _, _) => ((ColorSwatches)b).Repaint());

    /// <summary>
    /// The discs, in order: a list of <see cref="ColorSwatch"/>. A list that raises
    /// <see cref="INotifyCollectionChanged.CollectionChanged"/> is followed, and so is a change of a swatch's colour or
    /// name; the control listens weakly, so a list that lives longer than the page does not keep the page.
    /// </summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// The disc with the ring. TwoWay. <see langword="null"/> when <see cref="SelectedColor"/> is none of the discs'.
    /// Setting it sets <see cref="SelectedColor"/> to the disc's colour in the theme in use.
    /// </summary>
    public ColorSwatch? SelectedItem
    {
        get => (ColorSwatch?)GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>
    /// The colour in use. TwoWay. The disc that has it, as its <see cref="ColorSwatch.Color"/> or its
    /// <see cref="ColorSwatch.DarkColor"/>, gets the ring; a colour that no disc has shows no ring and is kept.
    /// </summary>
    public Color? SelectedColor
    {
        get => (Color?)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>
    /// Run when the user picks a disc, with its <see cref="ColorSwatch"/> as the parameter and after
    /// <see cref="SelectedItem"/> and <see cref="SelectedColor"/> have it. A change from a binding or from code does not
    /// run it unless <see cref="SelectionCommandTrigger"/> says so, and a tap on the disc already selected never does.
    /// </summary>
    public ICommand? SelectionChangedCommand
    {
        get => (ICommand?)GetValue(SelectionChangedCommandProperty);
        set => SetValue(SelectionChangedCommandProperty, value);
    }

    /// <summary>
    /// When <see cref="SelectionChangedCommand"/> runs: for the user's own picks
    /// (<see cref="SelectionCommandTrigger.UserOnly"/>, the default) or for every change of the selection.
    /// <see cref="SelectionChanged"/> is raised for every change either way.
    /// </summary>
    public SelectionCommandTrigger SelectionCommandTrigger
    {
        get => (SelectionCommandTrigger)GetValue(SelectionCommandTriggerProperty);
        set => SetValue(SelectionCommandTriggerProperty, value);
    }

    /// <summary>Sizes and colours of this control; see <see cref="ColorSwatchesStyleOptions"/>.</summary>
    public ColorSwatchesStyleOptions? StyleOptions
    {
        get => (ColorSwatchesStyleOptions?)GetValue(StyleOptionsProperty);
        set => SetValue(StyleOptionsProperty, value);
    }

    /// <summary>
    /// Raised when the selection changes, by the user or from code;
    /// <see cref="ColorSelectionChangedEventArgs.IsUserInitiated"/> tells which.
    /// </summary>
    public event EventHandler<ColorSelectionChangedEventArgs>? SelectionChanged;

    sealed record Cell(ColorSwatch Swatch, Grid Target, Ellipse Ring, Ellipse Disc);

    readonly WrapLayout _layout = new();
    readonly List<Cell> _cells = [];
    readonly Command<ColorSwatch> _pick;
    readonly Listener _listener;
    double? _sectionInset;
    bool _syncing;
    bool _isUserSelecting;

    public ColorSwatches()
    {
        RowsStrings.EnsureRegistered();
        _pick = new Command<ColorSwatch>(OnPicked);
        _listener = new Listener(this);
        Content = _layout;
        Repaint();
        SpineTheme.Track(this, Repaint);
    }

    /// <summary>
    /// Where the rows' titles start in the section the control is a row of, set by the section;
    /// <see langword="null"/> outside one.
    /// </summary>
    internal double? SectionInset
    {
        get => _sectionInset;
        set
        {
            if (_sectionInset == value)
                return;

            _sectionInset = value;
            Repaint();
        }
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == nameof(IsEnabled))
            Repaint();
    }

    void OnItemsSourceChanged(IEnumerable? oldItems, IEnumerable? newItems)
    {
        if (oldItems is INotifyCollectionChanged oldObservable)
            oldObservable.CollectionChanged -= _listener.OnCollectionChanged;

        if (newItems is INotifyCollectionChanged observable)
            observable.CollectionChanged += _listener.OnCollectionChanged;

        Rebuild();
    }

    void Rebuild()
    {
        if (Dispatcher.IsDispatchRequired)
        {
            Dispatcher.Dispatch(Rebuild);
            return;
        }

        foreach (var cell in _cells)
            cell.Swatch.PropertyChanged -= _listener.OnSwatchChanged;
        _cells.Clear();
        _layout.Clear();

        foreach (var swatch in ItemsSource?.OfType<ColorSwatch>() ?? [])
        {
            var ring = new Ellipse { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            var disc = new Ellipse { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            var target = new Grid { Children = { ring, disc } };
            Tap.SetCommand(target, _pick);
            Tap.SetCommandParameter(target, swatch);
            Semantic.SetMerge(target, true);

            swatch.PropertyChanged += _listener.OnSwatchChanged;
            _cells.Add(new Cell(swatch, target, ring, disc));
            _layout.Add(target);
        }

        // The colour stays; the ring goes to the disc of the new list that has it.
        var selected = SelectedItem;
        if (selected is null || !_cells.Any(c => ReferenceEquals(c.Swatch, selected)))
            Commit(selected, Find(SelectedColor), SelectedColor, SelectedColor);
        else
            Repaint();
    }

    void OnPicked(ColorSwatch swatch)
    {
        if (ReferenceEquals(swatch, SelectedItem) && Same(SelectedColor, swatch.ColorFor(Theme)))
            return;

        _isUserSelecting = true;
        try
        {
            Commit(SelectedItem, swatch, SelectedColor, swatch.ColorFor(Theme));
        }
        finally
        {
            _isUserSelecting = false;
        }
    }

    void OnSelectedItemChanged(ColorSwatch? oldItem, ColorSwatch? newItem)
    {
        if (_syncing)
            return;

        var oldColor = SelectedColor;
        // A disc whose other theme's colour is the one in use keeps it; clearing the item clears the colour it gave.
        var color = newItem is not null ? (Has(newItem, oldColor) ? oldColor : newItem.ColorFor(Theme))
            : oldItem is not null ? null
            : oldColor;
        Commit(oldItem, newItem, oldColor, color);
    }

    void OnSelectedColorChanged(Color? oldColor, Color? newColor)
    {
        if (_syncing)
            return;

        var oldItem = SelectedItem;
        var item = oldItem is not null && Has(oldItem, newColor) ? oldItem : Find(newColor);
        Commit(oldItem, item, oldColor, newColor);
    }

    // Writes both properties as one change, then tells about it once.
    void Commit(ColorSwatch? oldItem, ColorSwatch? item, Color? oldColor, Color? color)
    {
        _syncing = true;
        try
        {
            // Written as a platform control writes what the user did, and only when it differs: a plain SetValue
            // removes a OneWay binding from the property, and the control would stop following its view model.
            if (!ReferenceEquals(SelectedItem, item))
                ((IElementController)this).SetValueFromRenderer(SelectedItemProperty, item);
            if (!Same(SelectedColor, color))
                ((IElementController)this).SetValueFromRenderer(SelectedColorProperty, color);
        }
        finally
        {
            _syncing = false;
        }

        Repaint();

        if (ReferenceEquals(oldItem, item) && Same(oldColor, color))
            return;

        var byUser = _isUserSelecting;
        SelectionChanged?.Invoke(this, new ColorSelectionChangedEventArgs(oldItem, item, oldColor, color, byUser));

        if ((byUser || SelectionCommandTrigger == SelectionCommandTrigger.AnyChange)
            && SelectionChangedCommand is { } command && command.CanExecute(item))
            command.Execute(item);
    }

    ColorSwatch? Find(Color? color) => color is null ? null : _cells.FirstOrDefault(c => Has(c.Swatch, color))?.Swatch;

    static bool Has(ColorSwatch swatch, Color? color) =>
        color is not null && (Same(swatch.Color, color) || Same(swatch.DarkColor, color));

    // As drawn, 8 bits a channel: a colour that went through a hex string or a picker still matches its disc.
    static bool Same(Color? a, Color? b) => a is null || b is null ? a is null && b is null : a.ToUint() == b.ToUint();

    static AppTheme Theme => Application.Current?.RequestedTheme == AppTheme.Dark ? AppTheme.Dark : AppTheme.Light;

    void Repaint()
    {
        var style = ColorSwatchesStyleOptions.Resolve(StyleOptions);
        var theme = Theme;
        var target = Math.Max(style.TargetSize, style.RingSize);
        // A disc is drawn in the middle of its tap target: the target hangs over the title's line by half the difference.
        var overhang = (target - style.DiscSize) / 2;

        _layout.Padding = _sectionInset is { } inset
            ? new Thickness(
                Math.Max(0, inset - overhang), style.VerticalPadding,
                Math.Max(0, SpineRowStyleOptions.Resolve(null).Padding.Right - overhang), style.VerticalPadding)
            : new Thickness(0, style.VerticalPadding);
        _layout.HorizontalSpacing = style.Spacing;
        _layout.VerticalSpacing = style.LineSpacing;
        _layout.Opacity = IsEnabled ? 1 : style.DisabledOpacity;

        var selected = SelectedItem;
        var strings = SpineStrings.Current;
        var ringBrush = new SolidColorBrush(style.RingColor);
        var outlineBrush = new SolidColorBrush(style.OutlineColor);

        foreach (var cell in _cells)
        {
            var isSelected = ReferenceEquals(cell.Swatch, selected);
            var color = cell.Swatch.ColorFor(theme) ?? Colors.Transparent;

            cell.Target.WidthRequest = cell.Target.HeightRequest = target;

            cell.Ring.WidthRequest = cell.Ring.HeightRequest = style.RingSize;
            cell.Ring.Stroke = ringBrush;
            cell.Ring.StrokeThickness = style.RingThickness;
            cell.Ring.IsVisible = isSelected;

            cell.Disc.WidthRequest = cell.Disc.HeightRequest = style.DiscSize;
            cell.Disc.Fill = new SolidColorBrush(color);
            cell.Disc.Stroke = outlineBrush;
            cell.Disc.StrokeThickness = style.OutlineThickness;

            var name = string.IsNullOrEmpty(cell.Swatch.Name) ? color.ToHex() : cell.Swatch.Name;
            SemanticProperties.SetDescription(cell.Target, isSelected ? strings.Get("Spine.ColorSwatches.Selected", name) : name);
            ToolTipProperties.SetText(cell.Target, name);
        }
    }

    // Holds the control weakly: the swatches and their list may live longer than the page.
    sealed class Listener(ColorSwatches control)
    {
        readonly WeakReference<ColorSwatches> _control = new(control);

        public void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_control.TryGetTarget(out var control))
                control.Rebuild();
            else if (sender is INotifyCollectionChanged observable)
                observable.CollectionChanged -= OnCollectionChanged;
        }

        public void OnSwatchChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_control.TryGetTarget(out var control))
                control.Repaint();
            else if (sender is ColorSwatch swatch)
                swatch.PropertyChanged -= OnSwatchChanged;
        }
    }
}
