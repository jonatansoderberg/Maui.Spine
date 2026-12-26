using Plugin.Maui.Spine.Core;

namespace Plugin.Maui.Spine.Extensions;

/// <summary>
/// Lets the movement of a press be played to its end before the page it leads to is built. Off until the app sets
/// <see cref="SpinePressOptions.FinishBeforeNavigation"/>.
/// </summary>
/// <remarks>
/// A page is built on the thread that draws an app's own animations, so a button that springs back stands still
/// half-way for as long as the next page takes to build. With the option on, every navigation through
/// <see cref="INavigationService"/> first waits for the presses that are playing: the highlight of a
/// <see cref="Tap.CommandProperty"/>, and what the app has told of with <see cref="Track"/>. Nothing playing, nothing
/// waited for. No press runs on the way, so a second tap does not open a second page. Under Reduce Motion nothing waits.
/// </remarks>
/// <example>
/// <code>
/// builder.UseSpine(options => options.Press.FinishBeforeNavigation = true);
///
/// // in a control with a press of its own
/// PressMotion.Track(plate.ScaleToAsync(1, 160, Easing.SpringOut));
/// </code>
/// </example>
public static class PressMotion
{
    /// <summary>The last picture of the press gets to the screen before the page's work begins.</summary>
    static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    static readonly List<Task> Playing = [];
    static int _waiting;

    internal static SpinePressOptions Options { get; set; } = new();

    /// <summary>
    /// Whether a navigation is waiting for a press to finish right now. A control with a touch handling of its own
    /// leaves a new press alone meanwhile, as <see cref="Tap"/> does.
    /// </summary>
    public static bool IsLeaving => Volatile.Read(ref _waiting) > 0;

    /// <summary>
    /// Tells of a movement that belongs to a press: <paramref name="animation"/> is done when it has come to rest.
    /// Call it before the command runs. It costs nothing while the option is off.
    /// </summary>
    public static void Track(Task animation)
    {
        ArgumentNullException.ThrowIfNull(animation);

        if (!Options.FinishBeforeNavigation || animation.IsCompleted)
            return;

        lock (Playing)
        {
            Playing.RemoveAll(static task => task.IsCompleted);
            Playing.Add(animation);
        }
    }

    /// <summary>Waits for the presses that are playing, for as long as the options allow.</summary>
    internal static async Task FinishAsync()
    {
        if (!Options.FinishBeforeNavigation)
            return;

        Task[] playing;
        lock (Playing)
        {
            Playing.RemoveAll(static task => task.IsCompleted);
            playing = [.. Playing];
        }

        if (playing.Length == 0 || ReducedMotion.IsOn)
            return;

        Interlocked.Increment(ref _waiting);
        try
        {
            await Task.WhenAny(Task.WhenAll(playing), Task.Delay(Options.MaximumDelay));
            await Task.Delay(Frame);
        }
        finally
        {
            Interlocked.Decrement(ref _waiting);
        }
    }
}
