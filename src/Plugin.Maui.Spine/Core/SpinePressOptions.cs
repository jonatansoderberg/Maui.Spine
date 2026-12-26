namespace Plugin.Maui.Spine.Core;

/// <summary>What a press does on its way to another page, exposed as <see cref="SpineOptions.Press"/>.</summary>
/// <example>
/// <code>
/// builder.UseSpine(options => options.Press.FinishBeforeNavigation = true);
/// </code>
/// </example>
public sealed class SpinePressOptions
{
    /// <summary>
    /// Whether a press is played to its end before the page it leads to is built, instead of standing still while it
    /// is. The page comes a tenth of a second or two later. Default <see langword="false"/>. See
    /// <see cref="Extensions.PressMotion"/>.
    /// </summary>
    public bool FinishBeforeNavigation { get; set; }

    /// <summary>The longest a press holds up a page, whatever still moves. Default a quarter of a second.</summary>
    public TimeSpan MaximumDelay { get; set; } = TimeSpan.FromMilliseconds(250);
}
