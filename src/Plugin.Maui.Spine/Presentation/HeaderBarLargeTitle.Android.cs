#if ANDROID
using Android.Content.Res;
using Android.Graphics.Drawables;
using Android.Widget;
using AndroidX.Core.View;
using AndroidX.Core.View.Accessibility;
using AndroidX.Core.Widget;
using Microsoft.Maui.Platform;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using AView = Android.Views.View;

namespace Plugin.Maui.Spine.Presentation;

public partial class HeaderBarLargeTitle
{
    // The chevron is the text view's end drawable, which the view measures and keeps when it ellipsizes the text; a
    // click opens the menu as a PopupMenu under the title, with Material's ripple over it.
    private MenuClickListener? _menuListener;
    private Drawable? _foregroundBefore;
    private string? _chevronKey;

    /// <summary>The corners of the title's ripple.</summary>
    private const float RippleCornerRadius = 12;

    partial void ApplyPlatformTitleMenu(MenuItems? menu)
    {
        if (Handler?.PlatformView is not TextView view)
            return;

        if (menu is null)
        {
            RemoveMenu(view);
            return;
        }

        if (_menuListener is null)
        {
            _menuListener = new MenuClickListener(this);
            view.SetOnClickListener(_menuListener);
            if (OperatingSystem.IsAndroidVersionAtLeast(23))
                _foregroundBefore = view.Foreground;
        }

        _menuListener.Items = menu;
        ApplyChevron(view);
        ViewCompat.ReplaceAccessibilityAction(view, AccessibilityNodeInfoCompat.AccessibilityActionCompat.ActionClick!,
            Common.SpineStrings.Current["Spine.TitleMenu.Open"], null);
    }

    private void ApplyChevron(TextView view)
    {
        var font = FontSize > 0 ? FontSize : HeaderBarConstants.LargeTitleFontSize;
        var density = view.Resources?.DisplayMetrics?.Density ?? 1;
        var key = $"{font}|{FontAttributes}";

        if (key != _chevronKey && Handler?.MauiContext?.Services is { } services
            && TitleMenuChevron.Png(services, font, FontAttributes, Colors.White) is { } png
            && Android.Graphics.BitmapFactory.DecodeByteArray(png, 0, png.Length) is { } bitmap)
        {
            var size = TitleMenuChevron.Size(font);
            var drawable = new BitmapDrawable(view.Resources, bitmap);
            drawable.SetBounds(0, 0, (int)Math.Round(size.Width * density), (int)Math.Round(size.Height * density));
            view.SetCompoundDrawablesRelative(null, null, drawable, null);
            view.CompoundDrawablePadding = (int)Math.Round(TitleMenuChevron.Gap(font) * density);
            _chevronKey = key;
        }

        TextViewCompat.SetCompoundDrawableTintList(view, view.TextColors);

        if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
            var mask = new GradientDrawable();
            mask.SetColor(Android.Graphics.Color.White);
            mask.SetCornerRadius(RippleCornerRadius * density);
            var colour = new Android.Graphics.Color(view.CurrentTextColor);
            view.Foreground = new RippleDrawable(ColorStateList.ValueOf(Android.Graphics.Color.Argb(26, colour.R, colour.G, colour.B)), null, mask);
        }
    }

    private void RemoveMenu(TextView view)
    {
        if (_menuListener is null)
            return;

        view.SetOnClickListener(null);
        view.Clickable = false;
        view.SetCompoundDrawablesRelative(null, null, null, null);
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
            view.Foreground = _foregroundBefore;
        ViewCompat.RemoveAccessibilityAction(view, AccessibilityNodeInfoCompat.AccessibilityActionCompat.ActionClick!.Id);

        _menuListener.Dispose();
        _menuListener = null;
        _foregroundBefore = null;
        _chevronKey = null;
    }

    private sealed class MenuClickListener(HeaderBarLargeTitle owner) : Java.Lang.Object, AView.IOnClickListener
    {
        private readonly WeakReference<HeaderBarLargeTitle> _owner = new(owner);

        public MenuItems? Items { get; set; }

        public void OnClick(AView? anchor)
        {
            if (Items is not null && anchor is not null && _owner.TryGetTarget(out var owner) && owner.Handler is { } handler)
                SpineExtensions.ShowPopup(handler, anchor, Items, owner, null);
        }
    }
}
#endif
