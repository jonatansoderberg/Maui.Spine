#if ANDROID
using Android.Content.Res;
using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;
using Google.Android.Material.Button;
using Microsoft.Maui.Platform;

namespace Plugin.Maui.Spine.Presentation;

internal sealed partial class PagePresenter
{
    // Material's state layer on the title: the ripple in the title's colour at the pressed state's 10 %, no fill, no
    // shadow. TalkBack says what a double tap does: "double-tap to show menu".
    partial void ConnectTitleMenuTarget(Button target)
    {
        target.HandlerChanged += (_, _) =>
        {
            if (target.Handler?.PlatformView is not MaterialButton button)
                return;

            button.StateListAnimator = null;
            button.Elevation = 0;
            button.InsetTop = 0;
            button.InsetBottom = 0;
            ApplyTitleMenuRipple(button);
            ViewCompat.ReplaceAccessibilityAction(button, AccessibilityNodeInfoCompat.AccessibilityActionCompat.ActionClick!,
                Common.SpineStrings.Current["Spine.TitleMenu.Open"], null);
        };
    }

    partial void UpdateTitleMenuTarget()
    {
        if (_titleMenuTarget?.Handler?.PlatformView is MaterialButton button)
            ApplyTitleMenuRipple(button);
    }

    private void ApplyTitleMenuRipple(MaterialButton button) =>
        button.RippleColor = ColorStateList.ValueOf((_titleLabel?.TextColor ?? Colors.Black).WithAlpha(0.1f).ToPlatform());
}
#endif
