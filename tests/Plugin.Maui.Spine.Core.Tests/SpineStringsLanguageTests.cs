using System.Globalization;
using Xunit;
using Plugin.Maui.Spine.Common;

namespace Plugin.Maui.Spine.Core.Tests;

public class SpineStringsLanguageTests
{
    private static readonly CultureInfo SystemCulture = CultureInfo.CurrentUICulture;

    private static CultureInfo Other => CultureInfo.GetCultureInfo(SystemCulture.TwoLetterISOLanguageName == "sv" ? "fi" : "sv");

    [Fact]
    public void No_language_is_chosen_at_start_and_the_culture_is_the_system_s()
    {
        var strings = new SpineStrings();

        Assert.Null(strings.Language);
        Assert.Equal(SystemCulture, strings.Culture);
    }

    [Fact]
    public void A_chosen_language_is_the_culture()
    {
        var strings = new SpineStrings();
        var changes = 0;
        strings.Changed += (_, _) => changes++;

        strings.Language = Other;

        Assert.Equal(Other, strings.Culture);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Following_the_system_again_gives_the_system_s_culture()
    {
        var strings = new SpineStrings { Language = Other };

        strings.Language = null;

        Assert.Null(strings.Language);
        Assert.Equal(SystemCulture, strings.Culture);
    }

    [Fact]
    public void Setting_another_culture_chooses_that_language()
    {
        var strings = new SpineStrings { Culture = Other };

        Assert.Equal(Other, strings.Language);
    }

    [Fact]
    public void Choosing_the_system_s_own_language_is_a_choice_and_says_so()
    {
        var strings = new SpineStrings();
        var changes = 0;
        strings.Changed += (_, _) => changes++;

        strings.Language = SystemCulture;

        Assert.Equal(SystemCulture, strings.Language);
        Assert.Equal(SystemCulture, strings.Culture);
        Assert.Equal(1, changes);

        strings.Language = null;
        Assert.Equal(2, changes);
    }
}
