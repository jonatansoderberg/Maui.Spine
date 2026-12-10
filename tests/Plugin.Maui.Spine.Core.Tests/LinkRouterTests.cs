using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Core;
using Xunit;

namespace Plugin.Maui.Spine.Core.Tests;

/// <summary>What a link's path is, which route takes it, what its values convert to, and the wait at a cold start.</summary>
public class LinkRouterTests
{
    private sealed class NoServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }

    private static LinkRouter Router(SpineLinkOptions options, Task? ready = null, List<string>? log = null, params Func<Uri, bool>[] interceptors) =>
        new(options.Routes, ready ?? Task.CompletedTask, new NoServices(), () => interceptors, log: log is null ? null : log.Add);

    [Theory]
    [InlineData("myapp://game/42", "/game/42")]
    [InlineData("myapp:/game/42", "/game/42")]
    [InlineData("myapp:///game/42", "/game/42")]
    [InlineData("myapp:game/42", "/game/42")]
    [InlineData("https://example.com/game/42", "/game/42")]
    [InlineData("https://example.com/game/42/?tab=stats#top", "/game/42")]
    [InlineData("/game/42", "/game/42")]
    [InlineData("game/42?tab=stats", "/game/42")]
    [InlineData("myapp://invite/a%20b", "/invite/a b")]
    public void A_link_is_its_path_whatever_its_scheme_and_host(string link, string path) =>
        Assert.Equal(path, ParsedLink.Parse(link)!.Value.Path);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Nothing_is_not_a_link(string? link) => Assert.Null(ParsedLink.Parse(link));

    [Fact]
    public void Query_values_are_unescaped_and_the_last_of_a_name_wins()
    {
        var parsed = ParsedLink.Parse("myapp://search?q=red+shoes&page=2&q=blue%20hat&flag")!.Value;

        Assert.Equal("blue hat", parsed.Query["Q"]);
        Assert.Equal("2", parsed.Query["page"]);
        Assert.Equal("", parsed.Query["flag"]);
    }

    [Theory]
    [InlineData("/game/{id}", "/game/42", true)]
    [InlineData("/game/{id}", "/GAME/42", true)]
    [InlineData("game/{id}", "/game/42", true)]
    [InlineData("/game/{id}", "/game", false)]
    [InlineData("/game/{id}", "/game/42/stats", false)]
    [InlineData("/game/{id:int}", "/game/42", true)]
    [InlineData("/game/{id:int}", "/game/final", false)]
    [InlineData("/game/{id:guid}", "/game/3f2504e0-4f89-11d3-9a0c-0305e82c3301", true)]
    [InlineData("/day/{day:date}", "/day/2026-12-10", true)]
    [InlineData("/day/{day:date}", "/day/10-12-2026", false)]
    [InlineData("/", "/", true)]
    public void A_pattern_matches_by_segment_and_type(string pattern, string path, bool matches) =>
        Assert.Equal(matches, new LinkPattern(pattern).Match(ParsedLink.Parse(path)!.Value.Segments) is not null);

    [Theory]
    [InlineData("/game/{id:number}")]
    [InlineData("/game/{}")]
    [InlineData("/game/x{id}")]
    [InlineData("/game/{id}/{id}")]
    [InlineData("")]
    public void A_pattern_that_cannot_be_read_is_refused_when_mapped(string pattern) =>
        Assert.ThrowsAny<ArgumentException>(() => new SpineLinkOptions().Map(pattern, _ => { }));

    [Fact]
    public async Task The_first_route_that_matches_takes_the_link()
    {
        var taken = new List<string>();
        var options = new SpineLinkOptions()
            .Map("/game/{id:int}", link => taken.Add($"number {link.Get<int>("id")}"))
            .Map("/game/{name}", link => taken.Add($"name {link.Get<string>("name")}"));
        var router = Router(options);

        Assert.True(await router.RouteAsync("myapp://game/42", SpineLinkSource.Url));
        Assert.True(await router.RouteAsync("https://example.com/game/final", SpineLinkSource.Url));

        Assert.Equal(["number 42", "name final"], taken);
    }

    [Fact]
    public async Task Parameters_and_query_values_convert_and_an_optional_one_has_a_fallback()
    {
        SpineLink? got = null;
        var router = Router(new SpineLinkOptions().Map("/game/{id:long}", link => got = link));

        await router.RouteAsync("myapp://game/9000000000?tab=Stats&live=true&ratio=0.5&id=7", SpineLinkSource.Notification);

        Assert.NotNull(got);
        Assert.Equal("/game/9000000000", got.Path);
        Assert.Equal(SpineLinkSource.Notification, got.Source);
        Assert.Equal(9000000000, got.Get<long>("id"));   // the parameter, not the query value of the same name
        Assert.Equal(DayOfWeek.Friday, got.GetOrDefault("day", DayOfWeek.Friday));
        Assert.True(got.Get<bool>("live"));
        Assert.Equal(0.5, got.Get<double>("ratio"));
        Assert.Equal(StringComparison.Ordinal, got.GetOrDefault("tab", StringComparison.Ordinal));   // "Stats" is not one
        Assert.Null(got.GetOrDefault<int?>("page"));
        Assert.Equal(3, got.GetOrDefault("page", 3));
        Assert.Throws<KeyNotFoundException>(() => got.Get<int>("page"));
        Assert.Throws<FormatException>(() => got.Get<int>("tab"));
    }

    [Fact]
    public async Task A_link_at_a_cold_start_waits_for_the_app_and_links_keep_their_order()
    {
        var ready = new TaskCompletionSource();
        var taken = new List<int>();
        var router = Router(new SpineLinkOptions().Map("/game/{id:int}", link => taken.Add(link.Get<int>("id"))), ready.Task);

        var first = router.RouteAsync("myapp://game/1", SpineLinkSource.Url);
        var second = router.RouteAsync("myapp://game/2", SpineLinkSource.Url);

        await Task.Delay(50);
        Assert.Empty(taken);
        Assert.False(first.IsCompleted);

        ready.SetResult();

        Assert.True(await first);
        Assert.True(await second);
        Assert.True(await router.RouteAsync("myapp://game/3", SpineLinkSource.Url));
        Assert.Equal([1, 2, 3], taken);
    }

    [Fact]
    public async Task A_slow_route_holds_the_next_link_until_it_is_done()
    {
        var gate = new TaskCompletionSource();
        var taken = new List<string>();
        var options = new SpineLinkOptions()
            .Map("/slow", async _ => { await gate.Task; taken.Add("slow"); })
            .Map("/fast", _ => taken.Add("fast"));
        var router = Router(options);

        var slow = router.RouteAsync("/slow", SpineLinkSource.App);
        var fast = router.RouteAsync("/fast", SpineLinkSource.App);
        await Task.Delay(50);
        Assert.Empty(taken);

        gate.SetResult();
        await Task.WhenAll(slow, fast);

        Assert.Equal(["slow", "fast"], taken);
    }

    [Fact]
    public async Task An_unknown_link_does_nothing_and_is_said_once_without_the_link()
    {
        var log = new List<string>();
        var router = Router(new SpineLinkOptions().Map("/game/{id:int}", _ => { }), log: log);

        Assert.False(await router.RouteAsync("myapp://gift/SECRET-CODE-1", SpineLinkSource.Url));
        Assert.False(await router.RouteAsync("myapp://gift/SECRET-CODE-2?token=abc", SpineLinkSource.Url));

        var line = Assert.Single(log);
        Assert.DoesNotContain("SECRET", line);
        Assert.DoesNotContain("gift", line);
    }

    [Fact]
    public async Task A_route_that_throws_is_logged_by_type_only_and_the_next_link_still_runs()
    {
        var log = new List<string>();
        var taken = 0;
        var options = new SpineLinkOptions()
            .Map("/gift/{code}", link => throw new InvalidOperationException($"No gift {link.Get<string>("code")}"))
            .Map("/ok", _ => taken++);
        var router = Router(options, log: log);

        Assert.False(await router.RouteAsync("myapp://gift/SECRET-CODE", SpineLinkSource.Url));
        Assert.True(await router.RouteAsync("/ok", SpineLinkSource.App));

        Assert.Equal(1, taken);
        Assert.Contains(nameof(InvalidOperationException), Assert.Single(log));
        Assert.DoesNotContain("SECRET", log[0]);
    }

    [Fact]
    public async Task A_package_takes_its_own_links_before_the_routes()
    {
        var routed = 0;
        var router = Router(new SpineLinkOptions().Map("/widget/{kind}", _ => routed++), null, null, uri => uri.Host == "widget");

        Assert.True(await router.RouteAsync("myapp://widget/score", SpineLinkSource.Url));
        Assert.Equal(0, routed);

        // A path has no URL for a package to recognise.
        Assert.True(await router.RouteAsync("/widget/score", SpineLinkSource.App));
        Assert.Equal(1, routed);
    }

    [Fact]
    public async Task A_notification_route_in_an_app_without_routes_is_left_to_the_app_in_silence()
    {
        var log = new List<string>();
        var router = Router(new SpineLinkOptions(), log: log);

        Assert.False(await router.RouteAsync("game/42", SpineLinkSource.Notification));
        Assert.Empty(log);

        Assert.False(await router.RouteAsync("myapp://game/42", SpineLinkSource.Url));
        Assert.Single(log);
    }
}
