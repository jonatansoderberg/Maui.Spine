using Microsoft.Extensions.Time.Testing;
using Plugin.Maui.Spine.Core;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>When the local clock next passes a second, a minute, an hour or midnight, and a poll that runs then.</summary>
public class ClockBoundaryTests
{
    private static readonly TimeZoneInfo _stockholm = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    private static DateTimeOffset Stockholm(int year, int month, int day, int hour, int minute, int second, int ms = 0)
    {
        var local = new DateTime(year, month, day, hour, minute, second, ms, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, _stockholm.GetUtcOffset(local));
    }

    [Fact]
    public void The_next_second_minute_and_hour_are_whole_on_the_local_clock()
    {
        var now = Stockholm(2026, 12, 10, 14, 37, 21, 400);

        Assert.Equal(Stockholm(2026, 12, 10, 14, 37, 22), ClockBoundaries.Next(now, ClockBoundary.Second, _stockholm));
        Assert.Equal(Stockholm(2026, 12, 10, 14, 38, 0), ClockBoundaries.Next(now, ClockBoundary.Minute, _stockholm));
        Assert.Equal(Stockholm(2026, 12, 10, 15, 0, 0), ClockBoundaries.Next(now, ClockBoundary.Hour, _stockholm));
        Assert.Equal(Stockholm(2026, 12, 11, 0, 0, 0), ClockBoundaries.Next(now, ClockBoundary.Day, _stockholm));
    }

    [Fact]
    public void On_a_boundary_the_next_one_is_a_whole_unit_away()
    {
        var now = Stockholm(2026, 12, 10, 14, 0, 0);

        Assert.Equal(now.AddSeconds(1), ClockBoundaries.Next(now, ClockBoundary.Second, _stockholm));
        Assert.Equal(now.AddMinutes(1), ClockBoundaries.Next(now, ClockBoundary.Minute, _stockholm));
        Assert.Equal(now.AddHours(1), ClockBoundaries.Next(now, ClockBoundary.Hour, _stockholm));
    }

    [Fact]
    public void The_hour_follows_a_zone_that_is_not_on_the_hour()
    {
        var kathmandu = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kathmandu");
        var now = new DateTimeOffset(2026, 12, 10, 9, 20, 0, TimeSpan.Zero);

        // 15:05 in Kathmandu (+05:45): the next hour there is 55 minutes away, not 40.
        Assert.Equal(now.AddMinutes(55), ClockBoundaries.Next(now, ClockBoundary.Hour, kathmandu));
    }

    [Fact]
    public void The_day_that_loses_an_hour_is_23_hours_long()
    {
        var midnight = Stockholm(2026, 3, 29, 0, 0, 0);

        var next = ClockBoundaries.Next(midnight, ClockBoundary.Day, _stockholm);

        Assert.Equal(Stockholm(2026, 3, 30, 0, 0, 0), next);
        Assert.Equal(TimeSpan.FromHours(23), next - midnight);
    }

    [Fact]
    public void The_day_that_gains_an_hour_is_25_hours_long()
    {
        var midnight = Stockholm(2026, 10, 25, 0, 0, 0);

        var next = ClockBoundaries.Next(midnight, ClockBoundary.Day, _stockholm);

        Assert.Equal(Stockholm(2026, 10, 26, 0, 0, 0), next);
        Assert.Equal(TimeSpan.FromHours(25), next - midnight);
    }

