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
}

/// <summary>One key going down or up, as <see cref="SpinePage{TViewModel}.OnKey"/> gets it.</summary>
/// <param name="Key">Which key.</param>
/// <param name="IsDown"><see langword="true"/> when the key went down (and for every repeat while it is held), <see langword="false"/> when it came up.</param>
/// <param name="RepeatCount">0 for the first press, counting up while the key is held.</param>
/// <param name="PlatformKeyCode">The platform's own code for the key (Android's <c>Keycode</c>), for a key <see cref="SpineKey"/> has no name for.</param>
public readonly record struct KeyPress(SpineKey Key, bool IsDown, int RepeatCount, int PlatformKeyCode)
{
    /// <summary>Whether this is a repeat of a key that is held down.</summary>
    public bool IsRepeat => RepeatCount > 0;
}
