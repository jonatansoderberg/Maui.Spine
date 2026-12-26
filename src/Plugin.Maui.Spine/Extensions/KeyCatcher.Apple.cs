#if IOS || MACCATALYST

using CoreFoundation;
using CoreGraphics;
using Foundation;
using Plugin.Maui.Spine.Core;
using UIKit;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// The keyboard's way to <see cref="SpinePage{TViewModel}.OnKey"/> on iOS and Mac Catalyst. UIKit gives a key to the
/// first responder and up from there, so a view without a look of its own is that in every window that shows a page
/// with an <c>OnKey</c>, and offers what it gets to the page on top.
/// </summary>
/// <remarks>
/// An app where no page overrides <c>OnKey</c> gets none of this. A text field that is edited is the first responder
/// itself and keeps its keys; the catcher takes over again when the editing ends.
/// </remarks>
internal sealed class KeyCatcher : UIView
{
    /// <summary>How long a key is held before it repeats, and how often after that: about the system's own.</summary>
    static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(400), RepeatInterval = TimeSpan.FromMilliseconds(80);

    /// <summary>A page is told that it appears before its sheet has put it in a window.</summary>
    static readonly TimeSpan WindowWait = TimeSpan.FromMilliseconds(80);
    const int WindowTries = 12;

    /// <summary>
    /// When to look for the keyboard after a page has left: a sheet on its way down takes the first responder from
    /// everything behind it, and gives it to nobody.
    /// </summary>
    static readonly double[] TakeBackAfter = [0.1, 0.45, 0.9];

    readonly Dictionary<UIKeyboardHidUsage, Held> _held = [];
    NSObject? _keyWindow, _fieldEnded, _textEnded;

    /// <summary>A key that is down: the page that took it, which gets its release too, and the repeats so far.</summary>
    sealed class Held(Element page, KeyPress key)
    {
        public Element Page { get; } = page;
        public KeyPress Key { get; set; } = key;
        public NSTimer? Timer { get; set; }
    }

    KeyCatcher() : base(new CGRect(0, 0, 1, 1))
    {
        AccessibilityElementsHidden = true;
        // The keyboard focus of the Mac and the iPad may rest here, and is not to be seen.
        FocusEffect = null;
    }

    public override bool CanBecomeFirstResponder => true;

    public override bool CanBecomeFocused => true;

    /// <summary>Sees to it that <paramref name="page"/>'s window has a catcher, and that it has the keyboard.</summary>
    public static void Attach(VisualElement page) => Attach(page, WindowTries);

    static void Attach(VisualElement page, int tries)
    {
        if (!KeyFocus.IsShown(page))
            return;

        if (page.Handler?.PlatformView is not UIView { Window: { } window })
        {
            if (tries > 0)
                page.Dispatcher.DispatchDelayed(WindowWait, () => Attach(page, tries - 1));
            return;
        }

        var catcher = window.Subviews.OfType<KeyCatcher>().FirstOrDefault();
        if (catcher is null)
            window.AddSubview(catcher = new KeyCatcher());

        catcher.TakeKeyboard();
    }

    /// <summary>Gives the keyboard back to the page on top after another has left.</summary>
    public static void Return()
    {
        foreach (var after in TakeBackAfter)
        {
            NSTimer.CreateScheduledTimer(after, static _ =>
            {
                if (KeyFocus.TopPage() is VisualElement { Handler.PlatformView: UIView { Window: { } window } })
                    window.Subviews.OfType<KeyCatcher>().FirstOrDefault()?.TakeKeyboard();
            });
        }
    }

    /// <summary>Becomes the first responder, unless a text field or another view of the app's already is.</summary>
    void TakeKeyboard()
    {
        if (Window is not { } window || IsFirstResponder || !KeyFocus.TopPageTakesKeys())
            return;

        if (FindFirstResponder(window) is null)
            BecomeFirstResponder();
    }

    static UIView? FindFirstResponder(UIView view)
    {
        if (view.IsFirstResponder)
            return view;

        foreach (var subview in view.Subviews)
        {
            if (FindFirstResponder(subview) is { } found)
                return found;
        }

        return null;
    }

    public override void MovedToWindow()
    {
        base.MovedToWindow();
        Release();

        if (Window is null)
            return;

        var center = NSNotificationCenter.DefaultCenter;
        var self = new WeakReference<KeyCatcher>(this);
        void Later(NSNotification _) => DispatchQueue.MainQueue.DispatchAsync(() =>
        {
            if (self.TryGetTarget(out var catcher))
                catcher.TakeKeyboard();
        });

        _keyWindow = center.AddObserver(UIWindow.DidBecomeKeyNotification, Later);
        _fieldEnded = center.AddObserver(UITextField.TextDidEndEditingNotification, Later);
        _textEnded = center.AddObserver(UITextView.TextDidEndEditingNotification, Later);
    }

