namespace Plugin.Maui.Spine.Controls;

/// <summary>Raised by a <see cref="Calendar"/> when the user taps a day.</summary>
/// <param name="date">The day that was tapped.</param>
public sealed class DayTappedEventArgs(DateTime date) : EventArgs
{
    /// <summary>The day that was tapped, which is the selected one by now.</summary>
    public DateTime Date { get; } = date;
}
