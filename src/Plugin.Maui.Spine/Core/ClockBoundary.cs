namespace Plugin.Maui.Spine.Core;

/// <summary>A point on the local clock that a <see cref="ViewModelBase"/> poll waits for.</summary>
public enum ClockBoundary
{
    /// <summary>Each new second.</summary>
    Second,

    /// <summary>Each new minute: what a clock without seconds, or a "3 min ago" label, needs.</summary>
    Minute,

    /// <summary>Each new hour.</summary>
    Hour,

    /// <summary>Each local midnight: what "today" and "tomorrow" need.</summary>
    Day,
}

/// <summary>When the local clock next passes a <see cref="ClockBoundary"/>, and the wait for it.</summary>
internal static class ClockBoundaries
{
    // A long wait is taken in pieces, so a clock set by hand or a new time zone is seen within a minute.
    private static readonly TimeSpan _longestWait = TimeSpan.FromMinutes(1);

    /// <summary>The first instant after <paramref name="now"/> at which the clock of <paramref name="zone"/> passes the boundary.</summary>
    public static DateTimeOffset Next(DateTimeOffset now, ClockBoundary boundary, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(now, zone);

        if (boundary == ClockBoundary.Day)
            return Midnight(local.Date.AddDays(1), zone);

        var unit = boundary switch
        {
            ClockBoundary.Second => TimeSpan.TicksPerSecond,
            ClockBoundary.Minute => TimeSpan.TicksPerMinute,
            _ => TimeSpan.TicksPerHour,
        };

        return now.AddTicks(unit - local.Ticks % unit).ToUniversalTime();
    }

    /// <summary>Completes when the clock has passed the next boundary.</summary>
    public static async Task WaitForNextAsync(ClockBoundary boundary, TimeProvider time, CancellationToken ct)
    {
        var target = Next(time.GetUtcNow(), boundary, time.LocalTimeZone);

        while (true)
        {
            var now = time.GetUtcNow();
            if (now >= target)
                return;

            // A clock moved back or a zone further west only brings the boundary closer, never past the one waited for.
            var next = Next(now, boundary, time.LocalTimeZone);
            if (next < target)
                target = next;

            var wait = target - now;
            await Task.Delay(wait < _longestWait ? wait : _longestWait, time, ct);
        }
    }

    // The day starts at 00:00, or at the first time that exists when a zone's daylight saving skips midnight; of a
    // midnight that comes twice, the first one.
    private static DateTimeOffset Midnight(DateTime date, TimeZoneInfo zone)
    {
        var start = DateTime.SpecifyKind(date, DateTimeKind.Unspecified);

        while (zone.IsInvalidTime(start))
            start = start.AddMinutes(15);

        var offset = zone.IsAmbiguousTime(start) ? zone.GetAmbiguousTimeOffsets(start).Max() : zone.GetUtcOffset(start);
        return new DateTimeOffset(start, offset).ToUniversalTime();
    }
}
