namespace Plugin.Maui.Spine.Core;

/// <summary>
/// One <see cref="ViewModelBase"/> poll: its work, when it runs again, and the loop currently running it.
/// <see cref="Start"/> runs the work at once and then on every interval or clock boundary; <see cref="Stop"/> ends
/// the loop, and a later <see cref="Start"/> begins again with a run.
/// </summary>
internal sealed class PollLoop
{
    private readonly TimeSpan _interval;
    private readonly ClockBoundary? _boundary;
    private readonly TimeProvider _time;
    private readonly Func<CancellationToken, Task> _work;
    private CancellationTokenSource? _running;

    public PollLoop(TimeSpan interval, Func<CancellationToken, Task> work, TimeProvider? time = null)
    {
        _interval = interval;
        _work = work;
        _time = time ?? TimeProvider.System;
    }

    public PollLoop(ClockBoundary boundary, Func<CancellationToken, Task> work, TimeProvider? time = null)
    {
        _boundary = boundary;
        _work = work;
        _time = time ?? TimeProvider.System;
    }

    public void Start()
    {
        Stop();
        var cts = _running = new CancellationTokenSource();
        _ = RunAsync(cts.Token);
    }

    public void Stop()
    {
        _running?.Cancel();
        _running?.Dispose();
        _running = null;
    }

    // Awaited on the caller's context: started on the UI thread, the work runs there and can set a bound property.
    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            if (_boundary is { } boundary)
            {
                await StepAsync(ct);

                while (true)
                {
                    await ClockBoundaries.WaitForNextAsync(boundary, _time, ct);
                    await StepAsync(ct);
                }
            }

            using var timer = new PeriodicTimer(_interval, _time);
            await StepAsync(ct);

            while (await timer.WaitForNextTickAsync(ct))
                await StepAsync(ct);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task StepAsync(CancellationToken ct)
    {
        try
        {
            await _work(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception e)
        {
            System.Diagnostics.Debug.WriteLine($"[Spine] Poll failed: {e}");
        }
    }
}
