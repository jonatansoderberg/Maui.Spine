using System.Collections;

namespace MauiSpineSampleApp.Controls;

/// <summary>
/// The page margin for a grid where <c>SafeArea.PageMargin</c> has no effect on it: on iOS 26 and macOS 26
/// MAUI's grid layout ignores the collection view's layout margins (#937). <see cref="CellProperty"/> on an
/// item template's root gives each cell the margin its column needs, so the cells are equally wide, start at
/// the page margin and keep the layout's gap; <see cref="EdgeProperty"/> on a header or a footer gives it the
/// page margin on both sides. Elsewhere both do nothing and <c>SafeArea.PageMargin</c> does the work.
/// </summary>
/// <remarks>
/// For a grid whose items stay where they are. A cell in the first or the last column is drawn a few points
/// outside its slot, which shows while cells move during a reorder or an insert. The margin is read when the
/// cell gets its item, not again when the window changes width.
/// </remarks>
public static class GridPageMargin
{
    static readonly bool IsNeeded = OperatingSystem.IsIOSVersionAtLeast(26) || OperatingSystem.IsMacCatalystVersionAtLeast(26);

    public static readonly BindableProperty CellProperty =
        BindableProperty.CreateAttached("Cell", typeof(bool), typeof(GridPageMargin), false, propertyChanged: OnCellChanged);

    public static readonly BindableProperty EdgeProperty =
        BindableProperty.CreateAttached("Edge", typeof(bool), typeof(GridPageMargin), false, propertyChanged: OnEdgeChanged);

    public static bool GetCell(BindableObject view) => (bool)view.GetValue(CellProperty);
    public static void SetCell(BindableObject view, bool value) => view.SetValue(CellProperty, value);

    public static bool GetEdge(BindableObject view) => (bool)view.GetValue(EdgeProperty);
    public static void SetEdge(BindableObject view, bool value) => view.SetValue(EdgeProperty, value);

    static void OnEdgeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (IsNeeded && bindable is View view && newValue is true)
            view.Margin = new Thickness(HeaderBarConstants.PageMargin, view.Margin.Top, HeaderBarConstants.PageMargin, view.Margin.Bottom);
    }

    static void OnCellChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (!IsNeeded || bindable is not View view || newValue is not true)
            return;

        view.BindingContextChanged += static (sender, _) => Apply((View)sender!);
        view.ParentChanged += static (sender, _) => Apply((View)sender!);
        Apply(view);
    }

    static void Apply(View cell)
    {
        if (cell.BindingContext is not { } item || FindCollectionView(cell) is not { ItemsLayout: GridItemsLayout { Span: > 0 } grid } list)
            return;

        var index = IndexOf(list.ItemsSource, item);
        if (index < 0)
            return;

        // MAUI lays out slots that fill the full width. A cell starts at margin + column × (cell + gap), which is
        // margin − column × 2 × margin / span from the start of its slot: negative in the last columns of a wide grid.
        var margin = HeaderBarConstants.PageMargin;
        var share = 2 * margin / grid.Span;
        var left = margin - index % grid.Span * share;

        cell.Margin = new Thickness(left, cell.Margin.Top, share - left, cell.Margin.Bottom);
    }

    static CollectionView? FindCollectionView(Element element)
    {
        for (var parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is CollectionView list)
                return list;
        }

        return null;
    }

    static int IndexOf(IEnumerable? items, object item)
    {
        if (items is IList list)
            return list.IndexOf(item);

        var index = 0;
        foreach (var candidate in items ?? Array.Empty<object>())
        {
            if (Equals(candidate, item))
                return index;
            index++;
        }

        return -1;
    }
}
