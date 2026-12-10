using AsyncAwaitBestPractices;
using Foundation;
using ObjCRuntime;
using Plugin.Maui.Spine.Svg;
using System.Runtime.InteropServices;

namespace Plugin.Maui.Spine.Core;

// NSStatusBar and NSWindowDelegate are AppKit types absent from the Mac Catalyst managed bindings
// (.NET iOS SDK). They are accessed via Objective-C message sends using DllImport / P/Invoke.
public partial class SpineApplication<TNavigable> where TNavigable : INavigable
{
    // Stored as NSObject so the Xamarin/MAUI runtime retains them — raw IntPtr is not enough.
    private NSObject? _statusBar;
    private NSObject? _statusItem;
    private NSObject? _statusButton;
    private NSObject? _statusImage;
    private SpineMenuItemTarget? _closeTarget;

    /// <summary>The real AppKit window behind the Catalyst scene, once it has been key.</summary>
    private NSObject? _nsWindow;
    private readonly List<SpineMenuItemTarget> _menuTargets = [];

    partial void HookMacCatalystPlatform(Window window)
    {
        // As on Windows with Mica or Acrylic: the host page's background (the app's ContentPage style) would paint over
        // the backdrop, so it is cleared; Spine's pages are views inside it and show the material where they have no
        // background of their own. Without a backdrop the page is left alone.
        if (MacBackdrop.Applies(_services.GetRequiredService<SpineOptions>().MacBackdrop) && window.Page is { } host)
            host.BackgroundColor = Colors.Transparent;

        // Enable fullSizeContentView so UIWindow covers the full NSWindow frame (including
        // the native title bar), then read safeAreaInsets.top as the title bar height.
        // NavigationRegion uses that height to apply a per-page negative container margin
        // only for full-bleed pages (IsHeaderBarVisible=false, SafeAreaEdges=None).
        // The smallest the window can be made: UIKit's size restrictions, which MAUI's window carries.
        var spine = _services.GetRequiredService<SpineOptions>();
        if (spine.MacMinWidth > 0) window.MinimumWidth = spine.MacMinWidth;
        if (spine.MacMinHeight > 0) window.MinimumHeight = spine.MacMinHeight;

        var provider = _services.GetRequiredService<ISystemInsetsProvider>() as SystemInsetsProvider;
        if (provider is not null)
        {
            provider.MacUnifiedTitleBar = _services.GetRequiredService<SpineOptions>().MacOS.UnifiedTitleBar;
            provider.MacFitWindowToContent = _services.GetRequiredService<SpineOptions>().MacFitWindowToContent;

            // window.Activated fires while UIWindowScene is still a _UIPlaceholderWindowScene,
            // which doesn't expose the underlying NSWindow. Instead, observe AppKit notifications,
            // whose object IS the real NSWindow. DidBecomeKey alone left a window that opens without
            // focus (a login item, `open -g`) with the opaque system title bar until it was clicked;
            // DidChangeOcclusionState is posted when the window first comes on screen.
            void Adopt(NSNotification notification) => MainThread.BeginInvokeOnMainThread(() => AdoptWindow(notification.Object));

            void AdoptWindow(NSObject? nsObj)
            {
                if (nsObj is null) return;
                // Only the scene's window: menus, the status item and popovers have AppKit windows of their own, and
                // occlusion changes are posted for them too; a translucent menu showed white text on white.
                if (!AppKitObjC.IsSceneWindow(nsObj.Handle)) return;

                EnableFullSizeContentView(nsObj.Handle);
                AdoptNSWindow(nsObj);
                ApplyWindowSizes(nsObj.Handle, window.Handler?.PlatformView as UIKit.UIWindow);
                provider.MacWindow = nsObj.Handle;
                MacBackdrop.Apply(nsObj.Handle, window.Handler?.PlatformView as UIKit.UIWindow,
                    _services.GetRequiredService<SpineOptions>().MacBackdrop);

                if (window.Handler?.PlatformView is not UIKit.UIWindow uiWindow) return;

                if (provider.MacUnifiedTitleBar)
                    UnifyTitleBar(uiWindow, nsObj.Handle, provider);

                // Force a UIKit layout pass so safeAreaInsets update for the new
                // fullSizeContentView geometry before we read them.
                uiWindow.SetNeedsLayout();
                uiWindow.LayoutIfNeeded();

                // Read title-bar height now that UIKit has updated safeAreaInsets.
                // NavigationRegion applies a per-page negative container margin for
                // full-bleed pages (IsHeaderBarVisible=false, SafeAreaEdges=None);
                // non-full-bleed pages rely on MAUI's own safe-area offset instead.
                provider.UpdateFromUIWindow(uiWindow);
            }

            foreach (var name in new[] { "NSWindowDidChangeOcclusionStateNotification", "NSWindowDidBecomeKeyNotification" })
                NSNotificationCenter.DefaultCenter.AddObserver(new NSString(name), Adopt, null);

            // A window that opens without focus can come on screen before these observers exist, and then neither
            // notification arrives until it is clicked: look for the scene's window as well, for the first seconds.
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                for (var attempt = 0; attempt < 15 && _nsWindow is null; attempt++)
                {
                    await Task.Delay(200);
                    if (window.Handler?.PlatformView is not UIKit.UIWindow) continue;
                    var app = AppKitObjC.IntPtr_msgSend(Class.GetHandle("NSApplication"), Selector.GetHandle("sharedApplication"));
                    if (Runtime.GetNSObject<NSArray>(AppKitObjC.IntPtr_msgSend(app, Selector.GetHandle("windows"))) is not { } windows) continue;
                    for (nuint i = 0; i < windows.Count; i++)
                    {
                        var candidate = windows.GetItem<NSObject>(i);
                        if (AppKitObjC.IsSceneWindow(candidate.Handle))
                        {
                            AdoptWindow(candidate);
                            break;
                        }
                    }
                }
            });

