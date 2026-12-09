namespace Plugin.Maui.Spine.Core;

/// <summary>
/// A question with one line of text to fill in, shown with <see cref="INavigationService.ShowPromptAsync"/>
/// as the platform's own dialog.
/// </summary>
/// <example>
/// <code>
/// var name = await _navigation.ShowPromptAsync(new Prompt("Rename")
/// {
///     Text = room.Name,
///     Placeholder = "Name",
///     MaxLength = 40,
/// });
/// if (name is not null)
///     room.Name = name;
/// </code>
/// </example>
public sealed class Prompt
{
    /// <summary>A prompt titled <paramref name="title"/>, with an optional <paramref name="message"/> under it.</summary>
    public Prompt(string title, string? message = null)
    {
        Title = title;
        Message = message;
    }

    /// <summary>The line above the field.</summary>
    public string Title { get; set; }

    /// <summary>A smaller line under the title, or <see langword="null"/> for none.</summary>
    public string? Message { get; set; }

    /// <summary>What the field holds when the dialog opens.</summary>
    public string? Text { get; set; }

    /// <summary>The field's placeholder, shown while it is empty.</summary>
    public string? Placeholder { get; set; }

    /// <summary>The longest text the field takes, or -1 for no limit.</summary>
    public int MaxLength { get; set; } = -1;

    /// <summary>The keyboard for the field; <see langword="null"/> is the default one.</summary>
    public Keyboard? Keyboard { get; set; }

    /// <summary>The confirming button's text; <see langword="null"/> is the localised <c>Spine.Dialog.Ok</c>.</summary>
    public string? ConfirmText { get; set; }

    /// <summary>The cancelling button's text; <see langword="null"/> is the localised <c>Spine.Header.Cancel</c>.</summary>
    public string? CancelText { get; set; }
}
