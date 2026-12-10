#if IOS || MACCATALYST
using CoreGraphics;
using Microsoft.Maui.Handlers;
using UIKit;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>Gives the <see cref="HeaderBarView"/> a view that can let taps between its buttons through to the title.</summary>
internal sealed class HeaderBarViewHandler : ContentViewHandler
{
    protected override Microsoft.Maui.Platform.ContentView CreatePlatformView() =>
        new HeaderBarPlatformView { CrossPlatformLayout = VirtualView };
}

/// <summary>
/// With <c>InputTransparent</c> on and <c>CascadeInputTransparent</c> off, a tap between the bar's buttons reaches the
/// title row behind it (a title with a menu is a button) while the buttons still take theirs, as a layout's children
/// do. MAUI turns user interaction off on an input-transparent content view, which would also turn it off for
/// everything inside; with <c>CascadeInputTransparent</c> on, the whole bar lets taps through as before.
/// </summary>
internal sealed class HeaderBarPlatformView : Microsoft.Maui.Platform.ContentView
{
    private bool _interactive = true;

    public override bool UserInteractionEnabled
    {
        get => base.UserInteractionEnabled;
        set
        {
            base.UserInteractionEnabled = true;
            _interactive = value;
        }
    }

    public override UIView? HitTest(CGPoint point, UIEvent? uievent)
    {
        if (_interactive)
            return base.HitTest(point, uievent);

        if (CrossPlatformLayout is not HeaderBarView { CascadeInputTransparent: false })
            return null;

        var hit = base.HitTest(point, uievent);
        return hit == this ? null : hit;
    }
}
#endif