            // The backdrop's material follows the NSWindow's appearance, which UIKit's theme does not change.
            if (Current is { } app)
                app.RequestedThemeChanged += (_, _) =>
                {
                    if (_nsWindow is { } ns)
                        MacBackdrop.Appearance(ns.Handle);
                };
        }

        var options = _services.GetRequiredService<SpineOptions>();
        var macOptions = options.MacOS;

        if (!options.MacShowTrayIcon && !options.MacCloseToBackground)
            return;

        // Defer to window.Activated: AppKit status-bar APIs are not reliably accessible
        // during CreateWindow on Mac Catalyst — they require the app to be fully active.
        EventHandler? onActivated = null;
        onActivated = (_, _) =>
        {
            window.Activated -= onActivated;

            if (options.MacShowTrayIcon)
                SetupMenuBarIcon(macOptions, options);
        };
        window.Activated += onActivated;

        if (options.MacCloseToBackground)
            SetupCloseToBackground(window);
    }

    /// <summary>
    /// An empty unified toolbar makes the title bar one row as tall as a toolbar, with the window buttons
    /// centred in it; the header bar is laid over that row (NavigationRegion). The window's own title stays
    /// for Mission Control and the Window menu, hidden in the bar.
    /// </summary>
    private static void UnifyTitleBar(UIKit.UIWindow uiWindow, IntPtr nsWindowPtr, SystemInsetsProvider provider, int attempt = 0)
    {
        // A window that opens without focus is adopted before its scene has a title bar: try again shortly, or the
        // header bar would stay under the system title bar until the window was clicked.
        if (uiWindow.WindowScene?.Titlebar is not { } titlebar)
        {
            if (attempt < 20)
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    await Task.Delay(150);
                    UnifyTitleBar(uiWindow, nsWindowPtr, provider, attempt + 1);
                });
            return;
        }
        if (titlebar.Toolbar is null)
        {
            titlebar.Toolbar = new AppKit.NSToolbar("Spine.UnifiedTitleBar");
            titlebar.ToolbarStyle = UIKit.UITitlebarToolbarStyle.UnifiedCompact;
        }
        titlebar.TitleVisibility = UIKit.UITitlebarTitleVisibility.Hidden;

        Measure();

        // The toolbar takes effect on the next layout pass: measure again once it has, and the safe area with it.
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            await Task.Delay(250);
            uiWindow.SetNeedsLayout();
            uiWindow.LayoutIfNeeded();
            provider.UpdateFromUIWindow(uiWindow);
            Measure();
        });

        // AppKit measures in its own points; a Catalyst app scaled to match iPad lays UIKit out in larger ones
        // (a 798-point window is 1037 points wide in UIKit), so the measurements are converted.
        void Measure()
        {
            var frame = AppKitObjC.CGRect_msgSend(nsWindowPtr, Selector.GetHandle("frame"));
            var layout = AppKitObjC.CGRect_msgSend(nsWindowPtr, Selector.GetHandle("contentLayoutRect"));
            if (frame.Height <= 0) return;
            var scale = (double)(uiWindow.Bounds.Height / frame.Height);
            if (frame.Height > layout.Height)
                provider.SetMacTitleBarRow((double)(frame.Height - layout.Height) * scale);

            // NSWindowZoomButton = 2; its frame is in the title bar view, which starts at the window's left edge.
            var zoom = AppKitObjC.IntPtr_msgSend_nuint(nsWindowPtr, Selector.GetHandle("standardWindowButton:"), 2);
            if (zoom != IntPtr.Zero)
            {
                var button = AppKitObjC.CGRect_msgSend(zoom, Selector.GetHandle("frame"));
                provider.SetMacWindowButtonsEnd((double)(button.X + button.Width) * scale);
            }
        }
    }

    private static void EnableFullSizeContentView(IntPtr nsWindowPtr)
    {
        try
        {
            // NSWindowStyleMask.FullSizeContentView = 1 << 15 — extends the content view to
            // fill the full NSWindow frame including the area behind the title bar.
            var mask = AppKitObjC.nuint_msgSend(nsWindowPtr, Selector.GetHandle("styleMask"));
            AppKitObjC.Void_msgSend_nuint(nsWindowPtr, Selector.GetHandle("setStyleMask:"), mask | 32768u);
            AppKitObjC.Void_msgSend_bool(nsWindowPtr, Selector.GetHandle("setTitlebarAppearsTransparent:"), true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Spine/Mac] EnableFullSizeContentView: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private void SetupMenuBarIcon(SpineOptions.MacOSPlatformOptions macOptions, SpineOptions options)
    {
        // Mirror the WeatherTwentyOne reference sample: wrap every native object via
        // Runtime.GetNSObject so the managed runtime retains them properly.
        _statusBar = Runtime.GetNSObject(Class.GetHandle("NSStatusBar"));
        if (_statusBar is null) return;

        var systemStatusBar = _statusBar.PerformSelector(new Selector("systemStatusBar"));
        if (systemStatusBar is null) return;
        _statusBar = systemStatusBar;

        _statusItem = Runtime.GetNSObject(
            AppKitObjC.IntPtr_msgSend_nfloat(_statusBar.Handle, Selector.GetHandle("statusItemWithLength:"), -1));
        if (_statusItem is null) return;

        _statusButton = Runtime.GetNSObject(
            AppKitObjC.IntPtr_msgSend(_statusItem.Handle, Selector.GetHandle("button")));
        if (_statusButton is null) return;

        SetStatusItemIcon(macOptions, options);
        SetStatusItemTooltip(macOptions, options);
        BuildStatusItemMenu(options);

        // Titles that are string keys follow the culture.
        Common.SpineStrings.Current.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(() => BuildStatusItemMenu(options));
    }

    private void SetStatusItemIcon(SpineOptions.MacOSPlatformOptions macOptions, SpineOptions options)
    {
        if (_statusButton is null) return;

        NSObject? imageObj = null;

        if (options.MacTrayIconSvg is { } trayIconSvg
                && _services.GetService<ISvgIconService>() is { } svgService)
        {
            var pdfBytes = svgService.FromEmbeddedSvg(trayIconSvg).GetMacOsPdf();
            var nsData = NSData.FromArray(pdfBytes);
            var alloc = AppKitObjC.IntPtr_msgSend(Class.GetHandle("NSImage"), Selector.GetHandle("alloc"));
            imageObj = Runtime.GetNSObject(
                AppKitObjC.IntPtr_msgSend_IntPtr(alloc, Selector.GetHandle("initWithData:"), (IntPtr)nsData.Handle));
        }
        else if (!string.IsNullOrEmpty(macOptions.TrayIconPath))
        {
            var pathStr = NSString.CreateNative(macOptions.TrayIconPath);
            var alloc = AppKitObjC.IntPtr_msgSend(Class.GetHandle("NSImage"), Selector.GetHandle("alloc"));
            imageObj = Runtime.GetNSObject(
                AppKitObjC.IntPtr_msgSend_IntPtr(alloc, Selector.GetHandle("initWithContentsOfFile:"), pathStr));
        }

        if (imageObj is not null)
        {
            _statusImage = imageObj;
            AppKitObjC.Void_msgSend_IntPtr(_statusButton.Handle, Selector.GetHandle("setImage:"), _statusImage.Handle);
            // Mark as template so macOS automatically inverts the icon for light/dark menu bar
            AppKitObjC.Void_msgSend_bool(_statusImage.Handle, Selector.GetHandle("setTemplate:"), true);
        }
    }

    private void SetStatusItemTooltip(SpineOptions.MacOSPlatformOptions macOptions, SpineOptions options)
    {
        if (_statusButton is null) return;

        var tooltipText = string.IsNullOrEmpty(options.MacTrayIconTooltip)
            ? options.AppTitle
            : options.MacTrayIconTooltip;

        if (string.IsNullOrEmpty(tooltipText)) return;

        AppKitObjC.Void_msgSend_IntPtr(
            _statusButton.Handle,
            Selector.GetHandle("setToolTip:"),
            (IntPtr)new NSString(tooltipText).Handle);
    }

    /// <summary>A menu item's image: a template, so it follows the menu's text colour, at the menu's 16 points.</summary>
    private static IntPtr MenuImage(byte[] pdf)
    {
        var alloc = AppKitObjC.IntPtr_msgSend(Class.GetHandle("NSImage"), Selector.GetHandle("alloc"));
        var image = AppKitObjC.IntPtr_msgSend_IntPtr(alloc, Selector.GetHandle("initWithData:"), (IntPtr)NSData.FromArray(pdf).Handle);
        AppKitObjC.Void_msgSend_bool(image, Selector.GetHandle("setTemplate:"), true);
        AppKitObjC.Void_msgSend_CGSize(image, Selector.GetHandle("setSize:"), new CoreGraphics.CGSize(16, 16));
        return image;
    }

    private void BuildStatusItemMenu(SpineOptions options)
    {
        if (_statusItem is null) return;

        _menuTargets.Clear();
        var menuAlloc = AppKitObjC.IntPtr_msgSend(Class.GetHandle("NSMenu"), Selector.GetHandle("alloc"));
        var menuHandle = AppKitObjC.IntPtr_msgSend(menuAlloc, Selector.GetHandle("init"));

        var shortcuts = options.Shortcuts.Items.Where(s => s.ShowInTray).ToList();

        foreach (var shortcut in shortcuts)
        {
            var id = shortcut.Id;
            var target = new SpineMenuItemTarget(() =>
            {
                FocusMacWindow();
                (_services.GetService(typeof(IShortcutHandler)) as IShortcutHandler)
                    ?.InvokeAsync(id)
                    .SafeFireAndForget();
            });
            _menuTargets.Add(target);
            var item = AppKitObjC.CreateMenuItem(shortcut.DisplayTitle, target);
            if (ShortcutIcons.ForTray(_services, shortcut) is { } icon)
                AppKitObjC.Void_msgSend_IntPtr(item, Selector.GetHandle("setImage:"), MenuImage(icon.GetMacOsPdf()));
            AppKitObjC.Void_msgSend_IntPtr(menuHandle, Selector.GetHandle("addItem:"), item);
        }

        if (shortcuts.Count > 0)
        {
            var sep = AppKitObjC.IntPtr_msgSend(Class.GetHandle("NSMenuItem"), Selector.GetHandle("separatorItem"));
            AppKitObjC.Void_msgSend_IntPtr(menuHandle, Selector.GetHandle("addItem:"), sep);
        }

        var statusItemRef = _statusItem;
        var statusBarRef = _statusBar;
        var exitTarget = new SpineMenuItemTarget(() =>
        {
            if (statusBarRef is not null && statusItemRef is not null)
                AppKitObjC.Void_msgSend_IntPtr(statusBarRef.Handle, Selector.GetHandle("removeStatusItem:"), statusItemRef.Handle);
            Application.Current?.Quit();
        });
        _menuTargets.Add(exitTarget);
        AppKitObjC.Void_msgSend_IntPtr(menuHandle, Selector.GetHandle("addItem:"),
            AppKitObjC.CreateMenuItem(Common.SpineStrings.Current["Spine.Tray.Quit"], exitTarget));

        AppKitObjC.Void_msgSend_IntPtr(_statusItem.Handle, Selector.GetHandle("setMenu:"), menuHandle);
    }

    private bool _closeToBackground;

    /// <summary>
    /// Takes over the red button so closing the window hides it instead of ending the app.
    /// </summary>
    /// <remarks>
    /// Finding the <c>NSWindow</c> was the whole of this problem. <c>NSApplication.windows</c> is
    /// empty on Mac Catalyst, <c>keyWindow</c> and <c>mainWindow</c> are nil, and neither
    /// <c>UIWindow.nsWindow</c> nor <c>UIWindowScene._nsWindowScene</c> answers its selector —
    /// UIKit owns the windows and AppKit does not know about them. But
    /// <c>NSWindowDidBecomeKeyNotification</c> is an ordinary AppKit notification and its object
    /// <em>is</em> the window. Spine already observes it to turn on fullSizeContentView; the same
    /// object is all close-to-background ever needed.
    ///
    /// The button's target and action are swapped rather than the window's delegate. On Catalyst
    /// that delegate is a UIKit object running the scene lifecycle, and replacing it would mean
    /// forwarding every selector it implements correctly or breaking the window in ways that
    /// surface far from here. The close button belongs to nobody else.
    /// </remarks>
    private void SetupCloseToBackground(Window mauiWindow)
    {
        _closeToBackground = true;

        // The window may already have been key — the notification fires before this runs when the
        // app is restored rather than launched.
        if (_nsWindow is not null)
            InterceptCloseButton(_nsWindow);

        mauiWindow.Destroying += (_, _) =>
        {
            if (_statusBar is not null && _statusItem is not null)
                AppKitObjC.Void_msgSend_IntPtr(_statusBar.Handle, Selector.GetHandle("removeStatusItem:"), _statusItem.Handle);
            _statusItem = null;
            _menuTargets.Clear();
        };
    }

    private const string InitialWindowSizeKey = "spine.mac.initial-window-size";
    private bool _initialWindowSizeDone;

    /// <summary>
    /// The window's minimum and initial size (<c>MacOS.MinWidth</c>, <c>InitialWidth</c> and the heights, or the
    /// desktop's), given in the points the app lays out in. Called every time the window is adopted: UIKit sets the
    /// AppKit minimum again, and smaller than asked for in an app scaled to match iPad, so it is put back each time.
    /// </summary>
    private void ApplyWindowSizes(IntPtr nsWindow, UIKit.UIWindow? uiWindow)
    {
        var options = _services.GetRequiredService<SpineOptions>();
        var frame = AppKitObjC.CGRect_msgSend(nsWindow, Selector.GetHandle("frame"));
        // Not laid out yet: the next notification tries again.
        if (uiWindow is null || frame.Height <= 0 || uiWindow.Bounds.Height <= 0)
            return;

        if (options.MacMinWidth > 0 || options.MacMinHeight > 0)
        {
            // An app scaled to match iPad lays UIKit out in larger points than AppKit's.
            var scale = (double)(uiWindow.Bounds.Height / frame.Height);
            var current = AppKitObjC.CGSize_msgSend(nsWindow, Selector.GetHandle("contentMinSize"));
            var min = new CoreGraphics.CGSize(
                options.MacMinWidth > 0 ? Math.Ceiling(options.MacMinWidth / scale) : current.Width,
                options.MacMinHeight > 0 ? Math.Ceiling(options.MacMinHeight / scale) : current.Height);
            if (min != current)
                AppKitObjC.Void_msgSend_CGSize(nsWindow, Selector.GetHandle("setContentMinSize:"), min);
        }

        // macOS reopens a window at the size it was closed with, so the initial size is given once: at the first
        // start, and at the first start after the option's value changed.
        if (_initialWindowSizeDone || options.MacInitialWidth is not { } width || options.MacInitialHeight is not { } height
            || width <= 0 || height <= 0)
            return;
        _initialWindowSizeDone = true;

        var wanted = $"{width}x{height}";
        if (Preferences.Default.Get(InitialWindowSizeKey, string.Empty) == wanted)
            return;
        Preferences.Default.Set(InitialWindowSizeKey, wanted);

        // UIKit places the scene's window once more right after it first comes on screen, and a size given before
        // that is lost: it is given a moment later, and once more if UIKit was later still.
        void Resize()
        {
            var now = AppKitObjC.CGRect_msgSend(nsWindow, Selector.GetHandle("frame"));
            if (now.Height <= 0 || uiWindow.Bounds.Height <= 0) return;
            var scale = (double)(uiWindow.Bounds.Height / now.Height);
            var screen = AppKitObjC.IntPtr_msgSend(nsWindow, Selector.GetHandle("screen"));
            var visible = screen == IntPtr.Zero ? now : AppKitObjC.CGRect_msgSend(screen, Selector.GetHandle("visibleFrame"));
            var w = Math.Min(Math.Round(width / scale), (double)visible.Width);
            var h = Math.Min(Math.Round(height / scale), (double)visible.Height);
            if (Math.Abs((double)now.Width - w) < 1 && Math.Abs((double)now.Height - h) < 1) return;
            // AppKit's origin is the bottom left: keep the top edge where it is, and the window on its screen.
            var x = Math.Clamp((double)now.X, (double)visible.X, (double)(visible.X + visible.Width) - w);
            var y = Math.Clamp((double)(now.Y + now.Height) - h, (double)visible.Y, (double)(visible.Y + visible.Height) - h);
            AppKitObjC.Void_msgSend_CGRect_bool_bool(nsWindow, Selector.GetHandle("setFrame:display:animate:"),
                new CoreGraphics.CGRect(x, y, w, h), true, false);
        }
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(300), Resize);
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(1000), Resize);
    }

    private void AdoptNSWindow(NSObject nsWindow)
    {
        var first = _nsWindow is null;
        _nsWindow = nsWindow;

        // The window is on screen: in the Dock and Cmd+Tab while it is (MacOS.InDockWhileOpen).
        if (first)
            SetInDock(true);

        if (_closeToBackground)
            InterceptCloseButton(nsWindow);
    }

    /// <summary>NSWindowButton.CloseButton. AppKit's enum, absent from the Catalyst bindings.</summary>
    private const nuint CloseButton = 0;

    private void InterceptCloseButton(NSObject nsWindow)
    {
        // Once is enough: the notification fires on every activation, and re-targeting the same
        // button each time would leak a target per focus.
        if (_closeTarget is not null)
            return;

        var button = AppKitObjC.IntPtr_msgSend_nuint(
            nsWindow.Handle, Selector.GetHandle("standardWindowButton:"), CloseButton);

        if (button == IntPtr.Zero)
            return;

        var window = nsWindow;
        _closeTarget = new SpineMenuItemTarget(() => HideMacWindow(window));

        AppKitObjC.Void_msgSend_IntPtr(button, Selector.GetHandle("setTarget:"), _closeTarget.Handle);
        AppKitObjC.Void_msgSend_IntPtr(button, Selector.GetHandle("setAction:"), Selector.GetHandle("invoke:"));
    }

    private void HideMacWindow(NSObject nsWindow) =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            AppKitObjC.Void_msgSend_IntPtr(nsWindow.Handle, Selector.GetHandle("orderOut:"), IntPtr.Zero);
            SetInDock(false);
        });

    /// <summary>
    /// NSApplicationActivationPolicyRegular (0) while the window is open, Accessory (1) when it is hidden: the Dock
    /// icon and the place in Cmd+Tab follow the window. Only with <c>MacOS.InDockWhileOpen</c>.
    /// </summary>
    private void SetInDock(bool inDock)
    {
        if (!_services.GetRequiredService<SpineOptions>().MacOS.InDockWhileOpen)
            return;
        var sharedApp = AppKitObjC.IntPtr_msgSend(Class.GetHandle("NSApplication"), Selector.GetHandle("sharedApplication"));
        AppKitObjC.Void_msgSend_nuint(sharedApp, Selector.GetHandle("setActivationPolicy:"), inDock ? 0u : 1u);
    }

    private void FocusMacWindow()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            // Ordering the window back in is what makes the tray icon a way home once the red
            // button has hidden it; activating alone would raise an app with nothing on screen.
            if (_nsWindow is { } nsWindow)
            {
                AppKitObjC.Void_msgSend_IntPtr(
                    nsWindow.Handle, Selector.GetHandle("makeKeyAndOrderFront:"), IntPtr.Zero);
            }
            SetInDock(true);

            var sharedApp = AppKitObjC.IntPtr_msgSend(
                Class.GetHandle("NSApplication"), Selector.GetHandle("sharedApplication"));
            AppKitObjC.Void_msgSend_bool(sharedApp, Selector.GetHandle("activateIgnoringOtherApps:"), true);
        });
    }

    /// <summary>
    /// Registered as NSMenuItem target. Wraps a C# Action for the Objective-C target/action mechanism.
    /// </summary>
    [Register("SpineMenuItemTarget")]
    internal sealed class SpineMenuItemTarget : NSObject
    {
        private readonly Action _action;

        public SpineMenuItemTarget(Action action) => _action = action;

        [Export("invoke:")]
        public void Invoke(NSObject sender) => _action();
    }
}