    /// <summary>Lets go of the window's notifications and of every key that is down.</summary>
    void Release()
    {
        foreach (var observer in (NSObject?[])[_keyWindow, _fieldEnded, _textEnded])
        {
            if (observer is null)
                continue;
            NSNotificationCenter.DefaultCenter.RemoveObserver(observer);
            observer.Dispose();
        }

        _keyWindow = _fieldEnded = _textEnded = null;
        foreach (var held in _held.Values)
            held.Timer?.Invalidate();
        _held.Clear();
    }

    public override void PressesBegan(NSSet<UIPress> presses, UIPressesEvent evt)
    {
        var left = Offer(presses, press =>
        {
            // Command and Control belong to the menus and the system.
            if (press.Key is not { } key || (key.ModifierFlags & (UIKeyModifierFlags.Command | UIKeyModifierFlags.Control)) != 0)
                return false;

            var pressed = ToKeyPress(key);
            if (KeyFocus.TopPage() is not { } page || !KeyFocus.Dispatch(pressed))
                return false;

            Forget(key.KeyCode);
            Hold(key.KeyCode, new Held(page, pressed));
            return true;
        });

        if (left is not null)
            base.PressesBegan(left, evt);
    }

    public override void PressesEnded(NSSet<UIPress> presses, UIPressesEvent evt)
    {
        if (Offer(presses, press => press.Key is { } key && Up(key.KeyCode)) is { } left)
            base.PressesEnded(left, evt);
    }

    public override void PressesCancelled(NSSet<UIPress> presses, UIPressesEvent evt)
    {
        if (Offer(presses, press => press.Key is { } key && Up(key.KeyCode)) is { } left)
            base.PressesCancelled(left, evt);
    }

    /// <summary>The presses nobody took, which go on up the responder chain; <see langword="null"/> when there are none.</summary>
    static NSSet<UIPress>? Offer(NSSet<UIPress> presses, Func<UIPress, bool> take)
    {
        var left = presses.OfType<UIPress>().Where(press => !take(press)).ToArray();
        return left.Length == 0 ? null : new NSSet<UIPress>(left);
    }

    /// <summary>UIKit tells of a key once, when it goes down; the repeats a held key gives elsewhere are made here.</summary>
    void Hold(UIKeyboardHidUsage code, Held held)
    {
        _held[code] = held;
        var self = new WeakReference<KeyCatcher>(this);
        held.Timer = NSTimer.CreateScheduledTimer(RepeatDelay.TotalSeconds, _ =>
        {
            if (!self.TryGetTarget(out var catcher) || !catcher._held.ContainsKey(code))
                return;
            held.Timer = NSTimer.CreateRepeatingScheduledTimer(RepeatInterval.TotalSeconds, timer =>
            {
                // A held Enter that opened a page does not go on into that page.
                if (!ReferenceEquals(KeyFocus.TopPage(), held.Page))
                {
                    timer.Invalidate();
                    return;
                }

                held.Key = held.Key with { RepeatCount = held.Key.RepeatCount + 1 };
                KeyFocus.Dispatch(held.Key);
            });
        });
    }

    bool Up(UIKeyboardHidUsage code)
    {
        if (Forget(code) is not { } held)
            return false;

        KeyFocus.Dispatch(held.Key with { IsDown = false, RepeatCount = 0 }, held.Page);
        return true;
    }

    Held? Forget(UIKeyboardHidUsage code)
    {
        if (!_held.Remove(code, out var held))
            return null;

        held.Timer?.Invalidate();
        return held;
    }

    static KeyPress ToKeyPress(UIKey key) => new(
        key.KeyCode switch
        {
            UIKeyboardHidUsage.KeyboardUpArrow => SpineKey.Up,
            UIKeyboardHidUsage.KeyboardDownArrow => SpineKey.Down,
            UIKeyboardHidUsage.KeyboardLeftArrow => SpineKey.Left,
            UIKeyboardHidUsage.KeyboardRightArrow => SpineKey.Right,
            UIKeyboardHidUsage.KeyboardReturnOrEnter or UIKeyboardHidUsage.KeypadEnter => SpineKey.Select,
            UIKeyboardHidUsage.KeyboardSpacebar => SpineKey.Space,
            UIKeyboardHidUsage.KeyboardTab => SpineKey.Tab,
            UIKeyboardHidUsage.KeyboardEscape => SpineKey.Escape,
            UIKeyboardHidUsage.KeyboardPageUp => SpineKey.PageUp,
            UIKeyboardHidUsage.KeyboardPageDown => SpineKey.PageDown,
            UIKeyboardHidUsage.KeyboardHome => SpineKey.Home,
            UIKeyboardHidUsage.KeyboardEnd => SpineKey.End,
            _ => SpineKey.Other,
        },
        IsDown: true,
        RepeatCount: 0,
        PlatformKeyCode: (int)key.KeyCode)
    {
        // The arrows and the function keys have names of UIKit's own here ("UIKeyInputUpArrow"), and Escape a control character.
        Text = key.CharactersIgnoringModifiers is { Length: 1 } text && !char.IsControl(text[0]) ? key.Characters : null,
    };
}

#endif
