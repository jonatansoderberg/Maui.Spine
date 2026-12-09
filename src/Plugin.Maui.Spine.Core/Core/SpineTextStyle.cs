namespace Plugin.Maui.Spine.Core;

/// <summary>
/// The steps of Spine's type scale, named by what the text is. Each has the platform's size and weight
/// (<see cref="SpineMetrics.FontSize"/>) and a <c>Label</c> style (<see cref="SpineStyles.Label"/>).
/// </summary>
public enum SpineTextStyle
{
    /// <summary>The heading of a page's content or of a card.</summary>
    Title,

    /// <summary>A line that names what follows, in the body's size and bold.</summary>
    Headline,

    /// <summary>What is read: the size of a row's title and of running text.</summary>
    Body,

    /// <summary>A step under the body, for a second line that still should be easy to read.</summary>
    Subheadline,

    /// <summary>The size of a row's detail line and of a section's footer.</summary>
    Footnote,

    /// <summary>The smallest text: a label under a figure, a time stamp.</summary>
    Caption,
}
