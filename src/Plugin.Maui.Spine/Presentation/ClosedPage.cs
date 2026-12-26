using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Services;
#if IOS || MACCATALYST
using UIKit;
#endif

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// Lets go of a page that has been closed and is made anew the next time (<see cref="NavigableAttribute.Lifetime"/>):
/// disconnects its handlers, as MAUI's own navigation does with a page it has popped. A view that knows its page and
/// listens to its native view is otherwise held by that view, which is held by the page's, and none of them goes (#1083).
/// A view with <c>HandlerProperties.DisconnectPolicy="Manual"</c> keeps its handler, here as in MAUI.
/// </summary>
internal static class ClosedPage
{
    public static void LetGo(View page)
    {
        if (page.BindingContext is not ViewModelBase { IsReused: false })
            return;

        // The page's views clean up in their own Unloaded, which needs their handlers.
        if (page.IsLoaded)
        {
            page.Unloaded += OnUnloaded;
            return;
        }

        page.Dispatcher.Dispatch(() => Disconnect(page));
    }

    private static void OnUnloaded(object? sender, EventArgs e)
    {
        var page = (View)sender!;
        page.Unloaded -= OnUnloaded;
        page.Dispatcher.Dispatch(() => Disconnect(page));
    }

    private static void Disconnect(View page)
    {
        // Shown again in the meantime.
        if (page.Parent is not null)
            return;

#if IOS || MACCATALYST
        // UIKit keeps the native list of a sheet that closed with a search field in it, and the list holds the page
        // through MAUI's layout and delegate. Left without them it is an empty view.
        var list = NavigableMeta.FindFirstScrollable(page);
        var native = (list?.Handler?.PlatformView as UIView)?.Subviews.OfType<UICollectionView>().FirstOrDefault()
            ?? list?.Handler?.PlatformView as UICollectionView;
#endif
        page.DisconnectHandlers();
#if IOS || MACCATALYST
        if (native is not null && list?.Handler is null)
        {
            native.DataSource = null;
            native.Delegate = null;
            native.CollectionViewLayout = new UICollectionViewFlowLayout();
        }
#endif

        // Hosted beside the page, not in it.
        if (page is IPageFooterSource beside)
        {
            beside.Footer?.DisconnectHandlers();
            beside.HeaderRow?.DisconnectHandlers();
        }
    }
}