    [Fact]
    public void A_midnight_that_daylight_saving_skips_starts_the_day_at_the_first_time_that_exists()
    {
        // Clocks go from 00:00 to 01:00 on the first Sunday of March.
        var start = TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 0, 0, 0), 3, 1, DayOfWeek.Sunday);
        var end = TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 0, 0, 0), 11, 1, DayOfWeek.Sunday);
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(DateTime.MinValue.Date, DateTime.MaxValue.Date, TimeSpan.FromHours(1), start, end);
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test/Skips", TimeSpan.FromHours(-3), "Skips", "Std", "Dst", [rule]);

        var now = new DateTimeOffset(2026, 2, 28, 12, 0, 0, TimeSpan.FromHours(-3));

        var next = ClockBoundaries.Next(now, ClockBoundary.Day, zone);

        Assert.Equal(new DateTime(2026, 3, 1, 1, 0, 0), TimeZoneInfo.ConvertTime(next, zone).DateTime);
        Assert.Equal(TimeSpan.FromHours(12), next - now);
    }

    [Fact]
    public async Task A_poll_runs_at_once_and_then_on_each_minute()
    {
        var time = Clock(Stockholm(2026, 12, 10, 14, 37, 21));
        var runs = new List<DateTimeOffset>();
        var poll = new PollLoop(ClockBoundary.Minute, _ => { runs.Add(time.GetUtcNow()); return Task.CompletedTask; }, time);

        poll.Start();
        Assert.Single(runs);

        time.Advance(TimeSpan.FromSeconds(38));
        await Eventually(() => runs.Count == 1);

        time.Advance(TimeSpan.FromSeconds(1));
        await Eventually(() => runs.Count == 2);
        Assert.Equal(Stockholm(2026, 12, 10, 14, 38, 0), runs[1]);

        time.Advance(TimeSpan.FromMinutes(1));
        await Eventually(() => runs.Count == 3);
        Assert.Equal(Stockholm(2026, 12, 10, 14, 39, 0), runs[2]);

        poll.Stop();
    }

    [Fact]
    public async Task A_stopped_poll_does_not_run_and_a_started_one_runs_at_once_and_is_aligned_again()
    {
        var time = Clock(Stockholm(2026, 12, 10, 14, 37, 21));
        var runs = new List<DateTimeOffset>();
        var poll = new PollLoop(ClockBoundary.Minute, _ => { runs.Add(time.GetUtcNow()); return Task.CompletedTask; }, time);

        poll.Start();
        poll.Stop();

        time.Advance(TimeSpan.FromMinutes(5).Add(TimeSpan.FromSeconds(9)));
        await Task.Delay(50);
        Assert.Single(runs);

        poll.Start();
        Assert.Equal(2, runs.Count);
        Assert.Equal(Stockholm(2026, 12, 10, 14, 42, 30), runs[1]);

        time.Advance(TimeSpan.FromSeconds(30));
        await Eventually(() => runs.Count == 3);
        Assert.Equal(Stockholm(2026, 12, 10, 14, 43, 0), runs[2]);

        poll.Stop();
    }

    [Fact]
    public async Task A_day_poll_runs_at_midnight_across_a_daylight_saving_change()
    {
        var time = Clock(Stockholm(2026, 3, 28, 22, 0, 0));
        var runs = new List<DateTimeOffset>();
        var poll = new PollLoop(ClockBoundary.Day, _ => { runs.Add(time.GetUtcNow()); return Task.CompletedTask; }, time);

        poll.Start();

        await AdvanceInMinutesAsync(time, TimeSpan.FromHours(2), () => runs.Count == 2);
        Assert.Equal(Stockholm(2026, 3, 29, 0, 0, 0), runs[1]);

        await AdvanceInMinutesAsync(time, TimeSpan.FromHours(23), () => runs.Count == 3);
        Assert.Equal(Stockholm(2026, 3, 30, 0, 0, 0), runs[2]);

        poll.Stop();
    }

    [Fact]
    public async Task A_clock_set_forward_is_seen_within_a_minute()
    {
        var time = Clock(Stockholm(2026, 12, 10, 14, 0, 0));
        var runs = 0;
        var poll = new PollLoop(ClockBoundary.Hour, _ => { runs++; return Task.CompletedTask; }, time);

        poll.Start();
        time.SetUtcNow(Stockholm(2026, 12, 10, 16, 20, 0).ToUniversalTime());
        time.Advance(TimeSpan.FromMinutes(1));
        await Eventually(() => runs == 2);

        // One run for the hours that were skipped, and the next on the hour.
        await AdvanceInMinutesAsync(time, TimeSpan.FromMinutes(38), () => runs == 2);
        time.Advance(TimeSpan.FromMinutes(1));
        await Eventually(() => runs == 3);

        poll.Stop();
    }

    [Fact]
    public async Task A_poll_goes_on_after_its_work_throws()
    {
        var time = Clock(Stockholm(2026, 12, 10, 14, 0, 0));
        var runs = 0;
        var poll = new PollLoop(ClockBoundary.Second, _ => { runs++; throw new InvalidOperationException(); }, time);

        poll.Start();
        time.Advance(TimeSpan.FromSeconds(1));
        await Eventually(() => runs == 2);

        poll.Stop();
    }

    [Fact]
    public async Task An_interval_poll_runs_at_once_and_then_every_interval()
    {
        var time = Clock(Stockholm(2026, 12, 10, 14, 0, 7));
        var runs = 0;
        var poll = new PollLoop(TimeSpan.FromSeconds(30), _ => { runs++; return Task.CompletedTask; }, time);

        poll.Start();
        Assert.Equal(1, runs);

        time.Advance(TimeSpan.FromSeconds(30));
        await Eventually(() => runs == 2);

        poll.Stop();
        time.Advance(TimeSpan.FromSeconds(60));
        await Task.Delay(50);
        Assert.Equal(2, runs);
    }

    private static FakeTimeProvider Clock(DateTimeOffset now)
    {
        var time = new FakeTimeProvider(now.ToUniversalTime());
        time.SetLocalTimeZone(_stockholm);
        return time;
    }

    // A long wait is taken a minute at a time, each piece started after the one before has ended.
    private static async Task AdvanceInMinutesAsync(FakeTimeProvider time, TimeSpan span, Func<bool> done)
    {
        for (var passed = TimeSpan.Zero; passed < span; passed += TimeSpan.FromMinutes(1))
        {
            time.Advance(TimeSpan.FromMinutes(1));
            await Task.Yield();
        }

        await Eventually(done);
    }

    private static async Task Eventually(Func<bool> condition)
    {
        for (var i = 0; i < 1000 && !condition(); i++)
            await Task.Delay(10);

        Assert.True(condition());
    }
}
