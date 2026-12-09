namespace Plugin.Maui.Spine.Controls;

/// <summary>Raised by a <see cref="Calendar"/> when its selected date changes.</summary>
/// <param name="oldDate">The date selected before; <see cref="DateTime.MinValue"/> for none.</param>
/// <param name="newDate">The date selected now; <see cref="DateTime.MinValue"/> for none.</param>
/// <param name="isUserInitiated">Whether the user picked the day in the calendar.</param>
public sealed class DateSelectedEventArgs(DateTime oldDate, DateTime newDate, bool isUserInitiated) : EventArgs
{
    /// <summary>The date selected before; <see cref="DateTime.MinValue"/> for none.</summary>
    public DateTime OldDate { get; } = oldDate;

    /// <summary>The date selected now; <see cref="DateTime.MinValue"/> for none.</summary>
    public DateTime NewDate { get; } = newDate;

    /// <summary>
    /// <see langword="true"/> when the user picked the day in the calendar; <see langword="false"/> when a
    /// binding or code set the date.
    /// </summary>
    public bool IsUserInitiated { get; } = isUserInitiated;
}
