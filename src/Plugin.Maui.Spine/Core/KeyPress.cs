namespace Plugin.Maui.Spine.Core;

/// <summary>The keys of a remote or a keyboard a page is told about in <see cref="SpinePage{TViewModel}.OnKey"/>.</summary>
public enum SpineKey
{
    /// <summary>A key with no name here; <see cref="KeyPress.PlatformKeyCode"/> says which.</summary>
    Other,

    /// <summary>The D-pad's or the keyboard's up arrow.</summary>
    Up,

    /// <summary>The D-pad's or the keyboard's down arrow.</summary>
    Down,

    /// <summary>The D-pad's or the keyboard's left arrow.</summary>
    Left,

    /// <summary>The D-pad's or the keyboard's right arrow.</summary>
    Right,

    /// <summary>The remote's OK, a game pad's A or the keyboard's Enter.</summary>
    Select,

    /// <summary>The keyboard's space bar.</summary>
    Space,

    /// <summary>The keyboard's Tab.</summary>
    Tab,

    /// <summary>The keyboard's Escape.</summary>
    Escape,

    /// <summary>The remote's or the keyboard's menu key.</summary>
    Menu,

    /// <summary>Play, pause or the key that does both.</summary>
    PlayPause,

    /// <summary>Rewind.</summary>
    Rewind,

    /// <summary>Fast forward.</summary>
    FastForward,

    /// <summary>The keyboard's Page Up.</summary>
    PageUp,

    /// <summary>The keyboard's Page Down.</summary>
    PageDown,

    /// <summary>The keyboard's Home.</summary>
    Home,

    /// <summary>The keyboard's End.</summary>
    End,
}

/// <summary>One key going down or up, as <see cref="SpinePage{TViewModel}.OnKey"/> gets it.</summary>
/// <param name="Key">Which key.</param>
/// <param name="IsDown"><see langword="true"/> when the key went down (and for every repeat while it is held), <see langword="false"/> when it came up.</param>
/// <param name="RepeatCount">0 for the first press, counting up while the key is held.</param>
/// <param name="PlatformKeyCode">The platform's own code for the key (Android's <c>Keycode</c>, Apple's <c>UIKeyboardHidUsage</c>), for a key <see cref="SpineKey"/> has no name for.</param>
public readonly record struct KeyPress(SpineKey Key, bool IsDown, int RepeatCount, int PlatformKeyCode)
{
    /// <summary>
    /// Whether the platform tells pages about keys at all: Android, iOS and Mac Catalyst. It does not say that a
    /// keyboard is connected.
    /// </summary>
    public static bool IsSupported =>
#if ANDROID || IOS || MACCATALYST
        true;
#else
        false;
#endif

    /// <summary>
    /// What the key types with the keyboard's own layout (<c>"r"</c>, <c>"R"</c> with Shift, <c>"å"</c>), or
    /// <see langword="null"/> for a key that types nothing: an arrow, Enter, Escape.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>Whether this is a repeat of a key that is held down.</summary>
    public bool IsRepeat => RepeatCount > 0;
}