/// <summary>
/// Objective-C message-send helpers for AppKit APIs not in Mac Catalyst managed bindings.
/// Naming mirrors the WeatherTwentyOne reference sample for clarity.
/// DllImport cannot be placed inside generic types, so this lives at the namespace level.
/// </summary>
internal static class AppKitObjC
{
    private const string Lib = "/usr/lib/libobjc.dylib";

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr IntPtr_msgSend(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr IntPtr_msgSend(NativeHandle receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr IntPtr_msgSend_IntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr IntPtr_msgSend_nfloat(IntPtr receiver, IntPtr selector, nfloat arg1);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr IntPtr_msgSend_nuint(IntPtr receiver, IntPtr selector, nuint arg1);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern void Void_msgSend_IntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern void Void_msgSend_bool(IntPtr receiver, IntPtr selector, bool arg1);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern void Void_msgSend_CGSize(IntPtr receiver, IntPtr selector, CoreGraphics.CGSize arg1);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern CoreGraphics.CGSize CGSize_msgSend(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern nuint nuint_msgSend(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern void Void_msgSend_nuint(IntPtr receiver, IntPtr selector, nuint arg1);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern CoreGraphics.CGRect CGRect_msgSend(IntPtr receiver, IntPtr selector);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern IntPtr IntPtr_msgSend_CGRect(IntPtr receiver, IntPtr selector, CoreGraphics.CGRect arg1);

    [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
    public static extern void Void_msgSend_CGRect_bool_bool(IntPtr receiver, IntPtr selector, CoreGraphics.CGRect arg1, bool arg2, bool arg3);

    [DllImport(Lib, EntryPoint = "objc_msgSend")]
    public static extern void Void_msgSend_IntPtr_nint_IntPtr(IntPtr receiver, IntPtr selector, IntPtr arg1, nint arg2, IntPtr arg3);

    /// <summary>The window Catalyst hosts a scene in (<c>UINSWindow</c>), as opposed to menus and the status item.</summary>
    public static bool IsSceneWindow(IntPtr win) =>
        NSString.FromHandle(IntPtr_msgSend(win, Selector.GetHandle("className"))) == "UINSWindow";

    public static IntPtr CreateMenuItem(string title, NSObject target)
    {
        var alloc = IntPtr_msgSend(Class.GetHandle("NSMenuItem"), Selector.GetHandle("alloc"));
        var item = IntPtr_msgSend(alloc, Selector.GetHandle("init"));
        Void_msgSend_IntPtr(item, Selector.GetHandle("setTitle:"), (IntPtr)new NSString(title).Handle);
        Void_msgSend_IntPtr(item, Selector.GetHandle("setAction:"), (IntPtr)Selector.GetHandle("invoke:"));
        Void_msgSend_IntPtr(item, Selector.GetHandle("setTarget:"), (IntPtr)target.Handle);
        return item;
    }
}
