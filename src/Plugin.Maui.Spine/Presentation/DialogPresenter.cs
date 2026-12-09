using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// Shows the alert, the confirmation and the prompt of <see cref="INavigationService"/> the platform's way.
/// </summary>
internal static partial class DialogPresenter
{
    static string Ok(string? text) => text ?? SpineStrings.Current["Spine.Dialog.Ok"];

    static string Cancel(string? text) => text ?? SpineStrings.Current["Spine.Header.Cancel"];

#if !(IOS || MACCATALYST)
    public static Task AlertAsync(string title, string? message, string? closeText) =>
        Host().DisplayAlertAsync(title, message ?? string.Empty, Ok(closeText));

    public static Task<bool> ConfirmAsync(string title, string? message, string? confirmText, string? cancelText, bool isDestructive) =>
        Host().DisplayAlertAsync(title, message ?? string.Empty, Ok(confirmText), Cancel(cancelText));

    public static async Task<string?> PromptAsync(Prompt prompt) =>
        await Host().DisplayPromptAsync(
            prompt.Title,
            prompt.Message ?? string.Empty,
            Ok(prompt.ConfirmText),
            Cancel(prompt.CancelText),
            prompt.Placeholder,
            prompt.MaxLength,
            prompt.Keyboard,
            prompt.Text ?? string.Empty);

    static Page Host() =>
        Application.Current?.Windows.FirstOrDefault()?.Page
        ?? throw new InvalidOperationException("The dialog found no window to show itself in.");
#endif
}
