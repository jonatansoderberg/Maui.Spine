namespace Plugin.Maui.Spine.Core;

/// <summary>
/// What a button is on its page. Each role has a <c>Button</c> style (<see cref="SpineStyles.Button"/>) on
/// the app's accent, with the platform's height, corners and text size.
/// </summary>
public enum SpineButtonRole
{
    /// <summary>The one thing the page is for: filled with the accent. One per view.</summary>
    Primary,

    /// <summary>Another thing to do: a neutral fill and the main text colour.</summary>
    Secondary,

    /// <summary>A next step that is not the main one: a tint of the accent, with the text in the accent.</summary>
    Tonal,

    /// <summary>The least weight: text in the accent and no background.</summary>
    Plain,

    /// <summary>What deletes or cannot be undone: the neutral fill with the text in the destructive red.</summary>
    Destructive,
}
