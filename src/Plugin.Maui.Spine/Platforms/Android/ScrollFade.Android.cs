using Android.Views;
using Android.Widget;
using AView = Android.Views.View;
using ScrollView = Microsoft.Maui.Controls.ScrollView;

namespace Plugin.Maui.Spine.Extensions;

internal sealed partial class ScrollFadeState
{
    partial void Connect()
    {
        if (_view.Handler?.PlatformView is not AView platformView)
            return;

        // Android has the fade built in, and lets it grow with the scroll by itself. A sideways ScrollView is a view of
        // its own inside the upright one.
        var horizontal = ScrollFade.IsHorizontal(_view);
        var list = horizontal && platformView is ViewGroup group && _view is ScrollView && group.GetChildAt(0) is HorizontalScrollView sideways
            ? sideways
            : platformView;

        list.VerticalFadingEdgeEnabled = !horizontal && Length > 0;
        list.HorizontalFadingEdgeEnabled = horizontal && Length > 0;
        list.SetFadingEdgeLength((int)Math.Round(Length * (list.Resources?.DisplayMetrics?.Density ?? 1)));
        list.Invalidate();
    }
}
