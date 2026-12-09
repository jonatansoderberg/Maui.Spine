#if IOS || MACCATALYST
using System.Runtime.InteropServices;
using ObjCRuntime;
using UIKit;

namespace Plugin.Maui.Spine.Core;

/// <summary>
/// Walks up the native view tree without <see cref="UIView.Superview"/>. That getter makes a managed object
/// for a superview that has none, and throws when its type cannot be made from a handle: a MAUI platform view
/// such as <c>MauiSwipeView</c> whose managed object was collected while the native view stayed in the
/// hierarchy. Thrown from a gesture, that took the app down.
/// </summary>
internal static class NativeViews
{
    static readonly IntPtr SuperviewSelector = Selector.GetHandle("superview");
    static readonly IntPtr ViewSelector = Selector.GetHandle("view");

    [DllImport(Constants.ObjectiveCLibrary, EntryPoint = "objc_msgSend")]
    static extern IntPtr IntPtr_objc_msgSend(IntPtr receiver, IntPtr selector);

    /// <summary>
    /// The view's superviews, nearest first, one per level: <see langword="null"/> for a level whose managed
    /// object cannot be had, so the walk goes on past it and depths stay right.
    /// </summary>
    public static IEnumerable<UIView?> Ancestors(this UIView view)
    {
        for (var handle = IntPtr_objc_msgSend(view.Handle, SuperviewSelector); handle != IntPtr.Zero; handle = IntPtr_objc_msgSend(handle, SuperviewSelector))
            yield return Wrap(handle);
    }

    /// <summary>The superview, or <see langword="null"/> when there is none or its managed object cannot be had.</summary>
    public static UIView? SuperviewOrNull(this UIView view)
    {
        var handle = IntPtr_objc_msgSend(view.Handle, SuperviewSelector);
        return handle == IntPtr.Zero ? null : Wrap(handle);
    }

    /// <summary>The view the touch is in, or <see langword="null"/> when its managed object cannot be had.</summary>
    public static UIView? ViewOrNull(this UITouch touch)
    {
        var handle = IntPtr_objc_msgSend(touch.Handle, ViewSelector);
        return handle == IntPtr.Zero ? null : Wrap(handle);
    }

    static UIView? Wrap(IntPtr handle)
    {
        if (Runtime.TryGetNSObject(handle) is { } existing)
            return existing as UIView;

        try
        {
            return Runtime.GetNSObject<UIView>(handle);
        }
        catch (RuntimeException)
        {
            return null;
        }
    }
}
#endif
