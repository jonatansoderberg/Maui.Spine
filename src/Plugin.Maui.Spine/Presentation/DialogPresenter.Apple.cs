#if IOS || MACCATALYST
using Microsoft.Maui.Platform;
using Plugin.Maui.Spine.Core;
using UIKit;

namespace Plugin.Maui.Spine.Presentation;

/// <remarks>
/// A <c>UIAlertController</c> of its own rather than the page's <c>DisplayAlertAsync</c>: the
/// confirming button can be destructive, the alert follows the app's own Light or Dark, and it is
/// presented from whatever is on top, a sheet included.
/// </remarks>
internal static partial class DialogPresenter
{
    public static Task AlertAsync(string title, string? message, string? closeText)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var alert = Create(title, message);

        alert.AddAction(UIAlertAction.Create(Ok(closeText), UIAlertActionStyle.Default, _ => done.TrySetResult()));

        Present(alert, () => done.TrySetResult());
        return done.Task;
    }

    public static Task<bool> ConfirmAsync(string title, string? message, string? confirmText, string? cancelText, bool isDestructive)
    {
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var alert = Create(title, message);

        var confirm = UIAlertAction.Create(
            Ok(confirmText),
            isDestructive ? UIAlertActionStyle.Destructive : UIAlertActionStyle.Default,
            _ => done.TrySetResult(true));

        alert.AddAction(UIAlertAction.Create(Cancel(cancelText), UIAlertActionStyle.Cancel, _ => done.TrySetResult(false)));
        alert.AddAction(confirm);

        // Return confirms, except when that removes something.
        if (!isDestructive)
            alert.PreferredAction = confirm;

        Present(alert, () => done.TrySetResult(false));
        return done.Task;
    }

    public static Task<string?> PromptAsync(Prompt prompt)
    {
        var done = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var alert = Create(prompt.Title, prompt.Message);
        UITextField? field = null;

        alert.AddTextField(text =>
        {
            field = text;
            text.Text = prompt.Text;
            text.Placeholder = prompt.Placeholder;
            text.ClearButtonMode = UITextFieldViewMode.WhileEditing;

            if (prompt.Keyboard is { } keyboard)
                text.ApplyKeyboard(keyboard);

            if (prompt.MaxLength >= 0)
                text.ShouldChangeCharacters = (input, range, replacement) =>
                    (input.Text?.Length ?? 0) + replacement.Length - range.Length <= prompt.MaxLength;
        });

        var confirm = UIAlertAction.Create(Ok(prompt.ConfirmText), UIAlertActionStyle.Default, _ => done.TrySetResult(field?.Text ?? string.Empty));

        alert.AddAction(UIAlertAction.Create(Cancel(prompt.CancelText), UIAlertActionStyle.Cancel, _ => done.TrySetResult(null)));
        alert.AddAction(confirm);
        alert.PreferredAction = confirm;

        Present(alert, () => done.TrySetResult(null));
        return done.Task;
    }

    static UIAlertController Create(string title, string? message)
    {
        var alert = UIAlertController.Create(title, string.IsNullOrEmpty(message) ? null : message, UIAlertControllerStyle.Alert);
        alert.OverrideUserInterfaceStyle = ActionSheetPresenter.AppStyle;
        return alert;
    }

    /// <param name="alert">The alert to show.</param>
    /// <param name="gone">Runs when the alert leaves the window without a button having been pressed.</param>
    static void Present(UIAlertController alert, Action gone)
    {
        if (Platform.GetCurrentUIViewController() is not { } presenter)
            throw new InvalidOperationException("The dialog found no view controller to present itself from.");

        alert.View?.AddSubview(new ActionSheetPresenter.GoneWatcher(gone) { Hidden = true });

        // A sheet on its way out cannot present anything, and what it would have presented never
        // shows: the page under it presents instead, once the sheet is gone.
        if (presenter.IsBeingDismissed && presenter.PresentingViewController is { } below)
        {
            if (presenter.GetTransitionCoordinator() is { } transition)
                transition.AnimateAlongsideTransition(_ => { }, _ => below.PresentViewController(alert, true, null));
            else
                below.PresentViewController(alert, true, null);

            return;
        }

        presenter.PresentViewController(alert, true, null);
    }
}
#endif
