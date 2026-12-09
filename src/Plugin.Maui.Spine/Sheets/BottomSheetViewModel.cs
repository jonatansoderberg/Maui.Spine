namespace Plugin.Maui.Spine.Sheets;

/// <summary>
/// A synchronization helper that allows async code to wait until a user interaction completes.
/// </summary>
internal partial class AwaitUserInteraction
{
    private bool _result = false;

    /// <summary>The result set by <see cref="Release"/>. <see langword="false"/> until released.</summary>
    public bool Result => _result;

    private readonly ManualResetEventSlim _resetEvent = new(false);

    /// <summary>Releases the waiting task and stores <paramref name="result"/>.</summary>
    /// <param name="result">The value to expose via <see cref="Result"/>.</param>
    public void Release(bool result = false)
    {
        _result = result;
        _resetEvent.Set();
    }

    /// <summary>Asynchronously waits until <see cref="Release"/> is called.</summary>
    public async Task WaitForUserInteraction()
    {
        await new TaskFactory().StartNew(() =>
        {
            _resetEvent.Wait();
        });
    }
}
