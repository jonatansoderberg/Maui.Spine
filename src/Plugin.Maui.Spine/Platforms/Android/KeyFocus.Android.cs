using Android.Graphics.Drawables;
using Android.Views;
using Microsoft.Maui.Platform;
using Plugin.Maui.Spine.Core;
using AView = Android.Views.View;

namespace Plugin.Maui.Spine.Extensions;

public static partial class KeyFocus
{
    /// <summary>
    /// Puts <see cref="Dispatch"/> in front of a window's own key handling, so a page sees a key before
    /// Android's focus search does. The activity's window, and every dialog a sheet lives in.
    /// </summary>
    internal static void Attach(Android.Views.Window? window)
    {
        if (window?.Callback is { } callback and not KeyCallback)
            window.Callback = new KeyCallback(callback);
    }

    static partial void ReadKeyMode(ref bool keyMode) =>
        keyMode = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window?.DecorView is { IsInTouchMode: false };

    static KeyPress ToKeyPress(KeyEvent e) => new(
        e.KeyCode switch
        {
            Keycode.DpadUp => SpineKey.Up,
            Keycode.DpadDown => SpineKey.Down,
            Keycode.DpadLeft => SpineKey.Left,
            Keycode.DpadRight => SpineKey.Right,
            Keycode.DpadCenter or Keycode.Enter or Keycode.NumpadEnter or Keycode.ButtonA => SpineKey.Select,
            Keycode.Space => SpineKey.Space,
            Keycode.Tab => SpineKey.Tab,
            Keycode.Escape => SpineKey.Escape,
            Keycode.Menu => SpineKey.Menu,
            Keycode.MediaPlayPause or Keycode.MediaPlay or Keycode.MediaPause => SpineKey.PlayPause,
            Keycode.MediaRewind => SpineKey.Rewind,
            Keycode.MediaFastForward => SpineKey.FastForward,
            Keycode.PageUp => SpineKey.PageUp,
            Keycode.PageDown => SpineKey.PageDown,
            Keycode.MoveHome => SpineKey.Home,
            Keycode.MoveEnd => SpineKey.End,
            _ => SpineKey.Other,
        },
        e.Action == KeyEventActions.Down,
        e.RepeatCount,
        (int)e.KeyCode)
    {
        Text = e.UnicodeChar is > ' ' and var character && System.Text.Rune.IsValid(character) ? new System.Text.Rune(character).ToString() : null,
    };

    sealed class KeyCallback(Android.Views.Window.ICallback inner) : AndroidX.AppCompat.View.WindowCallbackWrapper(inner)
    {
        // Back is not offered: with the system's back gesture handling on, Android does not send it as a key,
        // so a page would get it on some devices only. Spine's own back handling has it.
        public override bool DispatchKeyEvent(KeyEvent? e) =>
            (e is { KeyCode: not Keycode.Back, Action: KeyEventActions.Down or KeyEventActions.Up } && Dispatch(ToKeyPress(e)))
            || base.DispatchKeyEvent(e);
    }
}

internal sealed partial class KeyFocusState
{
    AView? _host;
    GradientDrawable? _ring;
    bool _wasFocusable;

    partial void ConnectPlatform(object platformView)
    {
        if (platformView is not AView host)
            return;

        _host = host;
        _wasFocusable = host.Focusable;
        host.Focusable = true;
        host.FocusableInTouchMode = false;
        host.FocusChange += OnFocusChange;
        host.LayoutChange += OnLayoutChange;

        // The ring says where the focus is; Android's own highlight on top of it would say it twice.
        if (OperatingSystem.IsAndroidVersionAtLeast(26))
            host.DefaultFocusHighlightEnabled = false;
    }

    partial void DisconnectPlatform()
    {
        if (_host is not { } host)
            return;

        HideRing();
        host.FocusChange -= OnFocusChange;
        host.LayoutChange -= OnLayoutChange;
        host.Focusable = _wasFocusable;
        _host = null;
    }

    partial void UpdatePlatform()
    {
        if (_host is { IsFocused: true })
            ShowRing();
        else
            HideRing();
    }

    partial void FocusPlatform() => _host?.RequestFocus();

    void OnFocusChange(object? sender, AView.FocusChangeEventArgs e)
    {
        UpdatePlatform();
        KeyFocus.OnFocusChanged(_view, e.HasFocus);
    }

    void OnLayoutChange(object? sender, AView.LayoutChangeEventArgs e) => _ring?.SetBounds(0, 0, e.Right - e.Left, e.Bottom - e.Top);

    /// <summary>
    /// The ring is drawn in the view's overlay, inside its bounds and with its corners: over the content, and
    /// without taking the foreground, which holds <see cref="Tap"/>'s ripple.
    /// </summary>
    void ShowRing()
    {
        if (_host is not { } host)
            return;

        if (!KeyFocus.GetShowRing(_view))
        {
            HideRing();
            return;
        }

        var density = host.Resources?.DisplayMetrics?.Density ?? 1;
        var ring = _ring;

        if (ring is null)
        {
            ring = new GradientDrawable();
            ring.SetColor(Android.Graphics.Color.Transparent);
            host.Overlay?.Add(ring);
            _ring = ring;
        }

        if (_view is Border { StrokeShape: Microsoft.Maui.Controls.Shapes.Ellipse })
            ring.SetShape(ShapeType.Oval);
        else
            ring.SetCornerRadius((float)(TapState.CornerRadiusOf(_view) * density));

        ring.SetStroke((int)Math.Round(KeyFocus.GetRingThickness(_view) * density), KeyFocus.RingColorOf(_view).ToPlatform());
        ring.SetBounds(0, 0, host.Width, host.Height);
        host.Invalidate();
    }

    void HideRing()
    {
        if (_ring is not { } ring)
            return;

        _host?.Overlay?.Remove(ring);
        ring.Dispose();
        _ring = null;
    }
}
