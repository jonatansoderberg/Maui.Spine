#if IOS || MACCATALYST
using Foundation;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Extensions;
using UIKit;

namespace Plugin.Maui.Spine.Presentation;

public partial class HeaderBarLargeTitle
{
    // Over the label, in its own frame: the chevron in the room the label's padding keeps after the text, and a button
    // as large as the label whose menu opens on a tap, as UIKit's own title menus are buttons.
    private UIImageView? _chevronView;
    private UIButton? _menuButton;
    private double _chevronRoom;
    private string? _chevronKey;

    partial void ApplyPlatformTitleMenu(MenuItems? menu)
    {
        if (Handler?.PlatformView is not UILabel label)
            return;

        if (menu is null)
        {
            RemoveMenuViews(label);
            return;
        }

        if (_menuButton is null || !ReferenceEquals(_menuButton.Superview, label))
        {
            RemoveMenuViews(label);
            _chevronView = new UIImageView { ContentMode = UIViewContentMode.ScaleToFill, IsAccessibilityElement = false };
            _menuButton = new UIButton(UIButtonType.Custom) { ShowsMenuAsPrimaryAction = true };
            _menuButton.TouchDown += OnMenuTouchDown;
            _menuButton.TouchDragEnter += OnMenuTouchDown;
            _menuButton.TouchDragExit += OnMenuTouchUp;
            _menuButton.TouchUpInside += OnMenuTouchUp;
            _menuButton.TouchUpOutside += OnMenuTouchUp;
            _menuButton.TouchCancel += OnMenuTouchUp;
            label.UserInteractionEnabled = true;
            label.AddSubview(_chevronView);
            label.AddSubview(_menuButton);
        }

        _menuButton.Menu = SpineExtensions.BuildMenu(Handler, this, menu);

        // The button is what VoiceOver finds: the title, a heading, and a pop-up button by its menu.
        label.IsAccessibilityElement = false;
        _menuButton.AccessibilityLabel = Text;
        _menuButton.AccessibilityTraits = UIAccessibilityTrait.Button | UIAccessibilityTrait.Header;

        ApplyChevron(label);
        LayoutPlatformTitleMenu();
    }

    private void ApplyChevron(UILabel label)
    {
        var font = FontSize > 0 ? FontSize : HeaderBarConstants.LargeTitleFontSize;
        var size = TitleMenuChevron.Size(font);
        var room = TitleMenuChevron.Gap(font) + size.Width;
        if (Math.Abs(room - _chevronRoom) > 0.01)
        {
            Padding = new Thickness(Padding.Left, Padding.Top, Math.Max(0, Padding.Right - _chevronRoom) + room, Padding.Bottom);
            _chevronRoom = room;
        }

        var key = $"{font}|{FontAttributes}";
        if (key != _chevronKey && Handler?.MauiContext?.Services is { } services
            && TitleMenuChevron.Png(services, font, FontAttributes, Colors.Black) is { } png)
        {
            using var data = NSData.FromArray(png);
            _chevronView!.Image = UIImage.LoadFromData(data, UIScreen.MainScreen.Scale)?.ImageWithRenderingMode(UIImageRenderingMode.AlwaysTemplate);
            _chevronKey = key;
        }

        _chevronView!.TintColor = label.TextColor;
    }

    partial void LayoutPlatformTitleMenu()
    {
        if (_chevronView is null || _menuButton is null || Width <= 0 || Height <= 0)
            return;

        var size = TitleMenuChevron.Size(FontSize > 0 ? FontSize : HeaderBarConstants.LargeTitleFontSize);
        var right = Width - Math.Max(0, Padding.Right - _chevronRoom);
        _chevronView.Frame = new CoreGraphics.CGRect(right - size.Width, (Height - size.Height) / 2, size.Width, size.Height);
        _menuButton.Frame = new CoreGraphics.CGRect(0, 0, Width, Height);
    }

    private void RemoveMenuViews(UILabel label)
    {
        if (_menuButton is not null)
        {
            _menuButton.TouchDown -= OnMenuTouchDown;
            _menuButton.TouchDragEnter -= OnMenuTouchDown;
            _menuButton.TouchDragExit -= OnMenuTouchUp;
            _menuButton.TouchUpInside -= OnMenuTouchUp;
            _menuButton.TouchUpOutside -= OnMenuTouchUp;
            _menuButton.TouchCancel -= OnMenuTouchUp;
            _menuButton.RemoveFromSuperview();
            _menuButton = null;
            label.UserInteractionEnabled = false;
            label.IsAccessibilityElement = true;
        }

        _chevronView?.RemoveFromSuperview();
        _chevronView = null;
        _chevronKey = null;

        if (_chevronRoom > 0)
        {
            Padding = new Thickness(Padding.Left, Padding.Top, Math.Max(0, Padding.Right - _chevronRoom), Padding.Bottom);
            _chevronRoom = 0;
        }
    }

    private void OnMenuTouchDown(object? sender, EventArgs e) => SetPressed(true);

    private void OnMenuTouchUp(object? sender, EventArgs e) => SetPressed(false);
}
#endif
