using System.Globalization;
using Xunit;
using Plugin.Maui.Spine.Versioning;

namespace Plugin.Maui.Spine.Core.Tests;

public class VersionTextTests
{
    [Fact]
    public void The_version_is_followed_by_the_build_id() =>
        Assert.Equal("0.261031.412 (437245)", VersionText.Version("0.261031.412", "437245"));

    [Fact]
    public void A_build_id_that_is_also_the_fourth_part_is_shown_once() =>
        Assert.Equal("0.261031.412 (437245)", VersionText.Version("0.261031.412.437245", "437245"));

    [Fact]
    public void A_fourth_part_that_is_the_revision_is_part_of_the_version() =>
        Assert.Equal("0.26.1031.412", VersionText.Version("0.26.1031.412", "412"));

    [Fact]
    public void A_third_part_that_equals_the_build_number_stays() =>
        Assert.Equal("1.0.7 (7)", VersionText.Version("1.0.7", "7"));

    [Fact]
    public void No_build_number_gives_the_version_alone() =>
        Assert.Equal("1.2", VersionText.Version("1.2", ""));

    [Fact]
    public void A_build_id_is_minutes_since_2026()
    {
        // 31 October 2026 12:05 UTC: 303 days and 725 minutes.
        Assert.Equal(new DateTime(2026, 10, 31, 12, 5, 0, DateTimeKind.Utc), VersionText.BuildTime("437045"));
        Assert.Equal(DateTimeKind.Utc, VersionText.BuildTime("437045")!.Value.Kind);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("1.2")]
    [InlineData("-5")]
    [InlineData("abc")]
    [InlineData("412")]
    [InlineData("2026103101")]
    public void A_build_number_that_is_not_a_build_id_has_no_time(string build) =>
        Assert.Null(VersionText.BuildTime(build));

    [Fact]
    public void The_day_has_no_dot_after_the_month()
    {
        var day = new DateTime(2026, 10, 31);

        Assert.Equal("31 Oct 2026", VersionText.Day(day, CultureInfo.GetCultureInfo("en-US")));
        Assert.Equal("31 okt 2026", VersionText.Day(day, CultureInfo.GetCultureInfo("sv-SE")));
    }
}
