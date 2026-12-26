using CommunityToolkit.Mvvm.Messaging;
using Plugin.Maui.Spine.Core;
using Plugin.Maui.Spine.Sheets;

namespace Plugin.Maui.Spine.Presentation;

/// <summary>
/// Shared bottom-sheet presentation logic for both hosts: registers the
/// <see cref="ShowBottomSheetMessage"/> handler, tracks whether a sheet is active, and presents
/// the sheet region natively over the host page. Only the host currently installed in
/// <see cref="SpineHostProvider"/> responds, so a swapped-out host never presents.
/// </summary>
internal sealed class BottomSheetCoordinator : IDisposable
{
    private readonly ISpineHost _host;
    private readonly NavigationRegion _sheetRegion;
    private readonly SpineHostProvider _hostProvider;

    /// <summary>Whether a bottom sheet is currently presented.</summary>
    public bool IsSheetActive
    {
        get;
        private set
        {
            if (field == value)
                return;

            field = value;
            IsSheetActiveChanged?.Invoke();
        }
    }

    /// <summary>Raised when a sheet opens or closes over this coordinator's host; the host raises its <see cref="ISpineHost.ActiveRegionChanged"/> from it.</summary>
    public event Action? IsSheetActiveChanged;

    private TaskCompletionSource? _closed;

    /// <summary>Completes once no sheet is presented: at once when none is, else when the open one has gone.</summary>
    public Task WhenClosed => _closed?.Task ?? Task.CompletedTask;

    /// <summary>Backdrop material applied to the sheet surface on Windows.</summary>
    public WindowBackdrop SheetBackdrop { get; set; }

    public BottomSheetCoordinator(ISpineHost host, NavigationRegion sheetRegion, SpineHostProvider hostProvider)
    {
        _host = host;
        _sheetRegion = sheetRegion;
        _hostProvider = hostProvider;

        WeakReferenceMessenger.Default.Register(
            this,
            (MessageHandler<object, ShowBottomSheetMessage>)(async (recipient, message) =>
            {
                if (!ReferenceEquals(_hostProvider.Current, _host))
                    return;

                IsSheetActive = true;
                var closed = _closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

                if (_sheetRegion.BindingContext is not NavigationRegionViewModel vm)
                    return;

                if (message.Content is null)
                    return;

                await vm.ResetAsync(message.Content);

#if WINDOWS || ANDROID || IOS || MACCATALYST
                using var fit = message.AllowedDetents.Any(d => d.IsFitContent) ? new SheetFit(_sheetRegion) : null;

                var bottomSheetTask = _host.HostPage.DisplayBottomSheet(
                    () => _sheetRegion,
                    (b) =>
                    {
                        foreach (var detent in message.AllowedDetents)
                            b.AddDetent(detent);
                        b.SetSelectedDetent(message.SelectedDetent);
                        b.SetBackgroundPageOverlay(message.BackgroundPageOverlay);
                        b.SetSheetBackdrop(SheetBackdrop);

                        if (fit is not null)
                        {
                            b.FitHeight = () => fit.Height;
                            b.RefreshFit = fit.Invalidate;
                            fit.Changed += b.RaiseFitHeightChanged;
                        }
                    });

                message.Reply(bottomSheetTask);

                await bottomSheetTask;
                IsSheetActive = false;

                // However the sheet went (its close button, a swipe, a tap outside, a call), its page is told. The
                // keyboard went with the sheet, and the page's search ends with its disappearing.
                vm.SendSheetClosed();

                // Not when the next sheet is already on its way in: the region then holds its page.
                if (ReferenceEquals(closed, _closed))
                    vm.Empty();

                closed.TrySetResult();
#else
                await Task.CompletedTask;
#endif
            }));
    }

    /// <inheritdoc/>
    public void Dispose() => WeakReferenceMessenger.Default.UnregisterAll(this);
}
