using System.Globalization;
using Xunit;
using Plugin.Maui.Spine.Common;
using Plugin.Maui.Spine.Services;

namespace Plugin.Maui.Spine.Core.Tests;

public class KeyedTextTests
{
    private sealed class Titles : IStringProvider
    {
        public IReadOnlyDictionary<string, string>? Load(CultureInfo culture) => culture.Name switch
        {
            "" => new Dictionary<string, string> { ["KeyedTextTests.Settings"] = "Settings" },
            "sv" => new Dictionary<string, string> { ["KeyedTextTests.Settings"] = "Inställningar" },
            _ => null,
        };
    }

    static KeyedTextTests() => SpineStrings.Current.AddDefaults(new Titles());

    private static void In(string culture, Action test)
    {
        var before = SpineStrings.Current.Culture;
        SpineStrings.Current.Culture = CultureInfo.GetCultureInfo(culture);
        try { test(); }
        finally { SpineStrings.Current.Culture = before; }
    }

    [Fact]
    public void A_text_that_is_not_a_key_stays_as_written() => In("en", () =>
    {
        var title = default(KeyedText);

        Assert.Equal("Home", title.Resolve("Home"));
        Assert.Equal("Home", KeyedText.Lookup("Home"));
        Assert.Equal("", title.Resolve(""));
        Assert.Null(title.Resolve(null));
    });

    [Fact]
    public void A_key_gives_the_store_s_text() => In("sv", () =>
    {
        var title = default(KeyedText);

        Assert.Equal("Inställningar", title.Resolve("KeyedTextTests.Settings"));
        Assert.Equal("Inställningar", KeyedText.Lookup("KeyedTextTests.Settings"));
    });

    [Fact]
    public void A_culture_change_gives_the_key_s_new_text() => In("en", () =>
    {
        var title = default(KeyedText);
        var shown = title.Resolve("KeyedTextTests.Settings");

        SpineStrings.Current.Culture = CultureInfo.GetCultureInfo("sv");

        Assert.True(title.TryRefresh(shown, out var text));
        Assert.Equal("Inställningar", text);
        Assert.False(title.TryRefresh(text, out _));
    });

    [Fact]
    public void A_title_the_page_has_replaced_is_left_alone() => In("en", () =>
    {
        var title = default(KeyedText);
        title.Resolve("KeyedTextTests.Settings");

        SpineStrings.Current.Culture = CultureInfo.GetCultureInfo("sv");

        Assert.False(title.TryRefresh("Lisa's phone", out _));
    });

    [Fact]
    public void A_text_that_is_not_a_key_is_never_refreshed() => In("en", () =>
    {
        var title = default(KeyedText);
        var shown = title.Resolve("Home");

        SpineStrings.Current.Culture = CultureInfo.GetCultureInfo("sv");

        Assert.False(title.TryRefresh(shown, out _));
    });
}
